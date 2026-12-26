using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Arto.Cad;

internal sealed partial class MainWindow
{
    private readonly StackPanel disciplineTabs = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
    // Neighbours share the room their curves take.
    private readonly StackPanel levelTabs = new() { Orientation = Orientation.Horizontal, Spacing = -Flare };
    private string levelsShown = "-";

    private readonly DropDownButton trace = new() { Height = 24, MinHeight = 24, Padding = new(8, 0, 8, 0), Margin = new(8, 0, 0, 0) };

    /// <summary>The button that chooses the floor and the discipline shown faded underneath.</summary>
    private DropDownButton Tracer()
    {
        trace.FontSize = TextSizes.Body;
        AutomationProperties.SetName(trace, "Trace another floor or discipline");
        var menu = new MenuFlyout();
        // Filled when opened, so that it lists the levels there are.
        menu.Opening += (_, _) =>
        {
            var drawing = session.Drawing;
            menu.Items.Clear();
            void Choice(string group, string text, bool chosen, string[] command)
            {
                var item = new RadioMenuFlyoutItem { Text = text, GroupName = group, IsChecked = chosen, MinHeight = 24 };
                item.Click += (_, _) => { Run(command); Refresh(); };
                menu.Items.Add(item);
            }
            menu.Items.Add(new MenuFlyoutItem { Text = "Floor", IsEnabled = false });
            Choice("floor", "Off", drawing.TraceLevel.Length == 0, ["LEVEL", "Trace", "Off"]);
            foreach (var level in drawing.Levels.Where(l => !l.Name.Equals(drawing.CurrentLevel, StringComparison.OrdinalIgnoreCase)))
                Choice("floor", level.Name, level.Name.Equals(drawing.TraceLevel, StringComparison.OrdinalIgnoreCase), ["LEVEL", "Trace", level.Name]);
            menu.Items.Add(new MenuFlyoutSeparator());
            menu.Items.Add(new MenuFlyoutItem { Text = "Discipline", IsEnabled = false });
            Choice("discipline", "Off", drawing.TraceTab.Length == 0, ["TRACE", "Off"]);
            foreach (var tab in Disciplines.Tabs.Where(t => t.Name != drawing.Tab))
                Choice("discipline", tab.Title, tab.Name == drawing.TraceTab, ["TRACE", tab.Name]);
        };
        trace.Flyout = menu;
        return trace;
    }

    private const double Flare = 8;

