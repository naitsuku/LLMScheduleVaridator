#!/bin/bash
# Usage: run_app.sh <seconds> <shot.png> [args...]   (run under xvfb-run)
POC=$(cd "$(dirname "$0")/.." && pwd)
: "${GE_WORK:?set GE_WORK to the work directory}"
S=$GE_WORK
export DOTNET_STARTUP_HOOKS=$POC/StartupHook/out/GitExtensions.Win32StubHook.dll GE_WIN32STUB=$POC/Win32Stub/libgewin32stub.so GE_WIN32STUB_LOG=1 GE_SOFTWARE_RENDERING=1
export PATH=$S/dotnet:$PATH DOTNET_NOLOGO=1 DOTNET_ROOT=$S/dotnet HOME=$S/demo/home
mkdir -p $HOME
secs=$1; shot=$2; shift 2
cd ${REPO:-$S/demo/repo}
$S/src/gitextensions/artifacts/Debug/bin/GitExtensions/net10.0/GitExtensions "$@" > $S/app.log 2>&1 &
pid=$!
sleep $secs
xwininfo -root -tree > $S/xwin.txt 2>&1; import -window root $shot 2>>$S/import.log
[ -n "$STACK" ] && $S/tools/dotnet-stack report -p $pid > $S/stack.txt 2>&1
kill $pid 2>/dev/null; sleep 1; kill -9 $pid 2>/dev/null
