namespace System.DirectoryServices;

/// <summary>Stand-in for the Windows-only DirectorySearcher (FormSettings only declares two unused instances).</summary>
public class DirectorySearcher : ComponentModel.Component
{
    public TimeSpan ClientTimeout { get; set; }
    public TimeSpan ServerPageTimeLimit { get; set; }
    public TimeSpan ServerTimeLimit { get; set; }
    public string? Filter { get; set; }
}
