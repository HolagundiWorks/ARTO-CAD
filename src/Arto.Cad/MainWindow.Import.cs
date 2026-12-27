using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace Arto.Cad;

internal sealed partial class MainWindow
{
    private static readonly (string Unit, string Name)[] ImportUnits =
        [("mm", "Millimetres (mm)"), ("cm", "Centimetres (cm)"), ("m", "Metres (m)"), ("in", "Inches (in)"), ("ft", "Feet (ft)")];

    private async Task Import()
    {
        var picker = Owned(new FileOpenPicker());
        picker.FileTypeFilter.Add(".dwg");
        picker.FileTypeFilter.Add(".dxf");
        if (await picker.PickSingleFileAsync() is not { } file) return;
        try
        {
            var loaded = Read(file.Path);
            if (await ImportChoices(file.Name, loaded) is not { } choice) return;
            loaded.Drawing.Units = choice.Units;
            var count = loaded.Drawing.Entities.Count;
            var block = "";
            session.Change(drawing =>
            {
                if (choice.Block is null) drawing.ImportAsConcept(loaded.Drawing);
                else
                {
                    block = drawing.ImportAsBlock(loaded.Drawing, choice.Block);
                    if (!drawing.Layers.Any(l => l.Name == Disciplines.SketchLayer)) drawing.SetLayer(new(Disciplines.SketchLayer, 8));
                    drawing.Replace(drawing.Entities[^1] with { Layer = Disciplines.SketchLayer, Source = drawing.Entities[^1].Layer });
                }
                drawing.Tab = "Concept";
            });
            session.Say($"Imported {count} objects from {file.Name}{(block.Length > 0 ? $" as block {block}" : "")}." +
                (loaded.Skipped > 0 ? $" {loaded.Skipped} of kinds ARTO Draft does not read are left out." : "") +
                " It is on the Concept tab: TOLEVEL places a part of it on a floor.");
            canvas.Fit();
        }
        catch (Exception exception) when (Unreadable(exception) || exception is InvalidOperationException)
        {
            session.Say($"Could not import {file.Name}. {exception.Message}");
        }
        Refresh();
    }

    /// <summary>The units the file is drawn in, and whether it comes in loose or as one block. Null when cancelled.</summary>
    private async Task<(string Units, string? Block)?> ImportChoices(string name, DxfLoad loaded)
    {
        var units = new ComboBox
        {
            Header = "Units of the file", ItemsSource = ImportUnits.Select(u => u.Name).ToArray(), Width = 320,
            SelectedIndex = Math.Max(0, Array.FindIndex(ImportUnits, u => u.Unit == loaded.Drawing.Units))
        };
        AutomationProperties.SetName(units, "Units of the file");
        var note = new TextBlock
        {
            Text = loaded.UnitsGiven ? "As the file says." : "The file does not say. Check the size below.", TextWrapping = TextWrapping.Wrap
        };
        var size = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var extent = loaded.Drawing.Extent();
        void Measure()
        {
            if (extent is not var (min, max)) return;
            // In metres, so that a wrong unit shows at once.
            var metres = new Drawing { Units = ImportUnits[units.SelectedIndex].Unit }.MetresPerUnit;
            size.Text = FormattableString.Invariant($"Size: {(max.X - min.X) * metres:0.##} × {(max.Y - min.Y) * metres:0.##} m");
        }
        units.SelectionChanged += (_, _) => Measure();
        Measure();

        var asBlock = new CheckBox { Content = "Import as one block" };
        var block = new TextBox { Header = "Block name", Text = Path.GetFileNameWithoutExtension(name), Width = 320, IsEnabled = false, IsSpellCheckEnabled = false };
        AutomationProperties.SetName(block, "Block name");
        asBlock.Click += (_, _) => block.IsEnabled = asBlock.IsChecked == true;

        var page = new StackPanel { Spacing = 8 };
        foreach (var control in new FrameworkElement[] { units, note, size, asBlock, block }) page.Children.Add(control);
        var window = new ContentDialog
        {
            Title = $"Import {name}", Content = page, PrimaryButtonText = "Import", CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary, XamlRoot = root.XamlRoot, RequestedTheme = ElementTheme.Light
        };
        return await window.ShowAsync() == ContentDialogResult.Primary
            ? (ImportUnits[units.SelectedIndex].Unit, asBlock.IsChecked == true ? block.Text : null) : null;
    }
}
