#!/bin/bash
POC=$(cd "$(dirname "$0")/.." && pwd)
: "${GE_WORK:?set GE_WORK to the work directory}"
S=$GE_WORK
export DOTNET_STARTUP_HOOKS=$POC/StartupHook/out/GitExtensions.Win32StubHook.dll GE_WIN32STUB=$POC/Win32Stub/libgewin32stub.so GE_WIN32STUB_LOG=1 GE_SOFTWARE_RENDERING=1
export PATH=$S/dotnet:$PATH DOTNET_NOLOGO=1 DOTNET_ROOT=$S/dotnet HOME=$S/demo/home
cd ${REPO:-$S/demo/repo}
timeout ${SECS:-40} $S/src/gitextensions/artifacts/Debug/bin/GitExtensions/net10.0/GitExtensions "$@"
echo "exit=$?"
