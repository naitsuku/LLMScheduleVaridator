using System.ComponentModel;

namespace System.Drawing.Printing;

// Printing is not supported by the compatibility layer; the types exist so that code referencing them compiles.
public class PrintEventArgs : CancelEventArgs
{
    public PrintAction PrintAction { get; }
}

public class PrintPageEventArgs : EventArgs
{
    public PrintPageEventArgs(Graphics? graphics, Rectangle marginBounds, Rectangle pageBounds, PageSettings pageSettings)
    { Graphics = graphics; MarginBounds = marginBounds; PageBounds = pageBounds; PageSettings = pageSettings; }
    public Graphics? Graphics { get; }
    public Rectangle MarginBounds { get; }
    public Rectangle PageBounds { get; }
    public PageSettings PageSettings { get; }
    public bool Cancel { get; set; }
    public bool HasMorePages { get; set; }
}

public delegate void PrintEventHandler(object sender, PrintEventArgs e);
public delegate void PrintPageEventHandler(object sender, PrintPageEventArgs e);

public class PageSettings
{
    public Rectangle Bounds { get; set; } = new(0, 0, 850, 1100);
    public Margins Margins { get; set; } = new();
    public bool Landscape { get; set; }
}

public class Margins
{
    public int Left { get; set; } = 100;
    public int Right { get; set; } = 100;
    public int Top { get; set; } = 100;
    public int Bottom { get; set; } = 100;
}

public class PrintDocument : Component
{
    public string DocumentName { get; set; } = "document";
    public PageSettings DefaultPageSettings { get; set; } = new();
    public event PrintEventHandler? BeginPrint;
    public event PrintEventHandler? EndPrint;
    public event PrintPageEventHandler? PrintPage;
    public void Print() => throw new PlatformNotSupportedException("Printing is not supported by the Avalonia compatibility layer.");
}
