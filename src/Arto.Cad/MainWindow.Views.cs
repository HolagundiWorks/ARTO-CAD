using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Arto.Cad;

internal sealed partial class MainWindow
{
    private readonly StackPanel disciplineTabs = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
    private readonly StackPanel levelTabs = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
    private string levelsShown = "-";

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
        foreach (var tab in disciplineTabs.Children.OfType<ToggleButton>()) tab.IsChecked = (string)tab.Tag == drawing.Tab;

        // Floors from the lowest up, then the sections and elevations in the order they were made.
        var levels = drawing.Levels.Where(l => !Levels.IsView(l.Name)).OrderBy(l => l.Elevation)
            .Concat(drawing.Levels.Where(l => Levels.IsView(l.Name))).ToList();
        var state = string.Join('|', levels.Select(l => l.Name));
        if (state != levelsShown)
        {
            levelsShown = state;
            levelTabs.Children.Clear();
            foreach (var level in levels)
                levelTabs.Children.Add(ViewTab(level.Name, level.Name, () => ShowLevel(level.Name)));
            var define = new Button { Content = levels.Count == 0 ? "Add levels…" : "Levels…", Height = 28, MinHeight = 28, Padding = new(8, 0, 8, 0), FontSize = TextSizes.Body };
            define.Click += (_, _) => ProjectDetails("Levels");
            levelTabs.Children.Add(define);
        }
        foreach (var tab in levelTabs.Children.OfType<ToggleButton>())
            tab.IsChecked = ((string)tab.Tag).Equals(drawing.CurrentLevel, StringComparison.OrdinalIgnoreCase);
    }

    private void ShowLevel(string name)
    {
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
