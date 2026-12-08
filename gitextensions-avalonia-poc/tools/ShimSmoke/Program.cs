using System.Drawing;
using System.Windows.Forms;

if (args.Length > 0 && args[0] == "raw")
{
    Application.EnsureAvalonia();
    var w = new Avalonia.Controls.Window { Width = 300, Height = 200, Content = new Avalonia.Controls.TextBlock { Text = "Hello raw Avalonia", FontSize = 24 } };
    w.Show();
    Avalonia.Threading.Dispatcher.UIThread.MainLoop(CancellationToken.None);
    return;
}

Application.EnableVisualStyles();
Form f = new() { Text = "Smoke", ClientSize = new Size(400, 200) };
f.Controls.Add(new Label { Text = "Hello from the shim", Location = new Point(12, 12), AutoSize = true });
f.Controls.Add(new Button { Text = "&OK", Location = new Point(12, 60) });
f.Controls.Add(new TextBox { Text = "text", Location = new Point(12, 100), Width = 200 });
var t = new System.Windows.Forms.Timer { Interval = 3000 };
t.Tick += (_, _) =>
{
    t.Stop();
    foreach (var w in ((Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime?)null) is null ? new Avalonia.Controls.Window[0] : new Avalonia.Controls.Window[0]) { }
    var win = Avalonia.Application.Current!.ApplicationLifetime;
    Console.WriteLine($"lifetime={win}");
};
t.Start();
f.Shown += (_, _) => Console.WriteLine("shown");
Avalonia.Threading.DispatcherTimer.RunOnce(() =>
{
    var root = (Avalonia.Visual)typeof(Form).GetField("_window", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(f)!;
    void Dump(Avalonia.Visual v, int d)
    {
        Console.WriteLine($"{new string(' ', d * 2)}{v.GetType().Name} {v.Bounds} vis={v.IsVisible} {(v is Avalonia.Controls.TextBlock tb ? tb.Text : "")}");
        foreach (var c in Avalonia.VisualTree.VisualExtensions.GetVisualChildren(v)) Dump(c, d + 1);
    }
    Dump(root, 0);
}, TimeSpan.FromSeconds(3));
Application.Run(f);
