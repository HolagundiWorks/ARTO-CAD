using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Arto.Cad;

/// <summary>
/// Reads a DWG in a second process. On some damaged files the DWG library loops for ever and takes memory without
/// end, and nothing in the same process can stop it.
/// </summary>
public static class DwgHelper
{
    public const string Argument = "--dwg";
    private const long MostMemory = 3L << 30;

    /// <summary>The second process: writes the DWG as DXF and says how many objects were left out.</summary>
    public static int Convert(string dwg, string dxf, TextWriter said)
    {
        try
        {
            var loaded = DwgImport.Read(dwg);
            File.WriteAllText(dxf, Dxf.Write(loaded.Drawing), new UTF8Encoding(false));
            said.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{loaded.Skipped} {loaded.UnitsGiven}"));
            return 0;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
        {
            said.WriteLine(exception.Message);
            return 2;
        }
    }

    public static DxfLoad Read(string dwg, string program, TimeSpan limit)
    {
        var folder = Directory.CreateTempSubdirectory("artodwg");
        try
        {
            var dxf = Path.Combine(folder.FullName, "drawing.dxf");
            var start = new ProcessStartInfo(program) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8 };
            foreach (var argument in new[] { Argument, Path.GetFullPath(dwg), dxf }) start.ArgumentList.Add(argument);
            using var helper = Process.Start(start) ?? throw new InvalidDataException("The DWG reader could not be started.");
            var said = helper.StandardOutput.ReadToEndAsync();
            var watch = Stopwatch.StartNew();
            while (!helper.WaitForExit(100))
            {
                long memory;
                // It may end between being asked whether it has and being asked how much it holds.
                try
                {
                    helper.Refresh();
                    memory = helper.WorkingSet64;
                }
                catch (InvalidOperationException) { continue; }
                if (watch.Elapsed <= limit && memory <= MostMemory) continue;
                helper.Kill();
                helper.WaitForExit();
                throw new InvalidDataException("This DWG cannot be read. It may be damaged: reading it did not finish.");
            }
            var reply = said.GetAwaiter().GetResult().Trim();
            if (helper.ExitCode != 0 || !File.Exists(dxf))
                throw new InvalidDataException(helper.ExitCode == 2 && reply.Length > 0 ? reply : "This DWG cannot be read. It may be damaged.");
            var words = reply.Split(' ');
            return new(Dxf.Read(File.ReadAllBytes(dxf)).Drawing, int.Parse(words[0], CultureInfo.InvariantCulture), words[1] == "True");
        }
        finally
        {
            try { folder.Delete(true); }
            catch (IOException) { }
        }
    }
}
