#!/bin/bash
# Builds the helper pieces that are not part of the GitExtensions build: the Win32 no-op library and the startup hook.
set -e
HERE=$(cd "$(dirname "$0")/.." && pwd)
: "${GE_WORK:?set GE_WORK to the work directory}"
export PATH=$GE_WORK/dotnet:$PATH DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
"$HERE/Win32Stub/build.sh"
dotnet build "$HERE/StartupHook" -v:q -o "$HERE/StartupHook/out"
