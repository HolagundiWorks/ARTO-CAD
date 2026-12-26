using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Arto.Cad;

/// <summary>The layers tab: current layer, colour, on and lock, and a box to add one. LAYER shows it.</summary>
internal sealed partial class LayerPanel : UserControl
{
    private const string Widths = "*,24,24,32";
    private static readonly (int Index, string Name)[] Colours =
        [(7, "Black"), (1, "Red"), (2, "Yellow"), (3, "Green"), (4, "Cyan"), (5, "Blue"), (6, "Magenta"), (8, "Grey"), (9, "Light grey"), (30, "Orange")];

    private readonly Session session;
    private readonly StackPanel rows = new();
    private readonly TextBox name = new() { PlaceholderText = "New layer name", IsSpellCheckEnabled = false };
    private string shown = "";

    public LayerPanel(Session session, Action<string[]> command)
    {
        this.session = session;
        FontSize = TextSizes.Body;
        var add = new Button { Content = Icons.Label("add", "Add layer"), Height = 24, Padding = new(8, 0, 8, 0) };
        AutomationProperties.SetName(add, "Add layer");
        add.Click += (_, _) => Add();
        name.KeyDown += (_, args) => { if (args.Key == Windows.System.VirtualKey.Enter) { args.Handled = true; Add(); } };
        AutomationProperties.SetName(name, "New layer name");
        var actions = new MenuFlyout();
        foreach (var (icon, text, words) in new (string, string, string[])[]
        {
            ("view", "Isolate layers of objects", ["LAYISO"]), ("layers", "Restore isolated layers", ["LAYUNISO"]),
            ("checkmark", "Turn all layers on", ["LAYON"]), ("map", "Map to standard layers…", ["LAYMAP", "Suggest"])
        })
        {
            var item = new MenuFlyoutItem { Text = text, Icon = Icons.Get(icon) };
            item.Click += (_, _) => command(words);
            actions.Items.Add(item);
        }
        var more = new DropDownButton { Content = Icons.Label("tools", "Layer actions"), Height = 24, Padding = new(8, 0, 8, 0), Flyout = actions };
        AutomationProperties.SetName(more, "Layer actions");

        var header = Line();
        foreach (var (text, column) in new[] { ("Layer", 0), ("Col", 1), ("On", 2), ("Lock", 3) })
        {
            var title = TextSizes.LabelText(text);
            title.VerticalAlignment = VerticalAlignment.Center;
            Place(header, title, column);
        }
        var foot = new Grid { ColumnSpacing = 4 };
        foot.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        foot.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        foot.Children.Add(name);
        Place(foot, add, 1);

        var page = new Grid { RowSpacing = 4, Padding = new(8, 4, 4, 4) };
        foreach (var height in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto })
            page.RowDefinitions.Add(new() { Height = height });
        page.Children.Add(header);
        var scroll = new ScrollViewer { Content = rows };
        Grid.SetRow(scroll, 1);
        page.Children.Add(scroll);
        Grid.SetRow(foot, 2);
        page.Children.Add(foot);
        Grid.SetRow(more, 3);
        page.Children.Add(more);
        Content = page;
    }

    private static Button Flip(string icon, string label)
    {
        var button = new Button
        {
            Content = Icons.Get(icon), Width = 24, Height = 24, MinWidth = 0, Padding = new(0),
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new(0)
        };
        Named(button, label);
        return button;
    }

    private static Grid Line()
    {
        var grid = new Grid { ColumnSpacing = 2, MinHeight = 24 };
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
        var drawing = session.Drawing;
        // Rows are rebuilt only when the layers change, so that a control keeps the focus while it is used.
        var state = drawing.Tab + drawing.CurrentLayer + string.Join('|', drawing.Layers);
        if (state == shown) return;
        shown = state;
        rows.Children.Clear();
        foreach (var layer in drawing.Layers.Where(l => drawing.InTab(l.Name)))
        {
            var line = Line();
            // The current layer is the one in bold blue.
            var current = layer.Name == drawing.CurrentLayer;
            var pick = new Button
            {
                Content = new TextBlock { Text = layer.Name, TextTrimming = TextTrimming.CharacterEllipsis },
                MinWidth = 0, Height = 24, Padding = new(4, 0, 0, 0), FontSize = TextSizes.Body,
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left,
                Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new(0)
            };
            if (current)
            {
                var label = (TextBlock)pick.Content;
                label.FontWeight = Microsoft.UI.Text.FontWeights.Bold;
                label.Foreground = (Brush)Microsoft.UI.Xaml.Application.Current.Resources["EstiInteractiveText"];
            }
            AutomationProperties.SetName(pick, current ? $"{layer.Name}, current layer" : $"Make {layer.Name} current");
            ToolTipService.SetToolTip(pick, current ? $"{layer.Name} is the current layer" : $"Make {layer.Name} current");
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
            // The icon shows the state, and the name says what a press does.
            var on = Flip(layer.Visible ? "eye" : "eye-off", layer.Visible ? $"Hide {layer.Name}" : $"Show {layer.Name}");
            on.Click += (_, _) => session.Change(d => d.SetLayer(d.LayerOf(layer.Name) with { Visible = !layer.Visible }));
            Place(line, on, 2);
            var locked = Flip(layer.Locked ? "lock" : "unlock", layer.Locked ? $"Unlock {layer.Name}" : $"Lock {layer.Name}");
            locked.Click += (_, _) => session.Change(d => d.SetLayer(d.LayerOf(layer.Name) with { Locked = !layer.Locked }));
            Place(line, locked, 3);
            rows.Children.Add(line);
        }
    }

    private static Windows.UI.Color Shown(SkiaSharp.SKColor color) => Windows.UI.Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue);
}
