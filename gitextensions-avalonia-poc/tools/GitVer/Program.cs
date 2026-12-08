System.Diagnostics.Trace.Listeners.Add(new System.Diagnostics.ConsoleTraceListener());
Console.WriteLine(new GitCommands.Git.GitVersion("git version 2.43.0"));
Console.WriteLine(new GitCommands.Git.GitVersion("git version 2.43.0").SupportNewGitConfigSyntax);
var v = GitCommands.Git.GitVersion.CurrentVersion();
Console.WriteLine($"current={v}");
