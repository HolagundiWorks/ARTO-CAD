using Windows.Storage.Pickers;

namespace Arto.Cad;

internal sealed partial class MainWindow
{
    // Where the drawing's ARTO project file is, and when it was last read.
    private const string LinkKey = "arto.file", ReadKey = "arto.read";

    private async Task ImportProject()
    {
        var picker = Owned(new FileOpenPicker());
        picker.FileTypeFilter.Add(ProjectFile.Extension);
        if (await picker.PickSingleFileAsync() is { } file) TakeProject(file.Path);
    }

    private async Task SyncProject()
    {
        var path = session.Drawing.Info.GetValueOrDefault(LinkKey, "");
        if (File.Exists(path)) TakeProject(path);
        else
        {
            session.Say(path.Length == 0 ? "Choose the project file saved by ARTO." : $"{path} is not there. Choose the file again.");
            await ImportProject();
        }
    }

    private void TakeProject(string path)
    {
        try
        {
            if (new FileInfo(path).Length > 2_000_000) throw new InvalidDataException("That file is too large to be a project file.");
            var file = ProjectFile.Read(File.ReadAllText(path));
            var said = "";
            session.Change(drawing =>
            {
                said = ProjectFile.Apply(drawing, file);
                drawing.Info[LinkKey] = path;
                drawing.Info[ReadKey] = File.GetLastWriteTimeUtc(path).Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture);
                drawing.Changed();
            });
            session.Say($"Project read from {Path.GetFileName(path)}. {said}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException or ArgumentException)
        {
            session.Say($"Could not read {Path.GetFileName(path)}. {exception.Message}");
        }
        Refresh();
    }

    private async Task ExportProject()
    {
        var picker = Owned(new FileSavePicker());
        picker.FileTypeChoices.Add("ARTO project", [ProjectFile.Extension]);
        var name = Project.Get(session.Drawing, "project.name");
        picker.SuggestedFileName = name.Length > 0 ? string.Join('_', name.Split(Path.GetInvalidFileNameChars())) : "Project";
        if (await picker.PickSaveFileAsync() is not { } file) return;
        try
        {
            File.WriteAllText(file.Path, ProjectFile.Write(session.Drawing));
            session.Say($"Project saved to {file.Name}.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            session.Say($"Could not save {file.Name}. {exception.Message}");
        }
        Refresh();
    }

    /// <summary>Said on opening a drawing whose ARTO project has been saved again since it was read.</summary>
    private void NoticeProject()
    {
        var path = session.Drawing.Info.GetValueOrDefault(LinkKey, "");
        if (path.Length > 0 && File.Exists(path) && long.TryParse(session.Drawing.Info.GetValueOrDefault(ReadKey, ""), out var read)
            && File.GetLastWriteTimeUtc(path).Ticks > read)
            session.Say("The ARTO project has changed since it was read. SYNC brings this drawing up to date.");
    }
}
