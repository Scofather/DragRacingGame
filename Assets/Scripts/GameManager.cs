using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public CarPhysics car;
    public Text speedText;
    public Text gearText;
    public Slider rpmBar;
    public RaceTimer raceTimer;

    [Header("Pre-Race Menu")]
    public GameObject startPanel;
    public WeatherSystem weatherSystem;

    [Header("Countdown & Launch")]
    public Text countdownText;
    public float countdownDelay = 3f;
    public BrakeSystem brakeSystem;  // found on the car when left empty
    public Text feedbackText;        // created at runtime when the scene lacks it

    [Header("Post-Race")]
    public GameObject finishPanel;
    public Text finishTimeText;
    public Text finishSpeedText;
    public Text finishResultText;
    public Text finishRivalText;
    public Text finishBestText;
    public float stopDeceleration = 40f;

    [Header("Nitro")]
    public NitroBoost nitroBoost;
    public Slider nitroBar;

    [Header("AI")]
    public AIOpponent aiOpponent;
    public Text rivalText;

    [Header("Auto Race (demo)")]
    [Tooltip("The car stages, launches and drives itself. A demo mode: no driver skill involved.")]
    public bool autoRace = false;
    public float autoReaction = 0.2f;

    private const string BestTimeKey   = "BestQuarterMile";
    private const float  MinValidBest  = 1f;
    private const float  MaxValidBest  = 600f;
    private const string GearboxKey    = "Gearbox";
    private const string LaunchKey     = "LaunchRPM";

    private static readonly string[] GearboxNames       = { "AUTO", "MANUAL" };
    private static readonly float[]  LaunchRPMs         = { 2000f, 3000f, 4000f, 5000f, 6000f };

    private static readonly Color Green  = new Color(0.15f, 0.9f, 0.15f);
    private static readonly Color Red    = new Color(1f, 0.25f, 0.2f);
    private static readonly Color Amber  = new Color(1f, 0.7f, 0.1f);

    private GarageScreen garage;
    private RaceSetup raceSetup;
    private RaceReward raceReward;
    private int   perfectShifts;
    private bool  abandoned;
    private Text  cashEarnedText;
    private GameObject doubleButton, nitroOfferButton, privacyButton;
    private Text  nitroOfferText;
    private bool  leaving;
    private CameraShake cameraShake;
    private ParticleSystem nitroFlame;
    private int   gearbox    = 0;
    private int   launchIndex = 2;
    private bool  inMenu;
    private float countdownTimer = 0f;
    private bool  greenLit = false;
    private float greenTime;
    private bool  carMoved = false;
    private float reactionTime;
    private bool  fouled = false;
    private float goTimer = 0f;

    private bool  isHoldingGas = false;
    private GameObject shiftUpButton, shiftDownButton;
    private float maxSpeed = 0f;
    private bool  finishShown = false;
    private bool  rivalTimeShown = false;

    private string flashMessage;
    private Color  flashColor;
    private float  flashTimer;
    private Image  rpmFill;
    private Color  rpmFillColor;

    // ── Presentation polish (camera feel + HUD juice; no effect on physics or balance) ──
    private Camera cam;               // main camera, parented to the car
    private float  baseFov;           // resting field of view, captured at startup
    private float  fovKick;           // transient FOV bump (launch / nitro), decays each frame
    private float  shownSpeed;        // eased speed readout, so the number rolls instead of snapping
    private float  gearPunch;         // 1→0 after a shift, drives a scale punch on the gear readout
    private Vector3 gearBaseScale = Vector3.one;
    private float  finishAnim;        // 0→1 entrance for the finish card
    private float  finishET;          // target ET to count the finish readout up to
    private bool   finishAnimating;   // only a completed run animates the card (not a red-light foul)
    private RectTransform finishPanelRt;
    private const float BaseFovFallback = 60f;

    public void OnGasPedalDown() => isHoldingGas = true;
    public void OnGasPedalUp()   => isHoldingGas = false;

    private void Start()
    {
        // Render at a steady 60 fps rather than leaving it uncapped (smoother, cooler on phones).
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;

        // One-time cleanup of the pre-refactor best time. It was stored under the bare key; best
        // times are now kept per grip + gearbox (see BestKey), so that orphaned value is never read
        // again. It can't be attributed to a setup, so drop it instead of leaving it on old installs.
        // DeleteKey matches the exact key, so the "BestQuarterMile_<grip>_<gearbox>" entries are safe.
        if (PlayerPrefs.HasKey(BestTimeKey))
        {
            PlayerPrefs.DeleteKey(BestTimeKey);
            PlayerPrefs.Save();
        }

        gearbox     = Mathf.Clamp(PlayerPrefs.GetInt(GearboxKey, 0), 0, GearboxNames.Length - 1);
        launchIndex = Mathf.Clamp(PlayerPrefs.GetInt(LaunchKey, 2), 0, LaunchRPMs.Length - 1);
        if (brakeSystem == null && car != null) brakeSystem = car.GetComponent<BrakeSystem>();
        if (car != null) car.Shifted += OnShifted;
        if (raceTimer != null && raceTimer.playerCar == null) raceTimer.playerCar = car; // scenes built before the field existed
        if (rpmBar != null && rpmBar.fillRect != null)
        {
            rpmFill = rpmBar.fillRect.GetComponent<Image>();
            if (rpmFill != null) rpmFillColor = rpmFill.color;
        }

        // Older scenes sized these for shorter lines; let the longer text run past the box rather than wrap away.
        if (finishSpeedText != null) finishSpeedText.horizontalOverflow = HorizontalWrapMode.Overflow;

        Ads.Init();
        Purchases.Init();
        EnsureEffects();
        EnsureHudControls();
        EnsureFinishControls();

        // Scenes from before the career have a start menu; the garage replaces it.
        if (startPanel != null) startPanel.SetActive(false);
        Canvas canvas = speedText != null ? speedText.canvas.rootCanvas : null;
        if (!autoRace && canvas != null)
        {
            garage = GarageScreen.Create(canvas, speedText.font, this);
            nitroOfferButton = garage.MakeButton("NitroOffer", "", Vector2.zero, new Vector2(700f, 90f), 28,
                new Color(0.1f, 0.3f, 0.9f, 1f), WatchNitroAd, out nitroOfferText, garage.ExtrasRoot).gameObject;
            privacyButton = garage.MakeButton("PrivacyOptions", "AD PRIVACY", new Vector2(0f, -95f), new Vector2(260f, 60f), 22,
                new Color(0.25f, 0.25f, 0.3f, 1f), () => Ads.Service.ShowPrivacyOptions(), out _, garage.ExtrasRoot).gameObject;
            OpenGarage();
        }
        else
        {
            BeginCareerRace(ProfileStore.Session.NextRivalIndex);
        }
    }

    private void OnDestroy()
    {
        if (car != null) car.Shifted -= OnShifted;
    }

    // ── Garage and career ──────────────────────────────────────────────────

    public string GearboxLabel => GearboxNames[gearbox];
    public string LaunchLabel  => LaunchRPMs[launchIndex].ToString("N0");
    public GarageScreen Garage => garage;
    public RaceReward LastReward => raceReward;

    public static string RivalBestKey(RivalSpec rival) => "RivalBest." + rival.Id;

    private void OpenGarage()
    {
        inMenu = true;
        if (countdownText != null) countdownText.gameObject.SetActive(false);
        garage.Show();
    }

    public void CycleGearbox()
    {
        if (!inMenu) return;
        gearbox = (gearbox + 1) % GearboxNames.Length;
        PlayerPrefs.SetInt(GearboxKey, gearbox);
    }

    public void CycleLaunchRPM()
    {
        if (!inMenu) return;
        launchIndex = (launchIndex + 1) % LaunchRPMs.Length;
        PlayerPrefs.SetInt(LaunchKey, launchIndex);
    }

    /// <summary>Called by the garage's RACE button.</summary>
    public void StartCareerRace(int rivalIndex)
    {
        if (!inMenu) return;
        inMenu = false;
        PlayerPrefs.Save();
        garage.Hide();
        BeginCareerRace(rivalIndex);
    }

    private void BeginCareerRace(int rivalIndex)
    {
        raceSetup = ProfileStore.Session.StartRace(rivalIndex);
        ApplyWeather(raceSetup.WeatherGrip);
        var session = ProfileStore.Session;
        ShowModel(car, session.CurrentCar);
        if (aiOpponent != null) ShowModel(aiOpponent.car, session.Catalog.Car(raceSetup.RivalSpec.CarId));
        if (car != null)
        {
            car.ApplyStats(raceSetup.Player);
            car.isManual  = gearbox == 1 && !autoRace;
            car.launchRPM = autoRace ? car.IdealLaunchRPM() : LaunchRPMs[launchIndex];
        }
        if (nitroBoost != null) nitroBoost.ApplyStats(raceSetup.Player);
        if (aiOpponent != null)
        {
            aiOpponent.ConfigureRival(raceSetup.Rival, raceSetup.RivalReaction, raceSetup.RivalSkill);
            aiOpponent.Stage();
        }
    }

    // The demo (autoRace) races for show and never pays or moves the ladder.
    private void FinishCareerRace(bool won)
    {
        var session = ProfileStore.Session;
        if (autoRace || !session.RaceInProgress) return;
        raceReward = session.FinishRace(won, perfectShifts);
        ProfileStore.Save();
        ShowCashEarned();
        if (doubleButton != null) doubleButton.SetActive(raceReward.Cash > 0 && Ads.Service.RewardedReady);
    }

    private void ShowCashEarned()
    {
        if (cashEarnedText == null || raceReward == null) return;
        cashEarnedText.gameObject.SetActive(true);
        int total = raceReward.Doubled ? raceReward.Cash * 2 : raceReward.Cash;
        cashEarnedText.text = "+ $" + total.ToString("N0") + (raceReward.BeatBoss ? "   •   BOSS BEATEN!" : "");
    }

    // ── Rewarded and between-race ads ──────────────────────────────────────

    private void WatchDoubleAd()
    {
        if (raceReward == null || raceReward.Doubled || !Ads.Service.RewardedReady) return;
        if (doubleButton != null) doubleButton.SetActive(false); // one tap, one ad
        Ads.MarkShown();
        Ads.Service.ShowRewarded(watched =>
        {
            if (watched && AdPolicy.TryDoubleWinnings(ProfileStore.Session.Profile, raceReward))
            {
                ProfileStore.Save();
                ShowCashEarned();
            }
            if (doubleButton != null) doubleButton.SetActive(!raceReward.Doubled && Ads.Service.RewardedReady);
        });
    }

    private void WatchNitroAd()
    {
        if (ProfileStore.Session.NitroBonusNextRace || !Ads.Service.RewardedReady) return;
        Ads.MarkShown();
        Ads.Service.ShowRewarded(watched =>
        {
            if (!watched || ProfileStore.Session.NitroBonusNextRace) return;
            ProfileStore.Session.NitroBonusNextRace = true;
            ProfileStore.Save();
        });
    }

    private void UpdateNitroOffer()
    {
        if (nitroOfferButton == null) return;
        bool bonus = ProfileStore.Session.NitroBonusNextRace;
        bool show  = bonus || Ads.Service.RewardedReady;
        if (nitroOfferButton.activeSelf != show) nitroOfferButton.SetActive(show);
        nitroOfferText.text = bonus ? "NITRO TANK +50% NEXT RACE  \u2713" : "WATCH AD:  NITRO TANK +50% NEXT RACE";
        nitroOfferButton.GetComponent<Button>().interactable = !bonus;

        // Consent can arrive after the garage opens, so this is checked every frame too.
        bool privacy = Ads.Service.PrivacyOptionsRequired;
        if (privacyButton.activeSelf != privacy) privacyButton.SetActive(privacy);
    }

    /// <summary>Back to the garage: the scene reloads so every car and timer starts clean.</summary>
    public void ReturnToGarage()
    {
        if (leaving) return;
        leaving = true;
        var session = ProfileStore.Session;
        session.AbandonRace(); // no-op once the race is finished
        if (!abandoned && AdPolicy.CanShowInterstitial(session.Profile, Ads.SecondsSinceLastAd) && Ads.Service.InterstitialReady)
        {
            Ads.Service.ShowInterstitial(() =>
            {
                Ads.MarkShown();
                AdPolicy.RecordInterstitial(session.Profile);
                ProfileStore.Save();
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            });
            return;
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Backgrounding mid-race (a call, the home button) abandons it: no reward and no penalty.
    private void OnApplicationPause(bool paused)
    {
        var session = ProfileStore.Session;
        if (paused && session.RaceInProgress && !inMenu)
        {
            session.AbandonRace();
            abandoned = true;
        }
        else if (!paused && abandoned)
        {
            ReturnToGarage();
        }
    }

    private void ApplyWeather(float grip)
    {
        if (weatherSystem == null) return;
        weatherSystem.currentWeather = grip >= 0.95f ? WeatherSystem.WeatherType.Sunny
                                     : grip >= 0.7f  ? WeatherSystem.WeatherType.Rain
                                                     : WeatherSystem.WeatherType.Snow;
        weatherSystem.Refresh(); // now, so launch RPMs picked this frame see the new grip
    }

    // ── Race loop ──────────────────────────────────────────────────────────

    private void Update()
    {
        if (inMenu)
        {
            SetShiftButtonsVisible(false);
            UpdateNitroOffer();
            return;
        }

        bool finished = raceTimer != null && raceTimer.IsFinished;
        bool over     = finished || fouled;

        if (over && finishShown && (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space)))
            ReturnToGarage();

        if (nitroBoost != null) nitroBoost.canUse = carMoved && !over;
        bool boosting = nitroBoost != null && nitroBoost.IsActive;
        if (cameraShake != null) cameraShake.SetRumble(boosting ? 0.015f : 0f);
        if (nitroFlame != null && nitroFlame.isPlaying != boosting)
        {
            if (boosting) nitroFlame.Play(); else nitroFlame.Stop();
        }
        SetShiftButtonsVisible(car != null && car.isManual && !over);

        bool  braking = autoRace ? !greenLit || Time.time - greenTime < autoReaction
                                 : brakeSystem != null && brakeSystem.IsBraking;
        float gas     = autoRace ? 1f : ReadGas();

        if (!greenLit && !fouled) RunCountdown(braking, gas);
        else if (goTimer > 0f)
        {
            goTimer -= Time.deltaTime;
            if (goTimer <= 0f && countdownText != null && !fouled)
                countdownText.gameObject.SetActive(false);
        }

        float throttle = 0f;
        if (car != null)
        {
            if (over)
            {
                car.LineLock = false;
            }
            else if (!carMoved)
            {
                // Brake held on the line = staged: the engine revs to the launch RPM, the car stays put.
                car.LineLock = braking;
                throttle = gas;
            }
            else
            {
                car.LineLock = false;
                throttle = gas;
            }

            if (car.isManual && !over)
            {
                // Keyboard shifting, so N (nitro) can be held while changing gear without the mouse.
                // Allowed while staged too: launching in second is a choice on a slippery strip.
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.RightShift)) car.ShiftUp();
                if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.LeftControl)) car.ShiftDown();
            }

            car.ApplyThrottle(throttle);
            if (over)
                car.velocity = Mathf.Max(0f, car.velocity - stopDeceleration * Time.deltaTime);

            if (!over && car.velocity > 0f && !carMoved)
            {
                if (!greenLit)
                {
                    Foul();
                }
                else
                {
                    carMoved     = true;
                    reactionTime = Time.time - greenTime;
                    if (cameraShake != null) cameraShake.Kick(0.16f, 0.45f);
                    fovKick = Mathf.Max(fovKick, 7f);   // hard launch snaps the view back
                    Flash(string.Format("REACTION  {0:F3}s", reactionTime), ReactionColor(reactionTime), 1.6f);
                }
            }

            maxSpeed = Mathf.Max(maxSpeed, car.velocity * 3.6f);

            if (gearText != null)  gearText.text  = car.currentGear.ToString();
            if (rpmBar != null)    rpmBar.value   = car.currentRPM / car.maxRPM;
            UpdateRpmColor();
            UpdatePresentation(car.velocity * 3.6f, boosting, over);
        }

        if (nitroBar != null && nitroBoost != null)
            nitroBar.value = nitroBoost.NitroLevel / nitroBoost.startingNitro;

        UpdateFeedback(braking, gas, over);
        UpdateRivalText(finished);

        if (!finishShown && finished) ShowFinish();

        if (finishShown && !rivalTimeShown && finishRivalText != null && aiOpponent != null && aiOpponent.HasFinished)
        {
            rivalTimeShown = true;
            finishRivalText.text = string.Format("RIVAL   {0:F2}s", aiOpponent.FinishTime);
            RecordRivalTime(aiOpponent.FinishTime);
        }
    }

    private float ReadGas()
    {
        if (isHoldingGas || Input.GetMouseButton(0)) return 1f;
        return Mathf.Max(0f, Input.GetAxis("Vertical"));
    }

    private void RunCountdown(bool braking, float gas)
    {
        countdownTimer += Time.deltaTime;

        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(true);
            float r = countdownDelay - countdownTimer;
            countdownText.text  = r > 2f ? "3" : r > 1f ? "2" : "1";
            countdownText.color = Amber;
        }

        if (countdownTimer >= countdownDelay)
        {
            greenLit  = true;
            greenTime = Time.time;
            if (raceTimer != null) raceTimer.StartRace();
            if (countdownText != null)
            {
                countdownText.text  = "GO!";
                countdownText.color = Green;
                goTimer = 0.65f;
            }
        }
    }

    private void Foul()
    {
        fouled = true;
        FinishCareerRace(false);
        if (aiOpponent != null) aiOpponent.Unstage();
        if (countdownText != null) countdownText.gameObject.SetActive(false);

        finishShown = true;
        if (finishPanel == null) return;
        finishPanel.SetActive(true);
        if (finishResultText != null)
        {
            finishResultText.gameObject.SetActive(true);
            finishResultText.text  = "RED LIGHT";
            finishResultText.color = Red;
        }
        if (finishTimeText != null)  finishTimeText.text  = "FOUL";
        if (finishSpeedText != null) finishSpeedText.text = "YOU LEFT BEFORE THE GREEN";
        if (finishRivalText != null) finishRivalText.text = "";
        if (finishBestText != null)
        {
            float best = LoadBest();
            finishBestText.text = best > 0f ? string.Format("BEST   {0:F2}s", best) : "";
        }
    }

    private string BestKey()
    {
        int gripTag = raceSetup != null ? Mathf.RoundToInt(raceSetup.WeatherGrip * 100f) : 100;
        return string.Format("{0}_{1}_{2}", BestTimeKey, gripTag, GearboxNames[gearbox]);
    }

    private float LoadBest()
    {
        float best = PlayerPrefs.GetFloat(BestKey(), 0f);
        return (best >= MinValidBest && best <= MaxValidBest) ? best : 0f;
    }

    private void ShowFinish()
    {
        finishShown = true;

        // The rival crossing first is a loss; a lost run is not saved as a best time. Compare the crossing
        // times, not who was noticed first: both cars can cross in the same frame.
        bool  lost    = aiOpponent != null && aiOpponent.HasFinished && aiOpponent.FinishTime < raceTimer.FinalTime;
        float best    = LoadBest();
        bool  newBest = !lost && (best <= 0f || raceTimer.FinalTime < best);
        FinishCareerRace(!lost);
        if (newBest)
        {
            PlayerPrefs.SetFloat(BestKey(), raceTimer.FinalTime);
            PlayerPrefs.Save();
        }

        if (finishPanel == null) return;
        finishPanel.SetActive(true);
        // Entrance animation: the card scales in and the ET rolls up from zero (driven in UpdatePresentation).
        finishPanelRt   = finishPanel.GetComponent<RectTransform>();
        finishET        = raceTimer.FinalTime;
        finishAnim      = 0f;
        finishAnimating = true;
        if (finishTimeText != null)
            finishTimeText.text = "0.00";
        if (finishSpeedText != null)
            finishSpeedText.text = string.Format("REACTION {0:F3}s   •   TOP SPEED {1} km/h", reactionTime, Mathf.Round(maxSpeed));
        if (finishBestText != null)
            finishBestText.text = newBest ? "NEW BEST!" : string.Format("BEST   {0:F2}s", best);

        if (finishResultText != null)
        {
            if (aiOpponent == null)
            {
                finishResultText.gameObject.SetActive(false);
            }
            else
            {
                finishResultText.text  = lost ? "YOU LOSE" : "YOU WIN";
                finishResultText.color = lost ? Red : Green;
            }
        }
        if (finishRivalText != null)
            finishRivalText.text = aiOpponent != null ? "RIVAL   STILL RACING" : "";
    }

    private void UpdateRivalText(bool finished)
    {
        if (rivalText == null || aiOpponent == null || car == null) return;

        if (finished || fouled)
        {
            rivalText.gameObject.SetActive(false);
        }
        else if (aiOpponent.HasFinished)
        {
            rivalText.text = string.Format("RIVAL FINISHED  {0:F2}s", aiOpponent.FinishTime);
        }
        else
        {
            float delta = aiOpponent.transform.position.z - car.transform.position.z;
            if (delta > 1f)
                rivalText.text = string.Format("RIVAL  +{0:F0}m", delta);
            else if (delta < -1f)
                rivalText.text = string.Format("RIVAL  -{0:F0}m", Mathf.Abs(delta));
            else
                rivalText.text = "NECK & NECK";
        }
    }

    // ── Driver feedback ────────────────────────────────────────────────────

    private void OnShifted(ShiftGrade grade)
    {
        if (grade == ShiftGrade.Perfect) perfectShifts++;
        if (cameraShake != null) cameraShake.Kick(grade == ShiftGrade.Perfect ? 0.07f : 0.04f, 0.25f);
        gearPunch = 1f;                                              // scale-punch the gear readout
        if (grade == ShiftGrade.Perfect) fovKick = Mathf.Max(fovKick, 4f);
        switch (grade)
        {
            case ShiftGrade.Perfect: Flash("PERFECT SHIFT", Green, 0.9f); break;
            case ShiftGrade.Good:    Flash("GOOD SHIFT", Color.white, 0.9f); break;
            case ShiftGrade.Early:   Flash("EARLY SHIFT", Amber, 0.9f); break;
            case ShiftGrade.Late:    Flash("LATE SHIFT", Red, 0.9f); break;
        }
    }

    private static Color ReactionColor(float rt) => rt < 0.25f ? Green : rt < 0.45f ? Color.white : Amber;

    private void Flash(string message, Color color, float seconds)
    {
        flashMessage = message;
        flashColor   = color;
        flashTimer   = seconds;
    }

    private void UpdateFeedback(bool braking, float gas, bool over)
    {
        if (feedbackText == null) return;
        if (flashTimer > 0f) flashTimer -= Time.deltaTime;

        string msg = null;
        Color  col = Color.white;

        if (over)
        {
            msg = null;
        }
        else if (flashTimer > 0f)
        {
            msg = flashMessage; col = flashColor;
        }
        else if (!carMoved && !autoRace)
        {
            if (!braking)
            {
                msg = greenLit ? null : "HOLD BRAKE TO STAGE";
                col = Amber;
            }
            else if (greenLit)
            {
                msg = "RELEASE BRAKE!"; col = Green;
            }
            else if (gas <= 0f)
            {
                msg = "STAGED  •  ADD GAS TO BUILD REVS";
            }
            else
            {
                msg = string.Format("{0:N0} RPM  •  RELEASE BRAKE ON GREEN", car != null ? car.currentRPM : 0f);
            }
        }
        else if (car != null && car.IsSpinning)
        {
            msg = "WHEELSPIN!"; col = Amber;
        }

        feedbackText.gameObject.SetActive(msg != null);
        if (msg != null)
        {
            feedbackText.text  = msg;
            feedbackText.color = col;
        }
    }

    // Green when a manual upshift now would be perfect, red on the limiter.
    private void UpdateRpmColor()
    {
        if (rpmFill == null || car == null) return;
        Color c = rpmFillColor;
        if (car.OnLimiter && carMoved)
        {
            // Flashing shift light at the redline — reads as "shift now" at a glance.
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 32f);
            c = Color.Lerp(Red, Color.white, pulse * 0.6f);
        }
        else if (car.isManual && carMoved && car.WheelRPM >= car.PerfectShiftRPM
                 && car.WheelRPM <= car.PerfectShiftMaxRPM)                  c = Green;
        rpmFill.color = c;
    }

    // Camera feel and HUD juice. Pure presentation: it never touches physics, timing, rewards or balance.
    private void UpdatePresentation(float speedKmh, bool boosting, bool over)
    {
        float dt = Mathf.Max(0f, Time.deltaTime);

        // Speed readout rolls toward the real value instead of snapping digit-to-digit.
        float rollRate = Mathf.Max(140f, Mathf.Abs(speedKmh - shownSpeed) * 14f);
        shownSpeed = Mathf.MoveTowards(shownSpeed, speedKmh, rollRate * dt);
        if (speedText != null) speedText.text = Mathf.Round(shownSpeed).ToString();

        // Gear readout scale-punch after a shift, decaying back to rest.
        if (gearPunch > 0f) gearPunch = Mathf.Max(0f, gearPunch - dt * 4f);
        if (gearText != null)
            gearText.rectTransform.localScale = gearBaseScale * (1f + 0.35f * gearPunch);

        // Dynamic field of view: the view eases wider as speed climbs, with a transient kick on
        // launch and under nitro, so speed reads on screen — the car's handling is untouched.
        if (cam != null && baseFov > 1f)
        {
            fovKick = Mathf.Max(0f, fovKick - dt * 12f);
            if (boosting) fovKick = Mathf.Max(fovKick, 5f);
            float speedSpan = over ? 0f : Mathf.Clamp01(speedKmh / 320f) * 8f;  // up to +8° near top speed
            float target    = baseFov + speedSpan + fovKick;
            cam.fieldOfView = Mathf.MoveTowards(cam.fieldOfView, target, 45f * dt);
        }

        // Finish card entrance: scale in (ease-out) and roll the ET up from zero. Only a completed
        // run animates — a red-light foul shows its own card without this.
        if (finishAnimating && finishAnim < 1f)
        {
            finishAnim = Mathf.Min(1f, finishAnim + dt * 2.2f);
            float e = 1f - (1f - finishAnim) * (1f - finishAnim);   // ease-out quad
            if (finishPanelRt != null)
                finishPanelRt.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, e);
            if (finishTimeText != null)
                finishTimeText.text = (finishAnim >= 1f ? finishET : Mathf.Lerp(0f, finishET, e)).ToString("F2");
        }
    }

    // ── Runtime UI for scenes built before these controls existed ─────────

    private void EnsureHudControls()
    {
        Text anyText = gearText != null ? gearText : speedText;
        if (anyText == null || anyText.canvas == null) return;
        Transform canvas = anyText.canvas.rootCanvas.transform;

        if (nitroBoost != null && canvas.Find("NOS") == null)
            MakeHoldButton(canvas, "NOS", new Vector2(-170f, 10f), new Color(0.1f, 0.3f, 0.9f, 0.85f),
                           anyText.font, nitroBoost.OnNitroDown, nitroBoost.OnNitroUp);

        if (brakeSystem != null && canvas.Find("Brake") == null)
            MakeHoldButton(canvas, "Brake", new Vector2(-170f, 75f), new Color(0.6f, 0.08f, 0.05f, 0.85f),
                           anyText.font, brakeSystem.Brake, brakeSystem.Release);

        // Shift buttons: left thumb, above the speed/RPM panels, clear of a notch. The scene builder makes
        // them in the right-hand column with Gas; they move here and grow to a thumb-sized 150x120.
        shiftUpButton   = FindOrMakeTapButton(canvas, "Shift Up", "SHIFT \u25B2", anyText.font, () => { if (car != null) car.ShiftUp(); });
        shiftDownButton = FindOrMakeTapButton(canvas, "Shift Down", "SHIFT \u25BC", anyText.font, () => { if (car != null) car.ShiftDown(); });
        float inset = SafeAreaLeftInset(anyText.canvas.rootCanvas);
        PlaceLeft(shiftUpButton, new Vector2(14f + inset, 190f));
        PlaceLeft(shiftDownButton, new Vector2(174f + inset, 190f));
        SetShiftButtonsVisible(false);

        if (feedbackText == null)
        {
            var go = new GameObject("Feedback Text", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -150f);
            rt.sizeDelta = new Vector2(1000f, 60f);
            feedbackText = go.AddComponent<Text>();
            feedbackText.font = anyText.font;
            feedbackText.fontSize = 36;
            feedbackText.alignment = TextAnchor.MiddleCenter;
            feedbackText.raycastTarget = false;
            go.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            go.SetActive(false);
        }
    }

    // The finish panel is left by tapping it (phones have no R key) and shows the cash a race paid.
    private void EnsureFinishControls()
    {
        if (finishPanel == null) return;
        // Not ?? : a missing component is a Unity "fake null" that ?? doesn't see.
        var tap = finishPanel.GetComponent<Button>();
        if (tap == null) tap = finishPanel.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;
        tap.onClick.AddListener(() => { if (finishShown) ReturnToGarage(); });

        Text hint = FindChildText(finishPanel.transform, "FP_Restart");
        if (hint != null) hint.text = "TAP  TO  CONTINUE";

        Text template = finishBestText != null ? finishBestText : finishTimeText;
        if (template == null) return;
        var go = Instantiate(template.gameObject, template.transform.parent);
        go.name = "FP_Cash";
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.2f);
        rt.anchoredPosition = Vector2.zero;
        cashEarnedText = go.GetComponent<Text>();
        cashEarnedText.color = Amber;
        cashEarnedText.fontSize = 34;
        cashEarnedText.horizontalOverflow = HorizontalWrapMode.Overflow;
        go.SetActive(false);

        doubleButton = MakePanelButton(finishPanel.transform, "FP_Double", "WATCH AD:  DOUBLE WINNINGS",
                                       new Vector2(0.5f, 0.07f), new Vector2(620f, 80f), template.font, WatchDoubleAd);
        doubleButton.SetActive(false);
    }

    private static GameObject MakePanelButton(Transform parent, string name, string label, Vector2 anchor,
                                              Vector2 size, Font font, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        go.AddComponent<Image>().color = new Color(0.1f, 0.45f, 0.15f, 1f);
        go.AddComponent<Button>().onClick.AddListener(onClick);
        var lbl = new GameObject("Label", typeof(RectTransform));
        lbl.transform.SetParent(go.transform, false);
        var lrt = (RectTransform)lbl.transform;
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.sizeDelta = Vector2.zero;
        var t = lbl.AddComponent<Text>();
        t.text = label; t.font = font; t.fontSize = 28; t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
        return go;
    }

    private static void ShowModel(CarPhysics target, CarSpec spec)
    {
        if (target == null) return;
        var visual = target.GetComponent<CarVisual>();
        if (visual == null) visual = target.gameObject.AddComponent<CarVisual>();
        visual.Show(spec);
    }

    // Camera shake, and a nitro flame made from the car's tyre smoke (so it uses a particle material the
    // scene already has, rather than looking a shader up by name).
    private void EnsureEffects()
    {
        cam = Camera.main;
        if (cam != null)
        {
            baseFov = cam.fieldOfView > 1f ? cam.fieldOfView : BaseFovFallback;
            cameraShake = cam.GetComponent<CameraShake>();
            if (cameraShake == null) cameraShake = cam.gameObject.AddComponent<CameraShake>();
        }
        if (gearText != null) gearBaseScale = gearText.rectTransform.localScale;
        if (car == null || car.tireSmokeParticles == null || car.tireSmokeParticles.Length == 0 || car.tireSmokeParticles[0] == null)
            return;
        ParticleSystem smoke = car.tireSmokeParticles[0];
        nitroFlame = Instantiate(smoke, car.transform);
        nitroFlame.name = "NitroFlame";
        nitroFlame.transform.localPosition = new Vector3(0f, 0.35f, -2.4f);
        nitroFlame.transform.localRotation = Quaternion.LookRotation(Vector3.back);
        var main = nitroFlame.main;
        main.startColor    = new ParticleSystem.MinMaxGradient(new Color(0.3f, 0.5f, 1f, 0.9f), new Color(1f, 0.55f, 0.1f, 0.9f));
        main.startSpeed    = 9f;
        main.startLifetime = 0.18f;
        main.startSize     = 0.35f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = nitroFlame.emission;
        emission.enabled = true;
        emission.rateOverTime = 120f;
        var shape = nitroFlame.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 6f;
        shape.radius = 0.08f;
        nitroFlame.Stop();
    }

    private void RecordRivalTime(float time)
    {
        if (raceSetup == null) return;
        string key = RivalBestKey(raceSetup.RivalSpec);
        float best = PlayerPrefs.GetFloat(key, 0f);
        if (best <= 0f || time < best) PlayerPrefs.SetFloat(key, time);
    }

    private static void MakeHoldButton(Transform canvas, string name, Vector2 pos, Color color, Font font,
                                       System.Action onDown, System.Action onUp)
    {
        var btnGO = new GameObject(name, typeof(RectTransform));
        btnGO.transform.SetParent(canvas, false);
        var rt = (RectTransform)btnGO.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(150f, 55f);
        btnGO.AddComponent<Image>().color = color;

        var trigger = btnGO.AddComponent<EventTrigger>();
        var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        down.callback.AddListener(_ => onDown());
        trigger.triggers.Add(down);
        var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        up.callback.AddListener(_ => onUp());
        trigger.triggers.Add(up);

        var lblGO = new GameObject("Label", typeof(RectTransform));
        lblGO.transform.SetParent(btnGO.transform, false);
        var lblRT = (RectTransform)lblGO.transform;
        lblRT.anchorMin = Vector2.zero; lblRT.anchorMax = Vector2.one; lblRT.sizeDelta = Vector2.zero;
        var lbl = lblGO.AddComponent<Text>();
        lbl.text = name.ToUpperInvariant(); lbl.font = font; lbl.fontSize = 22; lbl.color = Color.white;
        lbl.alignment = TextAnchor.MiddleCenter;
        lbl.raycastTarget = false;
    }

    private void SetShiftButtonsVisible(bool visible)
    {
        if (shiftUpButton != null && shiftUpButton.activeSelf != visible)     shiftUpButton.SetActive(visible);
        if (shiftDownButton != null && shiftDownButton.activeSelf != visible) shiftDownButton.SetActive(visible);
    }

    private static GameObject FindOrMakeTapButton(Transform canvas, string name, string label, Font font,
                                                  UnityEngine.Events.UnityAction onTap)
    {
        Transform existing = canvas.Find(name);
        if (existing != null)
        {
            // Builder-made: its persistent listener already shifts the car.
            Text t = existing.GetComponentInChildren<Text>(true);
            if (t != null) t.text = label;
            return existing.gameObject;
        }

        var btnGO = new GameObject(name, typeof(RectTransform));
        btnGO.transform.SetParent(canvas, false);
        btnGO.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 0.85f);
        btnGO.AddComponent<Button>().onClick.AddListener(onTap);
        var lblGO = new GameObject("Label", typeof(RectTransform));
        lblGO.transform.SetParent(btnGO.transform, false);
        var lblRT = (RectTransform)lblGO.transform;
        lblRT.anchorMin = Vector2.zero; lblRT.anchorMax = Vector2.one; lblRT.sizeDelta = Vector2.zero;
        var lbl = lblGO.AddComponent<Text>();
        lbl.text = label; lbl.font = font; lbl.fontSize = 28; lbl.color = Color.white;
        lbl.alignment = TextAnchor.MiddleCenter;
        lbl.raycastTarget = false;
        return btnGO;
    }

    private static void PlaceLeft(GameObject button, Vector2 pos)
    {
        var rt = (RectTransform)button.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(150f, 120f);
    }

    /// <summary>Width of a left-side notch or rounded corner, in canvas units.</summary>
    private static float SafeAreaLeftInset(Canvas canvas)
    {
        float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        return Screen.safeArea.xMin / scale;
    }

    private static Text FindChildText(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Text>(true))
            if (t.name == name) return t;
        return null;
    }
}
