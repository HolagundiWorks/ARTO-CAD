namespace Arto.Cad;

/// <summary>Finds another ARTO program: installed in the same folder, or built beside this one.</summary>
public static class Sibling
{
    public static string? Find(string baseDirectory, string program, string project)
    {
        var here = Path.Combine(baseDirectory, program);
        if (File.Exists(here)) return here;
        // .../bin/<this project>/<configuration>/ beside .../bin/<that project>/<configuration>/.
        var configuration = new DirectoryInfo(baseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (configuration.Parent?.Parent is not { } bin) return null;
        var there = Path.Combine(bin.FullName, project, configuration.Name, program);
        return File.Exists(there) ? there : null;
    }
}
