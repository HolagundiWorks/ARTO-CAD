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
        if (LinkedProject() is { } found) TakeProject(found);
        else
        {
            session.Say("No ARTO project file beside this drawing. Choose one.");
            await ImportProject();
        }
    }

    private string? LinkedProject() => ProjectFile.Beside(path, session.Drawing.Info.GetValueOrDefault(LinkKey, ""));

    private void TakeProject(string from)
    {
        try
        {
            if (new FileInfo(from).Length > 2_000_000) throw new InvalidDataException("That file is too large to be a project file.");
            var file = ProjectFile.Read(File.ReadAllText(from));
            var said = "";
            session.Change(drawing =>
            {
                said = ProjectFile.Apply(drawing, file);
                drawing.Info[LinkKey] = ProjectFile.Remember(path, from);
                drawing.Info[ReadKey] = File.GetLastWriteTimeUtc(from).Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture);
                drawing.Changed();
            });
            session.Say($"Project read from {Path.GetFileName(from)}. {said}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException or ArgumentException)
        {
            session.Say($"Could not read {Path.GetFileName(from)}. {exception.Message}");
        }
        Refresh();
    }

    private async Task Underlay(string action)
    {
        var files = new List<(string Name, string File)>();
        if (action == "Reload")
        {
            foreach (var (name, kept) in References.All(session.Drawing))
                if (ProjectFile.Beside(path, kept) is { } found && !found.EndsWith(ProjectFile.Extension, StringComparison.OrdinalIgnoreCase)) files.Add((name, found));
                else session.Say($"{kept} is not there.");
        }
        else
        {
            var picker = Owned(new FileOpenPicker());
            picker.FileTypeFilter.Add(".dxf");
            if (await picker.PickSingleFileAsync() is not { } picked) return;
            files.Add((References.Name(picked.Path), picked.Path));
        }
        foreach (var (name, file) in files)
        {
            try
            {
                var other = Read(file).Drawing;
                session.Change(drawing => References.Attach(drawing, other, name, ProjectFile.Remember(path, file)));
                session.Say($"{Path.GetFileName(file)} is underneath.");
            }
            catch (Exception exception) when (Unreadable(exception) || exception is InvalidOperationException)
            {
                session.Say($"Could not read {Path.GetFileName(file)}. {exception.Message}");
            }
        }
        if (action != "Reload" && files.Count > 0) canvas.Fit();
        Refresh();
    }

    private async Task ExportSchedule(string name)
    {
        var drawingName = path is null ? suggested : Path.GetFileNameWithoutExtension(path);
        if (await Target("Schedule CSV", ".csv", $"{drawingName}-{name.ToLowerInvariant()}") is { } target)
        {
            try
            {
                // With a byte order mark, so that a spreadsheet reads m² correctly.
                File.WriteAllText(target, Schedules.Csv(Schedules.Of(session.Drawing, name)), new System.Text.UTF8Encoding(true));
                session.Say($"Saved {Path.GetFileName(target)}");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                session.Say($"Could not save. {exception.Message}");
            }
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

    /// <summary>Said on opening or first saving a drawing whose project file is new to it or has been saved again.</summary>
    private void NoticeProject()
    {
        if (LinkedProject() is not { } found) return;
        var known = long.TryParse(session.Drawing.Info.GetValueOrDefault(ReadKey, ""), out var read);
        if (!known) session.Say($"{Path.GetFileName(found)} is beside this drawing. SYNC takes in its project and standards.");
        else if (File.GetLastWriteTimeUtc(found).Ticks > read)
            session.Say("The ARTO project has changed since it was read. SYNC brings this drawing up to date.");
    }
}
