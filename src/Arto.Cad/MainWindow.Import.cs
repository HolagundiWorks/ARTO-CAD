using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace Arto.Cad;

internal sealed partial class MainWindow
{
    private static readonly (string Unit, string Name)[] ImportUnits =
        [("mm", "Millimetres (mm)"), ("cm", "Centimetres (cm)"), ("m", "Metres (m)"), ("in", "Inches (in)"), ("ft", "Feet (ft)")];

    /// <param name="Scale">How many times larger the building is than what the file holds: the plot scale of a PDF, else 1.</param>
    /// <param name="Map">Layers of the file and the standard ones they go to.</param>
    private sealed record ImportChoice(string Units, bool Imperial, double Scale, string? Block, IReadOnlyDictionary<string, string> Map);

    private async Task Import()
    {
        var picker = Owned(new FileOpenPicker());
        picker.FileTypeFilter.Add(".dwg");
        picker.FileTypeFilter.Add(".dxf");
        picker.FileTypeFilter.Add(".pdf");
        if (await picker.PickSingleFileAsync() is not { } file) return;
        try
        {
            var pdf = Path.GetExtension(file.Path).Equals(".pdf", StringComparison.OrdinalIgnoreCase);
            var page = 1;
            if (pdf && await Task.Run(() => PdfImport.Pages(file.Path)) is var pages and > 1)
            {
                if (await PageChoice(file.Name, pages) is not { } wanted) return;
                page = wanted;
            }
            var loaded = pdf ? await Task.Run(() => PdfImport.Read(file.Path, page)) : Read(file.Path);
            if (await ImportChoices(file.Name, loaded, pdf) is not { } choice) return;
            loaded.Drawing.Units = choice.Units;
            if (choice.Scale != 1) loaded.Drawing.Enlarge(choice.Scale);
            var count = loaded.Drawing.Entities.Count;
            var block = "";
            var before = session.Drawing.Entities.Select(e => e.Id).ToHashSet();
            session.Change(drawing =>
            {
                drawing.Tab = "Concept";
                drawing.Info[Drawing.ImportSystem] = choice.Imperial ? "imperial" : "metric";
                if (choice.Block is null) drawing.ImportAsConcept(loaded.Drawing, choice.Map);
                else
                {
                    block = drawing.ImportAsBlock(loaded.Drawing, choice.Block);
                    if (!drawing.Layers.Any(l => l.Name == Disciplines.SketchLayer)) drawing.SetLayer(new(Disciplines.SketchLayer, 8));
                    drawing.Replace(drawing.Entities[^1] with { Layer = Disciplines.SketchLayer, Source = drawing.Entities[^1].Layer });
                }
            });
            session.Say($"Imported {count} objects from {file.Name}{(block.Length > 0 ? $" as block {block}" : "")}." +
                (loaded.Skipped > 0 ? $" {loaded.Skipped} of kinds ARTO Draft does not read are left out." : "") +
                (session.Drawing.Tab == "Concept" ? " It is on the Concept tab: TOLEVEL places a part of it on a floor." : "") +
                " FINDWALLS finds its walls, doors and windows.");
            canvas.Fit();
            // The size is checked against a length the user knows before anything is measured by it. Enter keeps it.
            session.Selection.Clear();
            session.Selection.AddRange(session.Drawing.Entities.Where(e => !before.Contains(e.Id)).Select(e => e.Id));
            session.Submit("CALIBRATE");
        }
        catch (Exception exception) when (Unreadable(exception) || exception is InvalidOperationException)
        {
            session.Say($"Could not import {file.Name}. {exception.Message}");
        }
        Refresh();
    }

    private async Task<int?> PageChoice(string name, int pages)
    {
        var page = new NumberBox { Header = $"Page, 1 to {pages}", Value = 1, Minimum = 1, Maximum = pages, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline };
        AutomationProperties.SetName(page, "Page");
        var window = new ContentDialog
        {
            Title = $"Import {name}", Content = page, PrimaryButtonText = "Next", CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary, XamlRoot = root.XamlRoot, RequestedTheme = ElementTheme.Light
        };
        if (await window.ShowAsync() != ContentDialogResult.Primary) return null;
        return double.IsNaN(page.Value) ? 1 : (int)page.Value;
    }

