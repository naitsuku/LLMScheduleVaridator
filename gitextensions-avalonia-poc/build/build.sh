#!/bin/bash
# Usage: build.sh <project.csproj> [extra msbuild args]
# GE_WORK: work directory containing dotnet/ (SDK) and src/gitextensions (upstream clone)
: "${GE_WORK:?set GE_WORK to the work directory}"
export PATH=$GE_WORK/dotnet:$PATH DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
HERE=$(cd "$(dirname "$0")" && pwd)
proj=$1; shift
dotnet build "$proj" -p:SolutionTargetFramework=net10.0 -p:UseWindowsForms=false -p:EnableWindowsTargeting=false \
  -p:CustomAfterMicrosoftCommonTargets=$HERE/CrossPlatform.targets -p:EnableStyleCopAnalyzers=false -p:BeforeTargetFrameworkInferenceTargets=$HERE/BeforeTfm.targets \
  -p:EnableVisualStudioThreading=true -v:q -clp:NoSummary "$@"
