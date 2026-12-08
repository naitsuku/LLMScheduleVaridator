#!/bin/bash
# One-shot setup on a fresh macOS or Linux machine:
#   .NET SDK 10 -> upstream GitExtensions (pinned) + patch -> Win32 stub / startup hook -> GitExtensions build -> demo repo.
# Usage: GE_WORK=~/ge-work scripts/bootstrap.sh        (re-running is safe; finished steps are skipped)
set -euo pipefail
POC=$(cd "$(dirname "$0")/.." && pwd)
export GE_WORK=${GE_WORK:-$HOME/ge-work}
# Upstream commit this PoC was developed and verified against.
UPSTREAM_URL=https://github.com/gitextensions/gitextensions
UPSTREAM_COMMIT=${UPSTREAM_COMMIT:-98dab94a0d7a5e24a9f5c0f24b14746e8f2e178b}
SRC=$GE_WORK/src/gitextensions
mkdir -p "$GE_WORK"
step() { printf '\n=== %s\n' "$*"; }

step "Prerequisites"
for t in git curl; do command -v $t >/dev/null || { echo "missing: $t"; exit 1; }; done
if [ "$(uname -s)" = Darwin ]; then
  command -v clang >/dev/null || { echo "missing: clang (run: xcode-select --install)"; exit 1; }
else
  command -v gcc >/dev/null || { echo "missing: gcc"; exit 1; }
fi
git --version

step ".NET SDK 10 -> $GE_WORK/dotnet"
# Reuse an installed .NET 10 SDK (e.g. the official macOS installer's /usr/local/share/dotnet) when there is one.
SYS_DOTNET=${DOTNET_ROOT:-$(dirname "$(readlink -f "$(command -v dotnet 2>/dev/null || echo /nonexistent)")")}
if [ ! -x "$GE_WORK/dotnet/dotnet" ] && [ -x "$SYS_DOTNET/dotnet" ] && "$SYS_DOTNET/dotnet" --list-sdks 2>/dev/null | grep -q '^10\.'; then
  ln -s "$SYS_DOTNET" "$GE_WORK/dotnet"; echo "using $SYS_DOTNET"
fi
if [ ! -x "$GE_WORK/dotnet/dotnet" ]; then
  curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$GE_WORK/dotnet-install.sh"
  bash "$GE_WORK/dotnet-install.sh" --channel 10.0 --install-dir "$GE_WORK/dotnet"
fi
"$GE_WORK/dotnet/dotnet" --version

step "Upstream GitExtensions @ ${UPSTREAM_COMMIT:0:10} -> $SRC"
if [ ! -d "$SRC/.git" ]; then
  git clone "$UPSTREAM_URL" "$SRC"
  git -C "$SRC" checkout -q "$UPSTREAM_COMMIT"
  git -C "$SRC" submodule update --init --recursive
fi
if git -C "$SRC" apply --check "$POC/upstream-patch/AppSettings-nonwindows.patch" 2>/dev/null; then
  git -C "$SRC" apply "$POC/upstream-patch/AppSettings-nonwindows.patch"
  echo "patch applied"
else
  echo "patch already applied (or does not apply: check 'git -C $SRC status')"
fi
mkdir -p "$SRC/artifacts/Debug/bin/GitExtensions/net10.0/Plugins"

step "Win32 stub library and startup hook"
"$POC/build/setup.sh"

step "Build GitExtensions (first build takes several minutes)"
cd "$GE_WORK"
if ! "$POC/build/build.sh" "$SRC/src/app/GitExtensions/GitExtensions.csproj" > "$GE_WORK/build.log" 2>&1; then
  grep -E ' error ' "$GE_WORK/build.log" | sort -u | head -40
  echo "build failed: see $GE_WORK/build.log"; exit 1
fi
echo "build ok"

step "Demo repository -> $GE_WORK/demo/big"
[ -d "$GE_WORK/demo/big/.git" ] || "$POC/scripts/make_demo_repo.sh" "$GE_WORK/demo/big" 300 > /dev/null

printf '\nDone. Start it with:\n  GE_WORK=%s %s/scripts/run.sh browse %s/demo/big\n' "$GE_WORK" "$POC" "$GE_WORK"
