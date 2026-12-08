using Avalonia.Threading;
using AC = Avalonia.Controls;
using AMI = Avalonia.Media.Imaging;

namespace System.Windows.Forms;

/// <summary>
/// Development aid (environment-variable driven): captures every shown form to PNG and optionally closes it.
/// GE_SHIM_CAPTURE_DIR=dir, GE_SHIM_CAPTURE_DELAY=ms, GE_SHIM_AUTOCLOSE="FormType=Cancel,Form=No".
/// GE_SHIM_DUMP_DIR=dir writes each shown form's control tree (visibility, bounds, native bounds) every 5 s.
/// </summary>
internal static class ShimAutomation
{
    private static readonly string? s_dir = Environment.GetEnvironmentVariable("GE_SHIM_CAPTURE_DIR");
    private static readonly int s_delay = int.TryParse(Environment.GetEnvironmentVariable("GE_SHIM_CAPTURE_DELAY"), out int d) ? d : 2500;
    private static readonly Dictionary<string, DialogResult> s_autoClose = Parse(Environment.GetEnvironmentVariable("GE_SHIM_AUTOCLOSE"));
    private static int s_seq;

    private static Dictionary<string, DialogResult> Parse(string? spec)
    {
        Dictionary<string, DialogResult> result = new(StringComparer.Ordinal);
        foreach (string part in (spec ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] kv = part.Split('=');
            result[kv[0]] = kv.Length > 1 ? Enum.Parse<DialogResult>(kv[1], true) : DialogResult.Cancel;
        }

        return result;
    }

    private static readonly string? s_dumpDir = Environment.GetEnvironmentVariable("GE_SHIM_DUMP_DIR");

    private static void StartTreeDump(Form form)
    {
        if (s_dumpDir is null) return;
        int n = 0;
        DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(5) };
        timer.Tick += (_, _) =>
        {
            if (form.IsDisposed) { timer.Stop(); return; }
            Directory.CreateDirectory(s_dumpDir);
            System.Text.StringBuilder sb = new();
            Dump(form, 0, sb);
            File.WriteAllText(Path.Combine(s_dumpDir, $"tree_{form.GetType().Name}_{++n:D2}.txt"), sb.ToString());
        };
        timer.Start();
    }

    private static void Dump(Control c, int depth, System.Text.StringBuilder sb)
    {
        AC.Control? nat = c.NativeOrNull;
        sb.Append(' ', depth * 2).Append(c.GetType().Name).Append(" '").Append(c.Name).Append("' vis=").Append(c.VisibleSelf ? 1 : 0)
          .Append(" dock=").Append(c.Dock).Append(" b=").Append(c.Bounds)
          .Append(nat is null ? " native=null" : $" nb={nat.Bounds} nvis={(nat.IsVisible ? 1 : 0)} nparent={(nat.Parent as AC.Control)?.GetType().Name}")
          .AppendLine();
        foreach (Control child in c.Controls) Dump(child, depth + 1, sb);
    }

    internal static void OnShown(Form form, AC.Window window)
    {
        StartTreeDump(form);
        if (s_dir is null && s_autoClose.Count == 0) return;
        Console.Error.WriteLine($"[shim] shown {form.GetType().Name}");
        DispatcherTimer.RunOnce(() =>
        {
            string name = form.GetType().Name;
            if (s_dir is not null)
            {
                try
                {
                    Directory.CreateDirectory(s_dir);
                    var size = new Avalonia.PixelSize(Math.Max(1, (int)window.Bounds.Width), Math.Max(1, (int)window.Bounds.Height));
                    using AMI.RenderTargetBitmap rtb = new(size);
                    rtb.Render(window);
                    string file = Path.Combine(s_dir, $"{Interlocked.Increment(ref s_seq):D2}_{name}.png");
                    rtb.Save(file);
                    Console.Error.WriteLine($"[shim] captured {name} ({form.Text}) -> {file}");
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"[shim] capture of {name} failed: {ex.Message}");
                }
            }

            if (s_autoClose.TryGetValue(name, out DialogResult r))
            {
                Console.Error.WriteLine($"[shim] auto-closing {name} with {r}");
                form.DialogResult = r;
                form.Close();
            }
        }, TimeSpan.FromMilliseconds(s_delay));
    }
}
