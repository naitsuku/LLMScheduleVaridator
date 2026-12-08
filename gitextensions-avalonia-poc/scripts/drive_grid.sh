#!/bin/bash
# Exercises the revision grid of FormBrowse with xdotool (run under xvfb-run) and takes screenshots after each step.
# Usage: drive_grid.sh <repo> <outdir>
POC=$(cd "$(dirname "$0")/.." && pwd)
: "${GE_WORK:?set GE_WORK to the work directory}"
S=$GE_WORK; repo=$1; out=$2
mkdir -p "$out"
export DOTNET_STARTUP_HOOKS=$POC/StartupHook/out/GitExtensions.Win32StubHook.dll GE_WIN32STUB=$POC/Win32Stub/libgewin32stub.so GE_SOFTWARE_RENDERING=1
export PATH=$S/dotnet:$PATH DOTNET_NOLOGO=1 DOTNET_ROOT=$S/dotnet HOME=$S/demo/home
export GE_SHIM_AUTOCLOSE=${GE_SHIM_AUTOCLOSE:-"FormChooseTranslation=Cancel,Form=No,FormSettings=Cancel"}
cd "$repo"
$S/src/gitextensions/artifacts/Debug/bin/GitExtensions/net10.0/GitExtensions browse "$repo" > "$out/app.log" 2>&1 &
pid=$!
shot() { sleep 1.5; import -window root "$out/$1.png" 2>/dev/null; echo "shot $1"; }
for i in $(seq 1 60); do
  win=$(xdotool search --onlyvisible --name "$(basename "$repo") .*Git Extensions" 2>/dev/null | head -1)
  [ -n "$win" ] && break; sleep 1
done
[ -z "$win" ] && { echo "FormBrowse not found"; kill $pid; exit 1; }
sleep ${SETTLE:-8}
xdotool windowsize "$win" 1300 850; xdotool windowmove "$win" 0 0; sleep 2
eval "$(xdotool getwindowgeometry --shell "$win")"
echo "window $WINDOW at $X,$Y ${WIDTH}x$HEIGHT"
gx=$((X + 700)); gy=$((Y + 150))   # a point inside the revision grid
shot 01_loaded
if [ -n "$LINK_XY" ]; then xdotool mousemove $((X + ${LINK_XY% *})) $((Y + ${LINK_XY#* })); sleep 0.5; xdotool click 1; shot 01b_link_click; fi
xdotool mousemove $gx $gy; xdotool click --repeat 5 --delay 50 5; shot 02_wheel_down
xdotool mousemove $gx $((gy + 40)); sleep 0.3; xdotool click 1; shot 03_click_row
xdotool key Down Down Down; shot 04_key_down
xdotool keydown shift key Down Down keyup shift; shot 05_shift_select
xdotool key End; shot 06_end
xdotool key Home; shot 07_home
xdotool key Page_Down; shot 08_pagedown
xdotool mousemove $gx $((gy + 60)); sleep 0.3; xdotool click 3; shot 09_context_menu
xdotool key Escape; sleep 0.5
xdotool mousemove $((X + 330)) $((gy + 20)); sleep 2.5; shot 10_hover_graph
kill $pid 2>/dev/null; sleep 1; kill -9 $pid 2>/dev/null
grep -v '^\[win32stub\]' "$out/app.log" | head -20
