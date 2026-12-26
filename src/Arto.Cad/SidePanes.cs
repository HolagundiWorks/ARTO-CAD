using System.Text.RegularExpressions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace Arto.Cad;

/// <summary>The parts both side panes are made of: a ruled edge, and sections that open when they are needed.</summary>
internal static partial class Pane
{
    public const double Width = 248;

    /// <param name="edge">The rule between the pane and the drawing: "0,0,1,0" on the left pane, "1,0,0,0" on the right.</param>
    public static Border Edge(UIElement child, string edge)
    {
        var border = (Border)Microsoft.UI.Xaml.Markup.XamlReader.Load($$"""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Width="{{(int)Width}}"
                    Background="{ThemeResource EstiBackground}" BorderBrush="{ThemeResource EstiBorder}" BorderThickness="{{edge}}" />
            """);
        border.Child = child;
        return border;
    }

    public static Expander Section(string icon, string title, UIElement content, bool open)
    {
        var section = new Expander
        {
            Header = Icons.Label(icon, title), Content = content, IsExpanded = open,
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch
        };
        AutomationProperties.SetName(section, title);
        return section;
    }

    public static Button Tool(string icon, string text, Action run)
    {
        var button = new Button
        {
            Content = Icons.Label(icon, text), Height = 28,
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left
        };
        AutomationProperties.SetName(button, text);
        ToolTipService.SetToolTip(button, text);
        button.Click += (_, _) => run();
        return button;
    }

    /// <summary>Buttons two to a row.</summary>
    public static Grid Tools(IEnumerable<(string Icon, string Text, Action Run)> tools)
    {
        var grid = new Grid { ColumnSpacing = 4, RowSpacing = 4 };
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        var i = 0;
        foreach (var (icon, text, run) in tools)
        {
            if (i % 2 == 0) grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
            var button = Tool(icon, text, run);
            Grid.SetRow(button, i / 2);
            Grid.SetColumn(button, i % 2);
            grid.Children.Add(button);
            i++;
        }
        return grid;
    }
}

/// <summary>The left pane: the properties of what is selected, hatching under them, and the building elements to draw.</summary>
internal sealed partial class LeftPane : UserControl
{
    private readonly Session session;
    private readonly StackPanel properties = new() { Spacing = 4 };
    private readonly List<Action<Property>> update = [];
    private string shown = "";

    /// <param name="command">Starts a command from its words, as typed.</param>
    public LeftPane(Session session, Action<string[]> command)
    {
        this.session = session;
        FontSize = 13;
        // In the order of HatchEntity.Patterns.
        var hatches = new (string Icon, string Text)[]
        {
            ("hatch", "Diagonal"), ("cross", "Cross"), ("tiles", "Tiles"), ("wall", "Brick"),
            ("sand", "Sand"), ("concrete", "Concrete"), ("solid", "Solid")
        };
        var elements = new (string Icon, string Text, string Command)[]
        {
            ("wall", "Wall", "WALL"), ("door", "Door", "DOOR"), ("window", "Window", "WINDOW"), ("column", "Column", "COLUMN"),
            ("beam", "Beam", "BEAM"), ("grid", "Grid", "GRID"), ("stair", "Stair", "STAIR"), ("levels", "Levels", "LEVEL"),
            ("levelmark", "Level mark", "LEVELMARK")
        };
        var stack = new StackPanel { Spacing = 4, Padding = new(4) };
        stack.Children.Add(Pane.Section("list", "Properties", properties, true));
        stack.Children.Add(Pane.Section("hatch", "Hatch", Pane.Tools(HatchEntity.Patterns.Zip(hatches)
            .Select(h => (h.Second.Icon, h.Second.Text, (Action)(() => command(["HATCH", h.First]))))), false));
        stack.Children.Add(Pane.Section("building", "Building",
            Pane.Tools(elements.Select(e => (e.Icon, e.Text, (Action)(() => command([e.Command]))))), true));
        Content = Pane.Edge(new ScrollViewer { Content = stack }, "0,0,1,0");
    }

    public void Refresh()
    {
        var (title, items) = Properties.Of(session.Drawing, session.Selection);
        // Controls are kept while the same things are selected, so that the one in use keeps the focus.
        var state = $"{title}|{string.Join(',', session.Selection)}|" +
            string.Join('|', items.Select(p => $"{p.Label}{p.Set is null}{string.Join(';', p.Choices ?? [])}"));
        if (state == shown)
        {
            for (var i = 0; i < items.Count; i++) update[i](items[i]);
            return;
        }
        shown = state;
        update.Clear();
        properties.Children.Clear();
        properties.Children.Add(new TextBlock { Text = title, TextWrapping = TextWrapping.Wrap });
        if (items.Count == 0)
            properties.Children.Add(new TextBlock { Text = "Pick an object to see and change its sizes.", TextWrapping = TextWrapping.Wrap });
        foreach (var item in items) properties.Children.Add(Row(item));
    }

