namespace Arto.Cad;

/// <summary>
/// A copy of unsaved work, so that a crash or a power cut does not lose it. Each window holds a lock on its own copy; a
/// copy that nothing holds was left behind and can be recovered.
/// </summary>
public sealed class Recovery : IDisposable
{
    private readonly string folder;
    private readonly string own;
    private readonly FileStream held;

    public Recovery(string folder)
    {
        this.folder = folder;
        Directory.CreateDirectory(folder);
        own = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".dxf");
        held = Lock(own);
    }

    private static FileStream Lock(string copy) =>
        new(Path.ChangeExtension(copy, ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);

    public void Keep(Drawing drawing) => Dxf.Save(drawing, own);

    /// <summary>The work is saved or given up, so the copy is not needed.</summary>
    public void Clear() => Delete(own);

    /// <summary>The newest copy left behind by a window that did not close, or null.</summary>
    public string? Left() => new DirectoryInfo(folder).GetFiles("*.dxf")
        .Where(f => !f.FullName.Equals(own, StringComparison.OrdinalIgnoreCase) && !Held(f.FullName))
        .OrderByDescending(f => f.LastWriteTimeUtc)
        .Select(f => f.FullName).FirstOrDefault();

    public static void Delete(string copy)
    {
        File.Delete(copy);
        File.Delete(copy + ".bak");
    }

    private static bool Held(string copy)
    {
        try
        {
            using var probe = Lock(copy);
            return false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { return true; }
    }

    /// <summary>Releases the lock. A copy not cleared stays to be recovered.</summary>
    public void Dispose() => held.Dispose();
}
