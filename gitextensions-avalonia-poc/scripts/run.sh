#!/bin/bash
# Starts the built GitExtensions in the foreground on macOS or Linux (needs a display; on a headless Linux use xvfb-run).
# Usage: scripts/run.sh [GitExtensions arguments...]     e.g. scripts/run.sh browse ~/src/myrepo
# Environment: GE_WORK (default ~/ge-work), GE_ISOLATED_HOME=1 to keep settings under $GE_WORK/demo/home.
POC=$(cd "$(dirname "$0")/.." && pwd)
export GE_WORK=${GE_WORK:-$HOME/ge-work}
[ "$(uname -s)" = Darwin ] && ext=dylib || ext=so
export DOTNET_STARTUP_HOOKS=$POC/StartupHook/out/GitExtensions.Win32StubHook.dll
export GE_WIN32STUB=$POC/Win32Stub/libgewin32stub.$ext
export DOTNET_ROOT=$GE_WORK/dotnet PATH=$GE_WORK/dotnet:$PATH DOTNET_NOLOGO=1
export GE_SHIM_AUTOCLOSE=${GE_SHIM_AUTOCLOSE-FormChooseTranslation=Cancel}
if [ "${GE_ISOLATED_HOME:-0}" = 1 ]; then export HOME=$GE_WORK/demo/home; mkdir -p "$HOME"; fi
for f in "$DOTNET_STARTUP_HOOKS" "$GE_WIN32STUB"; do [ -f "$f" ] || { echo "missing $f: run scripts/bootstrap.sh"; exit 1; }; done
# The apphost must be started directly: upstream checks that the process path is GitExtensions(.exe).
exec "$GE_WORK/src/gitextensions/artifacts/Debug/bin/GitExtensions/net10.0/GitExtensions" "$@"
