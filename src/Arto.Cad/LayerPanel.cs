using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Arto.Cad;

/// <summary>The layers beside the drawing: current layer, colour, on and lock, and a box to add one. LAYER shows it.</summary>
internal sealed partial class LayerPanel : UserControl
{
    private const string Widths = "*,28,28,28,28";
    private static readonly (int Index, string Name)[] Colours =
        [(7, "White"), (1, "Red"), (2, "Yellow"), (3, "Green"), (4, "Cyan"), (5, "Blue"), (6, "Magenta"), (8, "Grey"), (9, "Light grey"), (30, "Orange")];

    private readonly Session session;
    private readonly StackPanel rows = new();
    private readonly TextBox name = new() { PlaceholderText = "New layer name", IsSpellCheckEnabled = false };
    private string shown = "";

    public event Action? Closed;

    public LayerPanel(Session session)
    {
        this.session = session;
        Width = 300;
        Visibility = Visibility.Collapsed;
        var add = new Button { Content = "Add layer", Height = 28 };
        add.Click += (_, _) => Add();
        name.KeyDown += (_, args) => { if (args.Key == Windows.System.VirtualKey.Enter) { args.Handled = true; Add(); } };
        AutomationProperties.SetName(name, "New layer name");
        var close = new Button { Content = "Close", Height = 28 };
        close.Click += (_, _) => Toggle(false);

        var header = Line();
        foreach (var (text, column) in new[] { ("Layer", 0), ("Col", 1), ("On", 2), ("Lock", 3) })
        {
            var title = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
            Place(header, title, column);
            // The last heading is wider than its box, so it also takes the spare column.
            if (column == 3) Grid.SetColumnSpan(title, 2);
        }
        var foot = new Grid { ColumnSpacing = 8 };
        foot.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        foot.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        foot.Children.Add(name);
        Place(foot, add, 1);

        var page = new Grid { RowSpacing = 8, Padding = new(12, 8, 12, 8) };
        foreach (var height in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto })
            page.RowDefinitions.Add(new() { Height = height });
        page.Children.Add(header);
        var scroll = new ScrollViewer { Content = rows };
        Grid.SetRow(scroll, 1);
        page.Children.Add(scroll);
        Grid.SetRow(foot, 2);
        page.Children.Add(foot);
        close.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetRow(close, 3);
        page.Children.Add(close);
        Content = page;
    }

    public void Toggle(bool? show = null)
    {
        var open = show ?? Visibility != Visibility.Visible;
        Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        shown = "";
        if (open) Refresh();
        else Closed?.Invoke();
    }

    private static Grid Line()
    {
        var grid = new Grid { ColumnSpacing = 4, MinHeight = 28 };
        foreach (var width in Widths.Split(','))
            grid.ColumnDefinitions.Add(new() { Width = width == "*" ? new(1, GridUnitType.Star) : new(double.Parse(width, System.Globalization.CultureInfo.InvariantCulture)) });
        return grid;
    }

    private static void Place(Grid grid, FrameworkElement element, int column)
    {
        Grid.SetColumn(element, column);
        grid.Children.Add(element);
    }

    private static void Named(Control control, string label)
    {
        AutomationProperties.SetName(control, label);
        ToolTipService.SetToolTip(control, label);
    }

    private void Add()
    {
        var wanted = name.Text.Trim().ToUpperInvariant();
        if (wanted.Length == 0) return;
        if (wanted.Length > 100 || wanted.Any(c => char.IsControl(c) || "<>/\\\":;?*|,=`".Contains(c)))
        {
            session.Say("Use a layer name without punctuation such as / : ; or ,.");
            session.Change(_ => { });
            return;
        }
        name.Text = "";
        session.Change(drawing =>
        {
            var existing = drawing.Layers.FirstOrDefault(l => l.Name.Equals(wanted, StringComparison.OrdinalIgnoreCase));
            if (existing is null) drawing.SetLayer(new(wanted, 7));
            drawing.CurrentLayer = existing?.Name ?? wanted;
            drawing.Changed();
        });
    }

    public void Refresh()
    {
        if (Visibility != Visibility.Visible) return;
        var drawing = session.Drawing;
        // Rows are rebuilt only when the layers change, so that a control keeps the focus while it is used.
        var state = drawing.CurrentLayer + string.Join('|', drawing.Layers);
        if (state == shown) return;
        shown = state;
        rows.Children.Clear();
        foreach (var layer in drawing.Layers)
        {
            var line = Line();
            var pick = new RadioButton { Content = layer.Name, GroupName = "layer", IsChecked = layer.Name == drawing.CurrentLayer, MinWidth = 0 };
            Named(pick, $"Make {layer.Name} current");
            pick.Click += (_, _) => session.Change(d =>
            {
                d.CurrentLayer = layer.Name;
                d.SetLayer(d.LayerOf(layer.Name) with { Visible = true });
            });
            Place(line, pick, 0);
            var swatch = new Button
            {
                Width = 24, Height = 24, MinWidth = 0, Padding = new(0),
                Content = new Microsoft.UI.Xaml.Shapes.Rectangle
                {
                    Width = 14, Height = 14,
                    Fill = new SolidColorBrush(Shown(Renderer.Color(layer.Color))),
                    Stroke = (Brush)Microsoft.UI.Xaml.Application.Current.Resources["TextFillColorPrimaryBrush"], StrokeThickness = 1
                }
            };
            Named(swatch, $"Colour, line type and weight of {layer.Name}");
            var menu = new MenuFlyout();
            foreach (var (index, colour) in Colours)
            {
                var item = new MenuFlyoutItem { Text = colour };
                item.Click += (_, _) => session.Change(d => d.SetLayer(d.LayerOf(layer.Name) with { Color = index }));
                menu.Items.Add(item);
            }
            var types = new MenuFlyoutSubItem { Text = "Line type" };
            foreach (var type in LineTypes.Patterns.Keys.Prepend(LineTypes.Continuous))
            {
                var item = new ToggleMenuFlyoutItem { Text = type, IsChecked = layer.LineType == type };
                item.Click += (_, _) => session.Change(d => d.SetLayer(d.LayerOf(layer.Name) with { LineType = type }));
                types.Items.Add(item);
            }
            var weights = new MenuFlyoutSubItem { Text = "Line weight" };
            foreach (var weight in LineWeights.Standard.Prepend(0))
            {
                var label = weight == 0 ? "Default" : FormattableString.Invariant($"{weight:0.00} mm");
                var item = new ToggleMenuFlyoutItem { Text = label, IsChecked = layer.Weight == weight };
                item.Click += (_, _) => session.Change(d => d.SetLayer(d.LayerOf(layer.Name) with { Weight = weight }));
                weights.Items.Add(item);
            }
            menu.Items.Add(new MenuFlyoutSeparator());
            menu.Items.Add(types);
            menu.Items.Add(weights);
            swatch.Flyout = menu;
            Place(line, swatch, 1);
            var on = new CheckBox { IsChecked = layer.Visible, MinWidth = 0 };
            Named(on, $"Show {layer.Name}");
            on.Click += (_, _) => session.Change(d => d.SetLayer(d.LayerOf(layer.Name) with { Visible = on.IsChecked == true }));
            Place(line, on, 2);
            var locked = new CheckBox { IsChecked = layer.Locked, MinWidth = 0 };
            Named(locked, $"Lock {layer.Name}");
            locked.Click += (_, _) => session.Change(d => d.SetLayer(d.LayerOf(layer.Name) with { Locked = locked.IsChecked == true }));
            Place(line, locked, 3);
            rows.Children.Add(line);
        }
    }

    private static Windows.UI.Color Shown(SkiaSharp.SKColor color) => Windows.UI.Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue);
}
