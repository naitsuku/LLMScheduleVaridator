using System.ComponentModel;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using AC = Avalonia.Controls;

namespace System.Windows.Forms;

public abstract class CommonDialog : Component
{
    public object? Tag { get; set; }
    public DialogResult ShowDialog() => ShowDialog(null);
    public DialogResult ShowDialog(IWin32Window? owner) => RunDialog(owner) ? DialogResult.OK : DialogResult.Cancel;
    protected abstract bool RunDialog(IWin32Window? owner);
    public virtual void Reset() { }
    public event EventHandler? HelpRequest;

    /// <summary>Runs an async Avalonia picker synchronously (WinForms dialogs are modal and blocking).</summary>
    internal static T RunModal<T>(Func<Task<T>> picker)
    {
        CancellationTokenSource cts = new();
        T result = default!;
        Dispatcher.UIThread.Post(async () => { try { result = await picker(); } finally { cts.Cancel(); } });
        Application.RunLoop(cts.Token);
        return result;
    }

    internal static IStorageProvider? StorageProvider(IWin32Window? owner)
        => ((owner as Control)?.FindForm()?.Window ?? Form.ActiveForm?.Window) is { } w ? AC.TopLevel.GetTopLevel(w)?.StorageProvider : null;
}

public abstract class FileDialog : CommonDialog
{
    public string FileName { get => FileNames.FirstOrDefault() ?? ""; set => FileNames = [value]; }
    public string[] FileNames { get; protected set; } = [];
    public string Filter { get; set; } = "";
    public int FilterIndex { get; set; } = 1;
    public string InitialDirectory { get; set; } = "";
    public string Title { get; set; } = "";
    public string DefaultExt { get; set; } = "";
    public bool AddExtension { get; set; } = true;
    public bool CheckFileExists { get; set; }
    public bool CheckPathExists { get; set; } = true;
    public bool RestoreDirectory { get; set; }
    public bool ValidateNames { get; set; } = true;
    public bool DereferenceLinks { get; set; } = true;
    public bool ShowHelp { get; set; }
    public bool SupportMultiDottedExtensions { get; set; }
    public bool AutoUpgradeEnabled { get; set; } = true;
    public Guid? ClientGuid { get; set; }
    public event CancelEventHandler? FileOk;

    internal List<FilePickerFileType> FileTypes()
    {
        // WinForms filter: "Text files (*.txt)|*.txt|All files (*.*)|*.*"
        string[] parts = Filter.Split('|');
        List<FilePickerFileType> types = [];
        for (int i = 0; i + 1 < parts.Length; i += 2)
        {
            types.Add(new FilePickerFileType(parts[i]) { Patterns = parts[i + 1].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) });
        }
        return types;
    }

    internal async Task<IStorageFolder?> StartFolder(IStorageProvider sp)
        => string.IsNullOrEmpty(InitialDirectory) ? null : await sp.TryGetFolderFromPathAsync(InitialDirectory);
}

public sealed class OpenFileDialog : FileDialog
{
    public bool Multiselect { get; set; }
    public bool ReadOnlyChecked { get; set; }
    public bool ShowReadOnly { get; set; }
    public string SafeFileName => Path.GetFileName(FileName);
    public Stream OpenFile() => File.OpenRead(FileName);
    protected override bool RunDialog(IWin32Window? owner)
    {
        if (StorageProvider(owner) is not { } sp) return false;
        IReadOnlyList<IStorageFile> files = RunModal(async () => await sp.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Title,
            AllowMultiple = Multiselect,
            FileTypeFilter = FileTypes(),
            SuggestedStartLocation = await StartFolder(sp),
        }));
        FileNames = files.Select(f => f.TryGetLocalPath()).OfType<string>().ToArray();
        return FileNames.Length > 0;
    }
}

public sealed class SaveFileDialog : FileDialog
{
    public bool OverwritePrompt { get; set; } = true;
    public bool CreatePrompt { get; set; }
    public Stream OpenFile() => File.Create(FileName);
    protected override bool RunDialog(IWin32Window? owner)
    {
        if (StorageProvider(owner) is not { } sp) return false;
        IStorageFile? file = RunModal(async () => await sp.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = Title,
            SuggestedFileName = Path.GetFileName(FileName),
            DefaultExtension = DefaultExt,
            FileTypeChoices = FileTypes(),
            ShowOverwritePrompt = OverwritePrompt,
            SuggestedStartLocation = await StartFolder(sp),
        }));
        if (file?.TryGetLocalPath() is not { } path) return false;
        FileName = path;
        return true;
    }
}

public sealed class FolderBrowserDialog : CommonDialog
{
    public string SelectedPath { get; set; } = "";
    public string[] SelectedPaths { get; private set; } = [];
    public string Description { get; set; } = "";
    public bool UseDescriptionForTitle { get; set; }
    public bool ShowNewFolderButton { get; set; } = true;
    public bool ShowHiddenFiles { get; set; }
    public bool ShowPinnedPlaces { get; set; } = true;
    public bool Multiselect { get; set; }
    public string InitialDirectory { get; set; } = "";
    public Environment.SpecialFolder RootFolder { get; set; } = Environment.SpecialFolder.Desktop;
    public bool AutoUpgradeEnabled { get; set; } = true;
    public Guid? ClientGuid { get; set; }
    protected override bool RunDialog(IWin32Window? owner)
    {
        // Test automation: GE_SHIM_FOLDER_PICK=<path> answers the picker without showing it.
        if (Environment.GetEnvironmentVariable("GE_SHIM_FOLDER_PICK") is { Length: > 0 } picked)
        {
            SelectedPath = picked;
            SelectedPaths = [picked];
            return true;
        }

        if (StorageProvider(owner) is not { } sp) return false;
        string start = !string.IsNullOrEmpty(SelectedPath) ? SelectedPath : InitialDirectory;
        IReadOnlyList<IStorageFolder> folders = RunModal(async () => await sp.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = Description,
            AllowMultiple = Multiselect,
            SuggestedStartLocation = string.IsNullOrEmpty(start) ? null : await sp.TryGetFolderFromPathAsync(start),
        }));
        SelectedPaths = folders.Select(f => f.TryGetLocalPath()).OfType<string>().ToArray();
        if (SelectedPaths.Length == 0) return false;
        SelectedPath = SelectedPaths[0];
        return true;
    }
}

public class ColorDialog : CommonDialog
{
    public Color Color { get; set; } = Color.Black;
    public bool AllowFullOpen { get; set; } = true;
    public bool AnyColor { get; set; }
    public bool FullOpen { get; set; }
    public bool SolidColorOnly { get; set; }
    public int[] CustomColors { get; set; } = [];
    protected override bool RunDialog(IWin32Window? owner) => false; // TODO: Avalonia ColorPicker based dialog
}

public class FontDialog : CommonDialog
{
    public Font Font { get; set; } = Control.DefaultFont;
    public Color Color { get; set; }
    public bool ShowColor { get; set; }
    public bool ShowEffects { get; set; } = true;
    public bool FixedPitchOnly { get; set; }
    public bool AllowVerticalFonts { get; set; } = true;
    public bool AllowScriptChange { get; set; } = true;
    public bool AllowSimulations { get; set; } = true;
    public bool FontMustExist { get; set; }
    public int MaxSize { get; set; }
    public int MinSize { get; set; }
    protected override bool RunDialog(IWin32Window? owner) => false; // TODO: font picker
}
