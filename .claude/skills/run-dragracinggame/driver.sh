#!/usr/bin/env bash
# Headless checks for the Unity drag racing game (the Unity editor itself can't run in a container).
#   driver.sh check            compile Assets/Scripts + Assets/Editor against Unity reference assemblies
#   driver.sh sim run [opts]   one quarter-mile run of the real DragDrivetrain.cs (see sim/Program.cs)
#   driver.sh sim rivals       each rival difficulty vs reference player runs, per weather
#   driver.sh sim selftest     rival balance rules; exits 1 if one breaks
#   driver.sh test             unit tests of the career rules (Tests/CareerTests)
# Builds happen in /tmp/dragracing-driver so the repo stays clean.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo="$(cd "$here/../../.." && pwd)"
work="${DRIVER_WORK:-/tmp/dragracing-driver}"
export REPO="$repo" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

# Errors in Assets/Editor that come from the reference assemblies being Unity 2021.3, not Unity 6:
# FindObjectsByType() without arguments and the Input System package are missing there.
known='FindObjectsByType|UnityEngine.InputSystem|namespace name .InputSystem.'

case "${1:-}" in
  check)
    rm -rf "$work/check" && mkdir -p "$work" && cp -r "$here/check" "$work/check"
    out="$(dotnet build "$work/check/check.csproj" -p:REPO="$repo" -nologo 2>&1 || true)"
    errs="$(grep -E ' error ' <<<"$out" | sed 's/ \[.*\]$//' | sort -u || true)"
    real="$(grep -Ev "$known" <<<"$errs" || true)"
    skipped="$(grep -Ec "$known" <<<"$errs" || true)"
    if [ -n "$real" ]; then echo "$real"; echo "CHECK FAILED"; exit 1; fi
    echo "CHECK OK (ignored $skipped known Unity-6-only errors in Assets/Editor)"
    ;;
  sim)
    shift
    rm -rf "$work/sim" && mkdir -p "$work" && cp -r "$here/sim" "$work/sim"
    dotnet build "$work/sim/sim.csproj" -p:REPO="$repo" -nologo -v q -o "$work/sim/out" >/dev/null
    dotnet "$work/sim/out/sim.dll" "$@"
    ;;
  test)
    mkdir -p "$work/tests"
    dotnet test "$repo/Tests/CareerTests/CareerTests.csproj" -p:REPO="$repo" --nologo \
      -p:BaseOutputPath="$work/tests/bin/" -p:BaseIntermediateOutputPath="$work/tests/obj/"
    ;;
  *)
    sed -n '2,8p' "$0"; exit 2 ;;
esac
