# The eight stages

Each stage lists exact commands. For any claim a stage (or an AI) produces, confirm it at §7.

## Harness note

In an agent harness with file and shell tools, skip the "paste base64 into chat / ask the model
to echo a checksum" dance: it doesn't scale (a 50 MB APK is ~67 M base64 chars, past any context
window) and a model can't reliably hash or count characters. Put the artifact on disk; let the
tools `grep`, `readelf`, and `sha256sum` it.

## 1. Acquire and verify

```bash
adb shell pm path com.example.app          # often prints SEVERAL lines (split APKs)
adb pull <each path>                         # pull them all, or you lose the native libs
apksigner verify --print-certs base.apk      # NOT "apkverify"; shows signer + cert SHA-256
sha256sum base.apk                           # record it; ground-truth hash
```

Split APKs (`base.apk` + `split_config.*`) are normal; the ABI/native code often lives in
`split_config.arm64_v8a.apk`, not `base.apk`.

## 2. Unpack

```bash
apktool d -o decoded base.apk    # decoded AndroidManifest.xml, resources.arsc, res/, smali/
jadx -d jadx base.apk            # readable Java — use this for logic
unzip -o base.apk -d raw         # lib/<abi>/*.so, assets/, classes*.dex, META-INF/
```

apktool outputs **smali**; JADX outputs **Java**. Don't expect `.smali` under JADX.

## 3. Classify — this decides where the logic is

```bash
ls raw/lib/*/ ; ls raw/assets/bin/Data/Managed 2>/dev/null
```

| Shipped as | Logic lives in | Read it with |
|---|---|---|
| Native (NDK) | `lib/<abi>/*.so` | §5 |
| Unity IL2CPP | `lib/<abi>/libil2cpp.so` + `assets/bin/Data/Managed/Metadata/global-metadata.dat` | Il2CppDumper (reconstructs C# names) |
| Unity Mono | `assets/bin/Data/Managed/Assembly-CSharp.dll` | dnSpy / ILSpy (near-source C#) |
| Plain Android | `classes*.dex` | JADX (§2) |

For a Unity IL2CPP game, `MainActivity` is a stub — logic is in `libil2cpp.so`. As the author:
your method names ship in `global-metadata.dat` unless you strip/obfuscate.

## 4. Static triage of DEX/Java

```bash
grep -rniE 'https?://|api[_-]?key|secret|password|token|BEGIN [A-Z ]*PRIVATE KEY' jadx/sources/
grep -rn  'System.loadLibrary\|native ' jadx/sources/      # JNI entry points
aapt2 dump badging base.apk                                 # permissions, components, SDK levels
```

Flag **every** hard-coded URL/key/secret, **including debug/staging** ones — a staging endpoint
in a release build is a finding, not noise.

## 5. Native libraries (.so)

```bash
file    lib/arm64-v8a/libfoo.so
readelf -d lib/arm64-v8a/libfoo.so | grep NEEDED       # linked libs (libcrypto => crypto present)
nm -D --demangle lib/arm64-v8a/libfoo.so               # dynamic symbols (empty if stripped)
objdump -T lib/arm64-v8a/libfoo.so | grep Java_        # statically-registered JNI exports
strings -n 8 lib/arm64-v8a/libfoo.so | grep -iE 'http|tracerpid|magisk|frida'
```

Dynamic JNI registration shows no `Java_*` symbols — start from `JNI_OnLoad` / `RegisterNatives`
in a disassembler (Ghidra headless, radare2 `afl`/`pdf`). The AES S-box constant `0x637c777b`
and SHA-256 init words match **stock** crypto only; a tweaked cipher won't match — treat a hit as
a lead, not proof.

## 6. Dynamic analysis (device/emulator you control)

Frida is **free and open-source — no API key.**

```bash
frida -U -f com.example.app -l hook.js        # spawn + load script on a rooted device/emulator
```

Observe your own app's runtime (a method's args/return, what libraries load). Certificate-pinning
and anti-tamper bypass are standard in **authorized** testing and CTFs; on targets you don't
control they may be illegal (see SKILL.md §1).

## 7. Verify every claim against the artifact

```bash
# "class com.example.Game.onCreate exists" -> split the METHOD off, grep the CLASS file
grep -n 'onCreate' decoded/smali/com/example/Game.smali        # NOT .../Game/onCreate.smali
# "exports initGame at 0x1a2c0"
readelf -sW lib/arm64-v8a/libfoo.so | grep initGame
# "URL https://api.example.com present"
strings raw/classes.dex | grep -F 'api.example.com'
```

Claim schema consumed by `scripts/verify_claims.py`:

```json
{ "methods": ["com.example.Game.onCreate"],
  "symbols": ["initGame", "JNI_OnLoad"],
  "strings": ["api.example.com"] }
```

If you validate model JSON yourself: match the **whole** object
(`re.search(r'\{.*\}', text, re.S).group(0)` — `group(1)` crashes on plain JSON) and allow real
class names (`[A-Za-z0-9_$.]`, capitals and any package, not just lowercase `com.`).

## 8. Network traffic and client-server validation

Capture on a controlled device (mitmproxy with your own CA, or a Frida socket hook), then:

1. Identify the protocol — JSON/REST, HTTP/2, protobuf (varint field tags, not a magic header),
   or length-prefixed custom binary.
2. Find the validation artifact — a `signature`/`hmac`/`sig` field beside `timestamp`/`nonce`.
3. Recompute and compare against the capture.

**Signature length names the algorithm:** 32 hex chars = **128-bit MD5**
(`5f4dcc3b5aa765d61d8327deb882cf99` is literally `MD5("password")`); **HMAC-SHA256 is 64 hex
chars.** Don't mislabel a 32-char value as HMAC-SHA256.

Design rule for your own backend: a valid signature proves integrity, not legitimacy. The HMAC
key lives on the server, never in the APK, and the server independently re-validates everything
that matters. An offline single-player app has nothing to validate here.

## Automating into a pipeline — pitfalls

- **Don't silently drop failures.** A loop that prints "verification failed" then `continue`s
  leaves gaps with no warning. Collect failures and surface them.
- **Redact before logging.** Decompiled code can contain keys; "log everything" and "never log
  secrets" conflict unless you scrub first.
- **Re-verify retries.** A refined-prompt result isn't trustworthy until it passes §7 too.
- **An allow-list in a tool's *description* enforces nothing** — reject the command in the
  executor, or the model can run anything.
