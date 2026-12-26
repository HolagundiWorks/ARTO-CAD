using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace Arto.Cad;

/// <summary>The levels step of the project window: a row for each floor, section and elevation.</summary>
internal sealed class LevelRows
{
    private sealed record Row(string? Was, Grid Line, TextBox Name, TextBox Height, Button Remove);

    private readonly Session session;
    private readonly List<Row> rows = [];
    private readonly StackPanel list = new() { Spacing = 4 };
    private readonly StackPanel add = new() { Orientation = Orientation.Horizontal, Spacing = 8 };
    private bool editing;

    public StackPanel Page { get; } = new() { Spacing = 4 };

    public LevelRows(Session session, bool editing)
    {
        this.session = session;
        this.editing = editing;
        var head = Columns();
        Put(head, new TextBlock { Text = "Name (one word)", FontSize = TextSizes.Label }, 0);
        Put(head, new TextBlock { Text = "Floor height", FontSize = TextSizes.Label }, 1);
        Page.Children.Add(head);
        Page.Children.Add(new ScrollViewer { Content = list, MaxHeight = 216 });
        add.Children.Add(Adder("Add floor", () => Free(["Ground", "First", "Second", "Third", "Fourth", "Fifth", "Terrace"], "Floor-")));
        add.Children.Add(Adder("Add section", () => Free(["Section-A", "Section-B", "Section-C"], "Section-")));
        add.Children.Add(Adder("Add elevation",
            () => Free(["North-Elevation", "South-Elevation", "East-Elevation", "West-Elevation"], "Elevation-")));
        Page.Children.Add(add);
        foreach (var level in session.Drawing.Levels)
            AddRow(level.Name, level.Name, level.Elevation.ToString("0.###", CultureInfo.InvariantCulture));
        add.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
    }

    public void Edit()
    {
        editing = true;
        add.Visibility = Visibility.Visible;
        foreach (var row in rows)
        {
            row.Name.IsReadOnly = false;
            row.Height.IsReadOnly = Levels.IsView(row.Name.Text);
            row.Remove.IsEnabled = true;
        }
    }

    /// <summary>Why the levels cannot be kept as entered, or null.</summary>
    public string? Problem()
    {
        try
        {
            if (Changed() is { } entries) Levels.Define(session.Drawing.Snapshot(), entries);
            return null;
        }
        catch (InvalidOperationException exception) { return exception.Message; }
    }

    /// <summary>The levels as entered, or null when they are as they were.</summary>
    public IReadOnlyList<LevelEntry>? Changed()
    {
        var entries = rows.Select(row =>
        {
            var name = row.Name.Text.Trim().Replace(' ', '-');
            var text = row.Height.Text.Trim();
            var height = Levels.IsView(name) || text.Length == 0 ? 0 : session.ParseLength(text)
                ?? throw new InvalidOperationException($"The height of {name} is a number, such as 3000 or -2400.");
            return new LevelEntry(row.Was, name, height);
        }).ToList();
        var now = session.Drawing.Levels;
        return entries.Count == now.Count && entries.Zip(now).All(p => p.First.Was == p.Second.Name && p.First.Name == p.Second.Name
            && Math.Abs(p.First.Elevation - p.Second.Elevation) < 1e-3) ? null : entries;
    }

    private string Free(string[] usual, string prefix) =>
        usual.Concat(Enumerable.Range(1, 1000).Select(i => prefix + i))
            .First(n => rows.All(r => !r.Name.Text.Equals(n, StringComparison.OrdinalIgnoreCase)));

    private Button Adder(string text, Func<string> name)
    {
        var button = new Button { Content = text };
        button.Click += (_, _) =>
        {
            var wanted = name();
            // A floor goes a usual storey above the highest one.
            var floors = rows.Where(r => !Levels.IsView(r.Name.Text)).Select(r => Session.ParseNumber(r.Height.Text) ?? session.ParseLength(r.Height.Text) ?? 0).ToList();
            var height = floors.Count == 0 ? 0 : floors.Max() + 3 / session.Drawing.MetresPerUnit;
            AddRow(null, wanted, Levels.IsView(wanted) ? "" : height.ToString("0.###", CultureInfo.InvariantCulture));
        };
        return button;
    }

    private void AddRow(string? was, string name, string height)
    {
        var line = Columns();
        var view = Levels.IsView(name);
        var named = new TextBox { Text = name, IsReadOnly = !editing, IsSpellCheckEnabled = false, MaxLength = 24 };
        var floor = new TextBox { Text = view ? "" : height, IsReadOnly = !editing || view, IsSpellCheckEnabled = false };
        var remove = new Button { Content = "✕", IsEnabled = editing, Height = 24, Padding = new(8, 0, 8, 0) };
        AutomationProperties.SetName(named, "Level name");
        AutomationProperties.SetName(floor, $"Floor height of {name}");
        AutomationProperties.SetName(remove, $"Remove {name}");
        ToolTipService.SetToolTip(remove, "Remove");
        Put(line, named, 0);
        Put(line, floor, 1);
        Put(line, remove, 2);
        var row = new Row(was, line, named, floor, remove);
        remove.Click += (_, _) =>
        {
            rows.Remove(row);
            list.Children.Remove(line);
        };
        rows.Add(row);
        list.Children.Add(line);
    }

    private static Grid Columns()
    {
        var grid = new Grid { ColumnSpacing = 8, MinHeight = 24 };
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = new(112) });
        grid.ColumnDefinitions.Add(new() { Width = new(32) });
        return grid;
    }

    private static void Put(Grid grid, FrameworkElement element, int column)
    {
        Grid.SetColumn(element, column);
        grid.Children.Add(element);
    }
}
