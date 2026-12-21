---
name: apk-reverse-engineering
description: Use when reverse-engineering or security-auditing an Android app you own or are authorized to test — unpacking an APK/AAB, reading DEX/smali or Unity IL2CPP/Mono logic, inspecting native .so libraries, or analyzing network traffic and client-server validation. Triggers include "decompile this APK", "what's in this app", "is my app leaking secrets", "how does this game talk to its server", apktool, jadx, frida, mitmproxy, IL2CPP, smali. Treats the client as untrusted and keeps trust on the server; not a cheating guide.
---

A static-then-dynamic workflow for taking an Android app apart and understanding how it works,
with the correct tools and the correct facts. Most naive "APK + AI" guides repeat the same
wrong claims (DEX magic, `apkverify`, MD5 mislabeled as HMAC, confidence scores as proof); this
skill is the corrected version.

## 1. Gate on authorization — do this first, every time

Proceed only on an app **you own**, or that you have **explicit written permission** to test
(pentest engagement, CTF, coordinated disclosure). Decompilation for security research and
interoperability is broadly lawful; **defeating another party's protections, or reproducing a
client's signing to beat a server you don't control, is an attack on that operator** and is out
of scope. If the aim is "cheat in someone else's game," stop here.

If the app is **your own and you have the source, read the source** — this workflow is for when
you only have the binary, or must confirm what the binary actually exposes.

## 2. Pick your path by what you're after

| Goal | Go to |
|---|---|
| Just get it open and triaged fast | run the triage script (below), then `references/workflow.md` §1–3 |
| Read the app's logic | `references/workflow.md` §2–4 — and §3's engine table decides *where* the logic is |
| Understand/audit native `.so` | `references/workflow.md` §5 |
| Watch it at runtime (Frida) | `references/workflow.md` §6 |
| Reverse the network protocol / validation | `references/workflow.md` §8 |
| Check an AI's or a teammate's claim | `references/workflow.md` §7 + `bash scripts/verify_claims.py` |
| "Is this guide/claim right?" | `references/corrections.md` — myth-vs-fact table |

**`references/workflow.md`** holds the eight stages in full (acquire → unpack → classify →
static → native → dynamic → verify → network), each with exact commands.
**`references/corrections.md`** is the differentiator: every wrong "fact" the common pipelines
teach, with the correct one and why it matters. Read it before trusting any copied RE checklist.

## 3. One-command triage

```bash
bash scripts/triage.sh /abs/path/to/app.apk
```

Read-only. Hashes the file, verifies the signature if `apksigner` is present, unpacks to a temp
dir, classifies the app (Unity IL2CPP / Mono / NDK-native / plain Android — this decides where
the logic lives), counts DEX method tables, lists native libs, and greps for hard-coded
URLs/keys/secrets. It degrades gracefully, naming any missing tool instead of failing. It never
touches a device and never writes into the repo.

## 4. Verify claims, don't trust confidence

When a claim matters — a method exists, a symbol is at an offset, a URL is present — check it
against the artifact. A model's self-reported `confidence` is not evidence; a model can be 95%
sure and wrong.

```bash
python3 -I scripts/verify_claims.py --decoded ./decoded --lib ./raw/lib/arm64-v8a/libfoo.so claims.json
```

It resolves a claimed `class.method` to the right smali file (the method is a symbol *inside*
`Class.smali`, not a file `Class/method.smali`), greps symbols with `readelf`, checks strings,
and parses model JSON correctly (whole-object match, real class-name charset). See §7 of the
workflow for the claim schema.

## Core principles (the whole skill in five lines)

- **The client is untrusted.** Anything shipped in the APK — keys, logic, signatures — is
  extractable. The fix for a leaked secret is never "hide it better," it's "move it server-side."
- **Trust lives on the server.** A valid signature proves integrity in transit, not that the
  contents are legitimate. The server must independently re-validate scores, times, currency,
  purchases. An offline single-player app has nothing to validate.
- **Verify against the file, not against fluency.** Plausible wrong answers are the default
  failure mode. Grep/readelf/strings every claim you'll act on.
- **Right tool, right layer.** JADX for Java, apktool for smali, Il2CppDumper for Unity IL2CPP,
  dnSpy for Unity Mono, a disassembler for native. Using the wrong one wastes hours.
- **Authorization is a precondition, not a footnote.** Re-check it whenever the target isn't
  yours.
