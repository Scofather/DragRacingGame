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
    public Text weatherChoiceText;
    public Text difficultyChoiceText;
    public Text gearboxChoiceText;   // created at runtime when the scene lacks it
    public Text launchChoiceText;    // created at runtime when the scene lacks it
    public Text menuBestText;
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
    private const string DifficultyKey = "Difficulty";
    private const string WeatherKey    = "Weather";
    private const string GearboxKey    = "Gearbox";
    private const string LaunchKey     = "LaunchRPM";

    private static readonly string[] DifficultyNames    = { "EASY", "MEDIUM", "HARD" };
    private static readonly float[]  DifficultyBias     = { 0.89f, 0.94f, 1.00f };
    private static readonly float[]  DifficultyReaction = { 0.55f, 0.35f, 0.22f };
    private static readonly float[]  DifficultySkill    = { 0.15f, 0.55f, 0.90f };
    private static readonly string[] WeatherNames       = { "SUNNY", "RAIN", "SNOW" };
    private static readonly string[] GearboxNames       = { "AUTO", "MANUAL" };
    private static readonly float[]  LaunchRPMs         = { 2000f, 3000f, 4000f, 5000f, 6000f };

    private static readonly Color Green  = new Color(0.15f, 0.9f, 0.15f);
    private static readonly Color Red    = new Color(1f, 0.25f, 0.2f);
    private static readonly Color Amber  = new Color(1f, 0.7f, 0.1f);

    private int   difficulty = 1;
    private int   weather    = 0;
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

    public void OnGasPedalDown() => isHoldingGas = true;
    public void OnGasPedalUp()   => isHoldingGas = false;

    private void Start()
    {
        difficulty  = Mathf.Clamp(PlayerPrefs.GetInt(DifficultyKey, 1), 0, DifficultyNames.Length - 1);
        weather     = Mathf.Clamp(PlayerPrefs.GetInt(WeatherKey, 0), 0, WeatherNames.Length - 1);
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

        ApplyWeather();
        EnsureHudControls();
        EnsureMenuControls();

        inMenu = startPanel != null;
        if (inMenu)
        {
            startPanel.SetActive(true);
            if (countdownText != null) countdownText.gameObject.SetActive(false);
            if (menuBestText != null)
            {
                float best = PlayerPrefs.GetFloat(BestTimeKey, 0f);
                menuBestText.text = best > 0f ? string.Format("BEST   {0:F2}s", best) : "";
            }
            RefreshMenu();
        }
        else
        {
            StartCountdown();
        }
    }

    private void OnDestroy()
    {
        if (car != null) car.Shifted -= OnShifted;
    }

    // ── Menu ───────────────────────────────────────────────────────────────

    public void CycleWeather()
    {
        if (!inMenu) return;
        weather = (weather + 1) % WeatherNames.Length;
        ApplyWeather();
        RefreshMenu();
    }

    public void CycleDifficulty()
    {
        if (!inMenu) return;
        difficulty = (difficulty + 1) % DifficultyNames.Length;
        RefreshMenu();
    }

    public void CycleGearbox()
    {
        if (!inMenu) return;
        gearbox = (gearbox + 1) % GearboxNames.Length;
        RefreshMenu();
    }

    public void CycleLaunchRPM()
    {
        if (!inMenu) return;
        launchIndex = (launchIndex + 1) % LaunchRPMs.Length;
        RefreshMenu();
    }

    public void BeginRace()
    {
        if (!inMenu) return;
        inMenu = false;
        startPanel.SetActive(false);
        PlayerPrefs.SetInt(DifficultyKey, difficulty);
        PlayerPrefs.SetInt(WeatherKey, weather);
        PlayerPrefs.SetInt(GearboxKey, gearbox);
        PlayerPrefs.SetInt(LaunchKey, launchIndex);
        PlayerPrefs.Save();
        StartCountdown();
    }

    private void StartCountdown()
    {
        if (car != null)
        {
            car.isManual  = gearbox == 1 && !autoRace;
            car.launchRPM = autoRace ? car.IdealLaunchRPM() : LaunchRPMs[launchIndex];
        }
        if (aiOpponent != null)
        {
            aiOpponent.Configure(DifficultyBias[difficulty], DifficultyReaction[difficulty], DifficultySkill[difficulty]);
            aiOpponent.Stage();
        }
    }

    private void ApplyWeather()
    {
        if (weatherSystem == null) return;
        weatherSystem.currentWeather = (WeatherSystem.WeatherType)weather;
        weatherSystem.Refresh(); // now, so launch RPMs picked this frame see the new grip
    }

    private void RefreshMenu()
    {
        if (weatherChoiceText != null)    weatherChoiceText.text    = "WEATHER:  " + WeatherNames[weather];
        if (difficultyChoiceText != null) difficultyChoiceText.text = "RIVAL:  " + DifficultyNames[difficulty];
        if (gearboxChoiceText != null)    gearboxChoiceText.text    = "GEARBOX:  " + GearboxNames[gearbox];
        if (launchChoiceText != null)     launchChoiceText.text     = string.Format("LAUNCH RPM:  {0:N0}", LaunchRPMs[launchIndex]);
    }

    // ── Race loop ──────────────────────────────────────────────────────────

    private void Update()
    {
        if (inMenu)
        {
            SetShiftButtonsVisible(false);
            if (Input.GetKeyDown(KeyCode.W)) CycleWeather();
            if (Input.GetKeyDown(KeyCode.D)) CycleDifficulty();
            if (Input.GetKeyDown(KeyCode.T)) CycleGearbox();
            if (Input.GetKeyDown(KeyCode.L)) CycleLaunchRPM();
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                BeginRace();
            return;
        }

        bool finished = raceTimer != null && raceTimer.IsFinished;
        bool over     = finished || fouled;

        if (over && (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space)))
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        if (nitroBoost != null) nitroBoost.canUse = carMoved && !over;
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
                    Flash(string.Format("REACTION  {0:F3}s", reactionTime), ReactionColor(reactionTime), 1.6f);
                }
            }

            maxSpeed = Mathf.Max(maxSpeed, car.velocity * 3.6f);

            if (speedText != null) speedText.text = Mathf.Round(car.velocity * 3.6f).ToString();
            if (gearText != null)  gearText.text  = car.currentGear.ToString();
            if (rpmBar != null)    rpmBar.value   = car.currentRPM / car.maxRPM;
            UpdateRpmColor();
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
            float best = PlayerPrefs.GetFloat(BestTimeKey, 0f);
            finishBestText.text = best > 0f ? string.Format("BEST   {0:F2}s", best) : "";
        }
    }

    private void ShowFinish()
    {
        finishShown = true;

        // The rival crossing first is a loss; a lost run is not saved as a best time. Compare the crossing
        // times, not who was noticed first: both cars can cross in the same frame.
        bool  lost    = aiOpponent != null && aiOpponent.HasFinished && aiOpponent.FinishTime < raceTimer.FinalTime;
        float best    = PlayerPrefs.GetFloat(BestTimeKey, 0f);
        bool  newBest = !lost && (best <= 0f || raceTimer.FinalTime < best);
        if (newBest)
        {
            PlayerPrefs.SetFloat(BestTimeKey, raceTimer.FinalTime);
            PlayerPrefs.Save();
        }

        if (finishPanel == null) return;
        finishPanel.SetActive(true);
        if (finishTimeText != null)
            finishTimeText.text = raceTimer.FinalTime.ToString("F2");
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
        if (car.OnLimiter && carMoved)                                       c = Red;
        else if (car.isManual && carMoved && car.WheelRPM >= car.PerfectShiftRPM) c = Green;
        rpmFill.color = c;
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

    private void EnsureMenuControls()
    {
        if (startPanel == null) return;
        Transform panel = startPanel.transform;

        Button template = difficultyChoiceText != null ? difficultyChoiceText.GetComponentInParent<Button>(true) : null;
        if (template != null)
        {
            if (gearboxChoiceText == null) gearboxChoiceText = CloneMenuButton(template, "GearboxButton", CycleGearbox);
            if (launchChoiceText == null)  launchChoiceText  = CloneMenuButton(template, "LaunchButton", CycleLaunchRPM);
        }

        SetMenuY(panel, "WeatherButton",    0.63f);
        SetMenuY(panel, "DifficultyButton", 0.55f);
        SetMenuY(panel, "GearboxButton",    0.47f);
        SetMenuY(panel, "LaunchButton",     0.39f);
        SetMenuY(panel, "StartButton",      0.27f);
        SetMenuY(panel, "SP_Hint",          0.185f);
        SetMenuY(panel, "SP_Controls",      0.145f);
        SetMenuY(panel, "SP_Best",          0.08f);

        Text hint = FindChildText(panel, "SP_Hint");
        if (hint != null) hint.horizontalOverflow = HorizontalWrapMode.Overflow;
        if (hint != null) hint.text = "W  WEATHER   •   D  RIVAL   •   T  GEARBOX   •   L  LAUNCH RPM   •   ENTER  START";
        Text controls = FindChildText(panel, "SP_Controls");
        if (controls != null) controls.horizontalOverflow = HorizontalWrapMode.Overflow;
        if (controls != null)
            controls.text = "HOLD BRAKE (B / SPACE) + GAS TO STAGE, RELEASE ON GREEN   •   E / Q  SHIFT   •   N  NITRO";
    }

    private Text CloneMenuButton(Button template, string name, UnityEngine.Events.UnityAction onClick)
    {
        var go = Instantiate(template.gameObject, template.transform.parent);
        go.name = name;
        var btn = go.GetComponent<Button>();
        btn.onClick = new Button.ButtonClickedEvent(); // drop the template's persistent listener
        btn.onClick.AddListener(onClick);
        return go.GetComponentInChildren<Text>(true);
    }

    private static void SetMenuY(Transform panel, string name, float y)
    {
        var rt = panel.Find(name) as RectTransform;
        if (rt == null) return;
        rt.anchorMin = new Vector2(rt.anchorMin.x, y);
        rt.anchorMax = new Vector2(rt.anchorMax.x, y);
        rt.pivot     = new Vector2(rt.pivot.x, y);
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, 0f);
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