    /// <summary>
    /// The units or scale of the file, the standard layers its own go to, and whether it comes in loose or as one
    /// block. Null when cancelled.
    /// </summary>
    private async Task<ImportChoice?> ImportChoices(string name, DxfLoad loaded, bool pdf)
    {
        var page = new StackPanel { Spacing = 8 };
        var size = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var extent = loaded.Drawing.Extent();
        var note = new TextBlock
        {
            Text = pdf ? "A PDF holds the sheet, not the building. Give the scale it was plotted at. If you do not know it, go on: the next step asks for a length you know."
                : loaded.UnitsGiven ? "As the file says." : "The file does not say. Check the size below.",
            TextWrapping = TextWrapping.Wrap
        };
        // A PDF is on paper, so what is asked is which system its dimensions are in.
        var units = new ComboBox
        {
            Header = pdf ? "Dimensions are in" : "Units of the file", Width = 320, HorizontalAlignment = HorizontalAlignment.Left,
            ItemsSource = pdf ? new[] { "Metric (main walls 230 mm)", "Feet and inches (main walls 9\")" } : ImportUnits.Select(u => u.Name).ToArray(),
            SelectedIndex = pdf ? session.Drawing.Imperial ? 1 : 0 : Math.Max(0, Array.FindIndex(ImportUnits, u => u.Unit == loaded.Drawing.Units))
        };
        AutomationProperties.SetName(units, pdf ? "Dimensions are in" : "Units of the file");
        // An eighth of an inch to the foot is 1:96.
        var scale = new NumberBox { Header = "Plotted at a scale of 1 to", Value = units.SelectedIndex == 1 ? 96 : 100, Minimum = 1, Maximum = 100000, Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetName(scale, "Plotted at a scale of 1 to");
        string Unit() => pdf ? "mm" : ImportUnits[units.SelectedIndex].Unit;
        double Times() => pdf && !double.IsNaN(scale.Value) ? scale.Value : 1;
        void Measure()
        {
            if (extent is not var (min, max)) return;
            // In metres, so that a wrong unit shows at once.
            var metres = new Drawing { Units = Unit() }.MetresPerUnit * Times();
            size.Text = FormattableString.Invariant($"Size: {(max.X - min.X) * metres:0.##} × {(max.Y - min.Y) * metres:0.##} m");
        }
        units.SelectionChanged += (_, _) =>
        {
            if (pdf && scale.Value is 96 or 100) scale.Value = units.SelectedIndex == 1 ? 96 : 100;
            Measure();
        };
        scale.ValueChanged += (_, _) => Measure();
        Measure();
        page.Children.Add(units);
        if (pdf) page.Children.Add(scale);
        page.Children.Add(note);
        page.Children.Add(size);

        // Layers with names say what is on them, so they are matched before anything comes in.
        const string leave = "Leave as sketch";
        var choices = LayerMap.Standard.Where(l => l.Name != "0" && !Disciplines.Sketch(l.Name)).Select(l => l.Name).Prepend(leave).ToArray();
        var boxes = new List<(string Layer, ComboBox Box)>();
        var layers = new StackPanel { Spacing = 4 };
        foreach (var layer in loaded.Drawing.Entities.GroupBy(e => e.Layer, StringComparer.OrdinalIgnoreCase)
                     .Where(g => g.Key is not ("0" or PdfImport.Lines)).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            var row = new Grid { ColumnSpacing = 8 };
            row.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new() { Width = new(152) });
            var label = new TextBlock { Text = $"{layer.Key} ({layer.Count()})", VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            ToolTipService.SetToolTip(label, label.Text);
            var standard = LayerMap.IsStandard(layer.Key) ? LayerMap.Standard.First(l => l.Name.Equals(layer.Key, StringComparison.OrdinalIgnoreCase)).Name : LayerMap.Suggest(layer.Key);
            var box = new ComboBox { ItemsSource = choices, SelectedItem = standard is not null && choices.Contains(standard) ? standard : leave, HorizontalAlignment = HorizontalAlignment.Stretch };
            AutomationProperties.SetName(box, $"Standard layer for {layer.Key}");
            Grid.SetColumn(box, 1);
            row.Children.Add(label);
            row.Children.Add(box);
            layers.Children.Add(row);
            boxes.Add((layer.Key, box));
        }
        if (boxes.Count > 0)
        {
            page.Children.Add(new TextBlock { Text = "Layers of the file, and where they go", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
            page.Children.Add(new ScrollViewer { Content = layers, MaxHeight = 240, Padding = new(0, 0, 12, 0) });
        }

        var asBlock = new CheckBox { Content = "Import as one block" };
        var block = new TextBox { Header = "Block name", Text = Path.GetFileNameWithoutExtension(name), Width = 320, HorizontalAlignment = HorizontalAlignment.Left, IsEnabled = false, IsSpellCheckEnabled = false };
        AutomationProperties.SetName(block, "Block name");
        asBlock.Click += (_, _) =>
        {
            block.IsEnabled = asBlock.IsChecked == true;
            foreach (var (_, box) in boxes) box.IsEnabled = asBlock.IsChecked != true;
        };
        page.Children.Add(asBlock);
        page.Children.Add(block);
        var window = new ContentDialog
        {
            Title = $"Import {name}", Content = new ScrollViewer { Content = page }, PrimaryButtonText = "Import", CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary, XamlRoot = root.XamlRoot, RequestedTheme = ElementTheme.Light
        };
        if (await window.ShowAsync() != ContentDialogResult.Primary) return null;
        var map = boxes.Where(b => b.Box.SelectedItem is string to && to != leave).ToDictionary(b => b.Layer, b => (string)b.Box.SelectedItem, StringComparer.OrdinalIgnoreCase);
        return new(Unit(), pdf ? units.SelectedIndex == 1 : Unit() is "in" or "ft", Times(), asBlock.IsChecked == true ? block.Text : null, map);
    }
}
