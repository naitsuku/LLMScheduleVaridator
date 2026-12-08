# GitExtensions on Avalonia — notes for AI sessions

PoC: run upstream GitExtensions (WinForms, .NET 10) unchanged on macOS/Linux through a WinForms/System.Drawing
compatibility layer built on Avalonia 12. Human-facing docs are in Japanese: README.md (design and history),
MAC_HANDOFF.md (macOS setup and checklist).

## Rules
- Never modify upstream sources (`$GE_WORK/src/gitextensions`) except via `upstream-patch/`. Implement missing APIs in `Shim/`.
- The shim's assembly name is `System.Windows.Forms`; it is injected by `build/CrossPlatform.targets`.
- Reply to the user in Japanese.

## Commands
- Setup from scratch: `GE_WORK=~/ge-work scripts/bootstrap.sh` (SDK, pinned upstream, patch, stub, build, demo repo)
- Build: `build/build.sh <csproj>`; error summary: `build/errs.sh <csproj>` (cwd = $GE_WORK, writes last.log)
- Run: `scripts/run.sh browse <repo>` (macOS or Linux with display); headless Linux: `xvfb-run -a scripts/run_app.sh ...`, `scripts/drive_grid.sh`
- App path: `$GE_WORK/src/gitextensions/artifacts/Debug/bin/GitExtensions/net10.0/GitExtensions` (apphost; do not start via `dotnet x.dll`)

## Architecture pointers
- `Shim/Forms/Control*.cs`: each Control is an Avalonia panel (ShimHost) + PaintLayer that calls OnPaint with a Graphics over DrawingContext.
- `Shim/Drawing/Graphics.cs`: ops snapshot transform/clip; Graphics on Bitmap queues ops and replays on the UI thread.
- `Win32Stub/`: no-op exports for every P/Invoked Win32 API (`entries.txt`), loaded by `StartupHook/`. Hand-written ones in `overrides.c` (GetDeviceCaps, SendMessage → `Shim/Forms/MessageBridge.cs` → `Control.OnBridgedMessage`).
- `Shim/Forms/DataGridView.cs` (revision grid), `Shim/Forms/RichTextBox.cs` (commit info: per-char formats, RTF subset, EM_* messages).
- Debug env vars: GE_SHIM_CAPTURE_DIR, GE_SHIM_AUTOCLOSE, GE_SHIM_TRACE_INPUT, GE_SHIM_TRACE_RTB, GE_WIN32STUB_LOG.
