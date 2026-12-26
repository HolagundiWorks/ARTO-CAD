using System.Diagnostics;

namespace Arto.Cad;

internal sealed partial class MainWindow
{
    /// <summary>ARTO Sheets on the folder this drawing is saved in; it places the drawing as last saved.</summary>
    private void OpenSheets()
    {
        var sheets = Sibling.Find(AppContext.BaseDirectory, "ArtoSheets.exe", "Arto.Sheets");
        if (path is null || sheets is null)
        {
            session.Say(path is null ? "Save the drawing into its project folder first." : "ARTO Sheets was not found beside ARTO Draft.");
            Refresh();
            return;
        }
        using (Process.Start(new ProcessStartInfo(sheets, $"\"{Path.GetDirectoryName(path)!.TrimEnd('\\')}\""))) { }
    }
}