    // Square where it meets the drawing, rounded below.
    private static T Hanging<T>(T tab) where T : Control
    {
        tab.CornerRadius = new(0, 0, 8, 8);
        tab.BorderThickness = new(0);
        tab.VerticalAlignment = VerticalAlignment.Top;
        tab.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("ms-appx:///LevelTab.xaml") });
        return tab;
    }

    /// <summary>A tab between the two curves that carry the drawing's surface down into it, as on a browser's tabs.</summary>
    private static Grid Flared(ToggleButton tab)
    {
        var holder = new Grid();
        foreach (var width in new[] { new GridLength(Flare), GridLength.Auto, new GridLength(Flare) })
            holder.ColumnDefinitions.Add(new() { Width = width });
        foreach (var (column, data) in new[] { (0, "M 0,0 L 8,0 L 8,8 A 8,8 0 0 0 0,0 Z"), (2, "M 8,0 L 0,0 L 0,8 A 8,8 0 0 1 8,0 Z") })
        {
            var curve = (Microsoft.UI.Xaml.Shapes.Path)Microsoft.UI.Xaml.Markup.XamlReader.Load(
                $"<Path xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Data=\"{data}\" " +
                "Fill=\"{ThemeResource EstiBackground}\" VerticalAlignment=\"Top\" />");
            Grid.SetColumn(curve, column);
            holder.Children.Add(curve);
        }
        Grid.SetColumn(tab, 1);
        holder.Children.Add(tab);
        return holder;
    }

    private static ToggleButton ViewTab(string text, string name, Action run)
    {
        var tab = new ToggleButton
        {
            Content = text, Tag = name, Height = 28, MinHeight = 28, Padding = new(8, 0, 8, 0),
            FontSize = TextSizes.Body, IsTabStop = true
        };
        AutomationProperties.SetName(tab, text);
        tab.Click += (_, _) => run();
        return tab;
    }

    /// <summary>The discipline tabs over the drawing and the level tabs under it, as the drawing now stands.</summary>
    private void RefreshViews()
    {
        var drawing = session.Drawing;
        if (disciplineTabs.Children.Count == 0)
            foreach (var tab in Disciplines.Tabs)
                disciplineTabs.Children.Add(ViewTab(tab.Title, tab.Name, () => { Run(["TAB", tab.Name]); Refresh(); }));
        if (!disciplineTabs.Children.Contains(trace)) disciplineTabs.Children.Add(Tracer());
        foreach (var tab in disciplineTabs.Children.OfType<ToggleButton>()) tab.IsChecked = (string)tab.Tag == drawing.Tab;
        var under = new[] { drawing.TraceLevel, drawing.TraceTab }.Where(t => t.Length > 0).ToArray();
        trace.Content = under.Length == 0 ? "Trace" : $"Trace: {string.Join(" + ", under)}";

        // Floors from the lowest up, then the sections and elevations in the order they were made.
        var levels = drawing.Levels.Where(l => !Levels.IsView(l.Name)).OrderBy(l => l.Elevation)
            .Concat(drawing.Levels.Where(l => Levels.IsView(l.Name))).ToList();
        // Before any level is defined, the usual ones are offered; choosing one defines it.
        var names = levels.Count > 0 ? levels.Select(l => l.Name).ToArray() : Offered;
        var state = $"{levels.Count > 0}|{string.Join('|', names)}";
        if (state != levelsShown)
        {
            levelsShown = state;
            levelTabs.Children.Clear();
            foreach (var name in names)
            {
                var tab = ViewTab(name, name, () => ShowLevel(name));
                levelTabs.Children.Add(Flared(Hanging(tab)));
            }
            var define = new Button { Content = "Edit levels…", Height = 24, MinHeight = 24, Padding = new(8, 0, 8, 0), FontSize = TextSizes.Body };
            define.Click += (_, _) => ProjectDetails("Levels");
            var edit = Hanging(define);
            edit.Margin = new(Flare, 0, 0, 0);
            levelTabs.Children.Add(edit);
        }
        // A drawing without levels is its ground floor.
        var current = drawing.Levels.Count > 0 ? drawing.CurrentLevel : "Ground";
        foreach (var holder in levelTabs.Children.OfType<Grid>())
        {
            var tab = holder.Children.OfType<ToggleButton>().Single();
            var open = ((string)tab.Tag).Equals(current, StringComparison.OrdinalIgnoreCase);
            tab.IsChecked = open;
            foreach (var flare in holder.Children.OfType<Microsoft.UI.Xaml.Shapes.Path>())
                flare.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            Canvas.SetZIndex(holder, open ? 1 : 0);
        }
    }

    private static readonly string[] Offered = ["Ground", "Section-A", "North-Elevation"];

    private void ShowLevel(string name)
    {
        if (session.Drawing.Levels.Count == 0 && name != "Ground")
        {
            session.Cancel();
            // All the offered ones, so that choosing one does not take the other tabs away.
            session.Change(drawing => Levels.Define(drawing, [.. Offered.Select(n => new LevelEntry(null, n, 0))]));
        }
        if (session.Drawing.Levels.Count == 0) { Refresh(); return; }
        var from = session.Drawing.CurrentLevel;
        if (!name.Equals(from, StringComparison.OrdinalIgnoreCase))
        {
            Run(["LEVEL", "Set", name]);
            // A section or elevation is a space of its own, so it is brought into sight.
            if (Levels.IsView(name) || Levels.IsView(from)) canvas.Fit();
        }
        Refresh();
    }
}
