#!/usr/bin/env bash
# Read-only triage of an Android app you own or are authorized to test.
# Usage: bash triage.sh /abs/path/to/app.apk  [workdir]
# Does NOT touch any device and does NOT write into your repo. Output goes to a temp workdir.
set -uo pipefail

APK="${1:-}"
if [ -z "$APK" ] || [ ! -f "$APK" ]; then
  echo "usage: bash triage.sh /abs/path/to/app.apk [workdir]" >&2
  echo "  (run static analysis only on an app you own or are authorized to test)" >&2
  exit 2
fi

WORK="${2:-$(mktemp -d "${TMPDIR:-/tmp}/apk-triage.XXXXXX")}"
mkdir -p "$WORK"
RAW="$WORK/raw"

have() { command -v "$1" >/dev/null 2>&1; }
note_missing() { echo "   (skipped: '$1' not installed)"; }
hr() { printf '\n== %s ==\n' "$1"; }

echo "APK:     $APK"
echo "workdir: $WORK"

hr "1. identity"
if have sha256sum; then sha256sum "$APK"; else shasum -a 256 "$APK" 2>/dev/null || note_missing sha256sum; fi
if have apksigner; then apksigner verify --print-certs "$APK" 2>&1 | head -20; else note_missing apksigner; fi

hr "2. unpack"
if have unzip; then
  unzip -o -q "$APK" -d "$RAW" && echo "   extracted to $RAW"
else
  note_missing unzip; echo "   cannot continue without unzip"; exit 1
fi

hr "3. classify (where the logic lives)"
engine="plain Android (DEX)"
if   ls "$RAW"/lib/*/libil2cpp.so           >/dev/null 2>&1; then engine="Unity IL2CPP  -> lib/*/libil2cpp.so + global-metadata.dat (use Il2CppDumper)"
elif ls "$RAW"/assets/bin/Data/Managed/Assembly-CSharp.dll >/dev/null 2>&1; then engine="Unity Mono    -> Assembly-CSharp.dll (use dnSpy/ILSpy)"
elif ls "$RAW"/lib/*/*.so                   >/dev/null 2>&1; then engine="Native (NDK)  -> lib/*/*.so (use readelf/nm/disassembler)"
fi
echo "   $engine"

hr "4. native libraries"
if ls "$RAW"/lib/*/*.so >/dev/null 2>&1; then
  for so in "$RAW"/lib/*/*.so; do printf '   %s  (%s bytes)\n' "${so#$RAW/}" "$(wc -c <"$so")"; done
else echo "   none"; fi

hr "5. DEX method tables"
n=0
for dex in "$RAW"/classes*.dex; do [ -f "$dex" ] || continue; n=$((n+1)); done
echo "   $n DEX file(s) (each references <= 65536 methods; >1 means multi-dex)"

hr "6. hard-coded secrets / URLs (static grep)"
PAT='https?://|api[_-]?key|secret|passwo?rd|token|AIza[0-9A-Za-z_-]{20,}|AKIA[0-9A-Z]{16}|BEGIN [A-Z ]*PRIVATE KEY'
scan_dir=""
if   have jadx && [ ! -d "$WORK/jadx" ]; then jadx -d "$WORK/jadx" "$APK" >/dev/null 2>&1 && scan_dir="$WORK/jadx"; fi
if [ -z "$scan_dir" ] && have apktool && [ ! -d "$WORK/decoded" ]; then apktool d -o "$WORK/decoded" "$APK" >/dev/null 2>&1 && scan_dir="$WORK/decoded"; fi
if [ -n "$scan_dir" ]; then
  grep -rniaE "$PAT" "$scan_dir" 2>/dev/null | grep -viE '/(android|androidx|kotlin|com/google/android)/' \
    | sed -E 's/(key|secret|token|passwo?rd)([\"'\'' ]*[:=][[:space:]]*)[^ \"]+/\1\2<redacted>/I' \
    | cut -c1-200 | head -40 || echo "   none matched"
  echo "   (full source for manual review: $scan_dir)"
else
  echo "   no jadx/apktool; falling back to 'strings' on DEX"
  if have strings; then
    for dex in "$RAW"/classes*.dex; do [ -f "$dex" ] || continue; strings -n 8 "$dex"; done \
      | grep -Eiao 'https?://[^"'\'' )]+' | sort -u | head -40 || echo "   none matched"
  else note_missing strings; fi
fi

hr "next"
echo "   logic:   see the engine line in section 3, then references/workflow.md"
echo "   verify:  python3 -I scripts/verify_claims.py --decoded $WORK/decoded <claims.json>"
echo "   leaked secret? the fix is move it server-side, not hide it better."