    private Grid Row(Property item)
    {
        var row = new Grid { ColumnSpacing = 8, MinHeight = 28 };
        row.ColumnDefinitions.Add(new() { Width = new(96) });
        row.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        row.Children.Add(new TextBlock { Text = item.Label, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
        var current = item;
        FrameworkElement control;
        if (item.Choices is { } choices && item.Set is not null)
        {
            var box = new ComboBox { ItemsSource = choices, MinHeight = 28, Height = 28, MinWidth = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
            box.SelectedItem = choices.FirstOrDefault(c => c == item.Value);
            box.SelectionChanged += (_, _) =>
            {
                if (box.SelectedItem is string picked && picked != current.Value) Apply(current, picked);
            };
            update.Add(p => { current = p; box.SelectedItem = choices.FirstOrDefault(c => c == p.Value); });
            control = box;
        }
        else
        {
            var box = new TextBox { Text = item.Value, IsReadOnly = item.Set is null, IsSpellCheckEnabled = false };
            void Commit()
            {
                if (current.Set is null || box.Text == current.Value || current.Value.Length == 0 && box.Text.Length == 0) return;
                var text = box.Text;
                current = current with { Value = text };
                Apply(current, text);
            }
            box.KeyDown += (_, args) => { if (args.Key == Windows.System.VirtualKey.Enter) { args.Handled = true; Commit(); } };
            box.LostFocus += (_, _) => Commit();
            update.Add(p => { current = p; box.Text = p.Value; });
            control = box;
        }
        AutomationProperties.SetName(control, item.Label);
        Grid.SetColumn(control, 1);
        row.Children.Add(control);
        return row;
    }

    // Applied after the event that asked for it, since applying redraws the pane.
    private void Apply(Property property, string value) => DispatcherQueue.TryEnqueue(() =>
    {
        try
        {
            session.Change(drawing =>
            {
                var before = drawing.Snapshot();
                try { property.Set!(drawing, value); }
                catch (InvalidOperationException)
                {
                    if (drawing.Version != before.Version) drawing.Restore(before);
                    throw;
                }
            });
        }
        catch (InvalidOperationException exception)
        {
            session.Say(exception.Message);
            // Puts the value that stands back in the box.
            shown = "";
            session.Change(_ => { });
        }
    });
}

/// <summary>The right pane: a tab for the layers and one for the blocks that come with ARTO CAD, by trade.</summary>
internal sealed partial class RightPane : UserControl
{
    private readonly SelectorBar tabs = new();
    private readonly SelectorBarItem layersTab = new() { Text = "Layers", Icon = Icons.Get("layers") };
    private readonly SelectorBarItem blocksTab = new() { Text = "Blocks", Icon = Icons.Get("category") };
    private readonly LayerPanel layers;

    public RightPane(Session session, Action<string[]> command)
    {
        FontSize = 13;
        layers = new(session, command);
        foreach (var tab in new[] { layersTab, blocksTab }) (tab.Height, tab.MinHeight, tab.Padding) = (28, 28, new(8, 0, 8, 0));
        var blocks = new StackPanel { Spacing = 4, Padding = new(4) };
        // Vehicles sit with the furniture.
        foreach (var (icon, title, groups) in new (string, string, string[])[]
        {
            ("electrical", "Electrical", ["ELEC"]), ("plumbing", "Plumbing", ["PLMB"]),
            ("furniture", "Furniture and vehicles", ["FURN", "VEHC"]), ("landscape", "Landscape", ["LAND"]),
            ("air", "Air conditioning", ["HVAC"]), ("interior", "Interior", ["INTR"])
        })
        {
            var list = new StackPanel();
            var section = Pane.Section(icon, title, list, false);
            // The list is made when the section is first opened.
            section.Expanding += (_, _) =>
            {
                if (list.Children.Count > 0) return;
                foreach (var group in groups)
                {
                    if (groups.Length > 1) list.Children.Add(new TextBlock { Text = Library.Groups[group].Title, Margin = new(0, 4, 0, 4) });
                    list.Children.Add(Symbols(Library.Names.Where(n => Library.Group(n) == group), command));
                }
            };
            blocks.Children.Add(section);
        }
        var scroll = new ScrollViewer { Content = blocks, Visibility = Visibility.Collapsed };

        tabs.Items.Add(layersTab);
        tabs.Items.Add(blocksTab);
        tabs.SelectedItem = layersTab;
        tabs.SelectionChanged += (_, _) =>
        {
            var showBlocks = tabs.SelectedItem == blocksTab;
            scroll.Visibility = showBlocks ? Visibility.Visible : Visibility.Collapsed;
            layers.Visibility = showBlocks ? Visibility.Collapsed : Visibility.Visible;
        };

        var page = new Grid();
        page.RowDefinitions.Add(new() { Height = GridLength.Auto });
        page.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });
        page.Children.Add(tabs);
        Grid.SetRow(layers, 1);
        page.Children.Add(layers);
        Grid.SetRow(scroll, 1);
        page.Children.Add(scroll);
        Content = Pane.Edge(page, "1,0,0,0");
    }

    public void ShowLayers()
    {
        Visibility = Visibility.Visible;
        tabs.SelectedItem = layersTab;
        layers.Refresh();
    }

    public void Refresh() => layers.Refresh();

    private static ListView Symbols(IEnumerable<string> names, Action<string[]> command)
    {
        var list = new ListView { SelectionMode = ListViewSelectionMode.None, IsItemClickEnabled = true };
        foreach (var name in names)
        {
            var label = Spaced().Replace(name[(name.IndexOf('-') + 1)..], " ");
            var item = new TextBlock { Text = label, Tag = name, TextTrimming = TextTrimming.CharacterEllipsis };
            ToolTipService.SetToolTip(item, label);
            list.Items.Add(item);
        }
        list.ItemClick += (_, args) => command(["LIBRARY", (string)((TextBlock)args.ClickedItem).Tag]);
        return list;
    }

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex Spaced();
}
