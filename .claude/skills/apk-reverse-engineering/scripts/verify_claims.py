#!/usr/bin/env python3
"""Verify AI/human claims about a decompiled app against the real artifacts.

Run isolated:  python3 -I verify_claims.py --decoded ./decoded [--lib libfoo.so] claims.json

claims.json (a JSON object; a model's raw reply is also accepted -- the first {...} is used):
    { "methods": ["com.example.Game.onCreate"],   # symbol INSIDE Class.smali, not a file path
      "symbols": ["initGame", "JNI_OnLoad"],       # dynamic symbols in --lib
      "strings": ["api.example.com"] }             # literals anywhere under --decoded

Exit code 0 only if every claim verified. This exists because plausible-but-wrong
method names and offsets are the default failure mode; a self-reported confidence is not proof.
"""
import argparse, json, re, subprocess, sys
from pathlib import Path


def extract_json(text):
    """Whole-object match. group(0), not group(1): plain JSON has no capture group."""
    text = text.strip()
    try:
        return json.loads(text)
    except json.JSONDecodeError:
        pass
    m = re.search(r"```json\s*(\{.*?\})\s*```", text, re.S)  # fenced form has a real group 1
    if m:
        return json.loads(m.group(1))
    m = re.search(r"\{.*\}", text, re.S)                      # bare object: group(0)
    if not m:
        raise ValueError("no JSON object found")
    return json.loads(m.group(0))


# Real class names have capitals, '$', '_', and packages other than com. (not ^L?com\.[a-z0-9.]+$)
CLASS_RE = re.compile(r"^[A-Za-z_$][A-Za-z0-9_$]*(\.[A-Za-z_$][A-Za-z0-9_$]*)+$")


def verify_method(decoded, dotted):
    """'com.example.Game.onCreate' -> method 'onCreate' is a symbol INSIDE com/example/Game.smali."""
    if not CLASS_RE.match(dotted):
        return False, f"not a valid class.method name: {dotted!r}"
    cls, method = dotted.rsplit(".", 1)
    smali = Path(decoded) / "smali" / (cls.replace(".", "/") + ".smali")
    hits = list(Path(decoded).glob(f"smali*/{cls.replace('.', '/')}.smali")) if not smali.exists() else [smali]
    if not hits:
        return False, f"class file not found for {cls}"
    for f in hits:
        for line in f.read_text(errors="replace").splitlines():
            if line.lstrip().startswith(".method") and re.search(rf"\b{re.escape(method)}\(", line):
                return True, f"{f}: {line.strip()}"
    return False, f"method {method!r} not defined in {hits[0]}"


def verify_symbol(lib, sym):
    if not lib:
        return False, "no --lib given"
    try:
        out = subprocess.run(["readelf", "-sW", lib], capture_output=True, text=True, timeout=60).stdout
    except (FileNotFoundError, subprocess.SubprocessError) as e:
        return False, f"readelf unavailable: {e}"
    for line in out.splitlines():
        if re.search(rf"\b{re.escape(sym)}\b", line):
            return True, line.strip()
    return False, f"symbol {sym!r} not in {lib}"


def verify_string(decoded, needle):
    try:
        r = subprocess.run(["grep", "-rolF", needle, str(decoded)], capture_output=True, text=True, timeout=120)
    except (FileNotFoundError, subprocess.SubprocessError) as e:
        return False, f"grep unavailable: {e}"
    if r.stdout.strip():
        return True, r.stdout.splitlines()[0]
    return False, f"string {needle!r} not found under {decoded}"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("claims", help="claims JSON file, or '-' for stdin")
    ap.add_argument("--decoded", default=".", help="apktool output dir (for methods/strings)")
    ap.add_argument("--lib", help="a .so file (for symbols)")
    a = ap.parse_args()

    raw = sys.stdin.read() if a.claims == "-" else Path(a.claims).read_text(errors="replace")
    try:
        claims = extract_json(raw)
    except (ValueError, json.JSONDecodeError) as e:
        print(f"could not parse claims: {e}", file=sys.stderr)
        return 2

    ok = True
    for kind, items in (("methods", claims.get("methods", [])),
                        ("symbols", claims.get("symbols", [])),
                        ("strings", claims.get("strings", []))):
        for item in items:
            if kind == "methods":
                passed, detail = verify_method(a.decoded, item)
            elif kind == "symbols":
                passed, detail = verify_symbol(a.lib, item)
            else:
                passed, detail = verify_string(a.decoded, item)
            ok = ok and passed
            print(f"[{'OK ' if passed else 'XX '}] {kind[:-1]:7} {item}\n        {detail}")

    print("\nRESULT:", "all claims verified" if ok else "UNVERIFIED claims present -> do not act on them")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
