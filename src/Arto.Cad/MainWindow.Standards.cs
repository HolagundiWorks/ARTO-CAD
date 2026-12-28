using Microsoft.UI.Xaml;
using Windows.Storage.Pickers;

namespace Arto.Cad;

internal sealed partial class MainWindow
{
    // Where the drawing's shared database is.
    private const string LinkKey = "arto.db";

    private SharedSync? shared;
    private (string? Path, long Version, long Revision) inStep;
    private DispatcherTimer? syncTimer;

    private string? LinkedDatabase() =>
        session.Drawing.Info.GetValueOrDefault(LinkKey, "") is { Length: > 0 } kept && ProjectFile.Beside(path, kept) is { } found ? found : null;

    /// <summary>SYNC: connects the drawing to the database beside it, making one when there is none.</summary>
    private void SyncProject()
    {
        try
        {
            if (path is null)
            {
                session.Say("Save the drawing first; its database is made beside it.");
                return;
            }
            var file = ProjectFile.Beside(path, session.Drawing.Info.GetValueOrDefault(LinkKey, ""));
            if (file is null)
            {
                var folder = System.IO.Path.GetDirectoryName(path)!;
                file = System.IO.Path.Combine(folder, new DirectoryInfo(folder).Name is { Length: > 3 } name ? name + SharedDatabase.Extension : "Project" + SharedDatabase.Extension);
                SharedDatabase.Create(file);
                session.Say($"Made {System.IO.Path.GetFileName(file)}. Link it in ARTO under Files and backups.");
            }
            var link = ProjectFile.Remember(path, file);
            if (session.Drawing.Info.GetValueOrDefault(LinkKey, "") != link)
                session.Change(drawing =>
                {
                    drawing.Info[LinkKey] = link;
                    drawing.Changed();
                });
            (shared, inStep) = (null, default);
            KeepInStep(true);
            session.Say($"Sharing with ARTO through {System.IO.Path.GetFileName(file)}. Changes now go both ways as you work.");
        }
        catch (Exception exception) when (SyncFailure(exception))
        {
            session.Say($"Could not sync. {exception.Message}");
        }
        finally { Refresh(); }
    }

    private static bool SyncFailure(Exception exception) => exception is IOException or UnauthorizedAccessException or InvalidDataException
        or InvalidOperationException or ArgumentException or System.Data.Common.DbException or System.Text.Json.JsonException;

    // Looked at once a second: cheap until the drawing or the database has changed.
    private void StartSync()
    {
        syncTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        var said = "";
        syncTimer.Tick += (_, _) =>
        {
            // A command under way keeps the drawing it started with.
            if (session.Busy) return;
            try
            {
                if (KeepInStep(false)) Refresh();
                said = "";
            }
            catch (Exception exception) when (SyncFailure(exception))
            {
                // Said once, not every second.
                if (said != exception.Message) { session.Say($"Could not sync. {exception.Message}"); Refresh(); }
                said = exception.Message;
            }
        };
        syncTimer.Start();
        Closed += (_, _) => syncTimer.Stop();
    }

    private bool KeepInStep(bool always)
    {
        if (LinkedDatabase() is not { } file) return false;
        if (shared?.File != file) (shared, inStep) = (new SharedSync(file), default);
        if (!always && inStep == (path, session.Drawing.Version, SharedDatabase.Revision(file))) return false;
        var took = shared.Sync(session.Drawing, path is null ? null : System.IO.Path.GetFileName(path), session.Change);
        inStep = (path, session.Drawing.Version, SharedDatabase.Revision(file));
        if (took) session.Say("Updated from ARTO.");
        return took;
    }

    /// <summary>A drawing opened or first saved in a project folder joins the database there, without being asked.</summary>
    private void NoticeProject()
    {
        if (LinkedDatabase() is null && ProjectFile.Beside(path, "") is not null) SyncProject();
    }

    /// <summary>A project's folder, as ARTO Launcher gives it: its latest drawing, or a first one.</summary>
    private async Task OpenFolder(string folder)
    {
        try
        {
            folder = System.IO.Path.GetFullPath(folder);
            var latest = Directory.GetFiles(folder, "*.dxf").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (latest is not null)
            {
                Load(latest);
                return;
            }
            // Named after the project's database, since the folder itself may only be called Drawings.
            var name = Directory.GetFiles(folder, "*" + SharedDatabase.Extension).Select(System.IO.Path.GetFileNameWithoutExtension)
                .FirstOrDefault() ?? new DirectoryInfo(folder).Name;
            // A new project starts as a set: a file for each floor and discipline, named from the project.
            session.Load(DrawingSet.Part(session.Drawing, name, DrawingSet.Architecture, DrawingSet.FirstFloor));
            (path, suggested) = (System.IO.Path.Combine(folder, DrawingSet.FileName(name, DrawingSet.Architecture, DrawingSet.FirstFloor)), name);
            NoticeProject();
            // Saved at once, so that the drawing is in its folder.
            await Save(false);
            Refresh();
        }
        catch (Exception exception) when (SyncFailure(exception))
        {
            session.Say($"Could not open the project folder. {exception.Message}");
            Refresh();
        }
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

}
