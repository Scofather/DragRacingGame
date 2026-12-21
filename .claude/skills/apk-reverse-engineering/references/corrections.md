# Myth vs fact

The common "deconstruct an APK with an AI" guides circulate the same wrong claims. Check any
copied checklist against this table before trusting it.

| Myth (as commonly written) | Fact | Why it matters |
|---|---|---|
| DEX magic is `61 6e 64 6f` (`"andf"`) | DEX magic is `64 65 78 0a 30 33 35 00` (`"dex\n035\0"`) | A wrong magic check rejects every real DEX |
| A single DEX can hold 73k+ methods | One DEX references **≤ 65,536** methods; big apps are multi-dex (`classes2.dex`, …) | You miss code if you only read `classes.dex` |
| JADX outputs smali | JADX outputs **Java**; **apktool** outputs smali | You look for files that aren't there |
| Verify with `apkverify base.apk` | `apksigner verify --print-certs base.apk` | `apkverify` isn't a tool |
| 10k chars ≈ 6k tokens; Claude context ≈ 100k chars | ~4 chars/token (more for code/hex); modern context is ~200k tokens ≈ ~500k+ chars | Bad sizing either truncates or wastes budget |
| Base64 the APK into the chat; ask the model to echo its SHA-256 | A 50 MB APK ≈ 67 M base64 chars (past any window); a model can't reliably hash | Put it on disk, `sha256sum` both ends |
| `pm path` returns one APK | Often several (split APKs); native libs may be in `split_config.<abi>.apk` | Pull them all or lose the `.so`s |
| Game logic is in `MainActivity` | Unity IL2CPP: `libil2cpp.so` + `global-metadata.dat`; Mono: `Assembly-CSharp.dll` | Reading smali for a Unity game finds only stubs |
| Ask the model its `confidence`; verify only if < 0.8 | Confidence is not evidence; a model can be confident and wrong | Verify everything you'll act on (workflow §7) |
| Ignore debug/localhost URLs | A debug/staging endpoint in a release build **is** a finding | Filtering it hides a real bug |
| AES S-box `0x637c777b` proves AES | It matches **stock** AES only; tweaked ciphers won't match | Treat as a lead, not proof |
| `5f4dcc3b…cf99` is an HMAC-SHA256 | It's 32 hex = **128-bit MD5** (`MD5("password")`); HMAC-SHA256 is 64 hex | Mislabeling the algorithm breaks your repro |
| Frida needs an API key | Frida is free and open-source | — |
| A command allow-list in a tool's description blocks commands | Only the executor enforces it; the description blocks nothing | A described-but-unenforced allow-list runs anything |
| `re.search(r'\{.*\}', text).group(1)` to extract JSON | `group(1)` has no group → `IndexError` on plain JSON; use `group(0)` | The validator crashes on exactly the output it asked for |
| Class regex `^L?com\.[a-z0-9.]+$` | Rejects `com.example.MainActivity` (capitals) and non-`com` packages; use `[A-Za-z0-9_$.]` | Real class names fail validation |
| `Class.method` → file `Class/method.smali` | The method is a symbol **inside** `Class.smali` | Real methods reported "missing" |
| On a hooked app you can "reproduce or bypass" the server's checks | Reproducing a client signature to beat a server you don't control is an attack on its operator | Scope/legal line — see SKILL.md §1 |

## The one that isn't a detail

Every "extract the secret / sign like the client / bypass the check" step assumes trust can live
in the client. It can't. The APK is on the attacker's machine; its keys and logic are
extractable. A server that trusts a client-supplied score, time, purchase, or signature is
exploitable no matter how well the client hides things. The only durable fix is
server-authoritative validation. When you audit your own app, that's the finding to write up.
