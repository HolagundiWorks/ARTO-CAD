using Microsoft.UI.Xaml.Controls;

namespace Arto.Cad;

internal sealed partial class MainWindow
{
    private MenuBar Menu()
    {
        var bar = new MenuBar();
        MenuBarItem Add(string title)
        {
            var item = new MenuBarItem { Title = title };
            bar.Items.Add(item);
            return item;
        }
        void Item(MenuBarItem menu, string text, Action run, string keys = "")
        {
            var item = new MenuFlyoutItem { Text = text, KeyboardAcceleratorTextOverride = keys };
            item.Click += (_, _) =>
            {
                run();
                input.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
            };
            menu.Items.Add(item);
        }
        // A menu starts its command afresh, ending whatever was running.
        void Command(params string[] words)
        {
            session.Cancel();
            foreach (var word in words) session.Submit(word);
        }

        var file = Add("File");
        Item(file, "New", () => Command("NEW"), "Ctrl+N");
        Item(file, "Open…", () => Command("OPEN"), "Ctrl+O");
        Item(file, "Import DWG or DXF…", () => Command("IMPORT"));
        file.Items.Add(new MenuFlyoutSeparator());
        Item(file, "Save", () => Command("SAVE"), "Ctrl+S");
        Item(file, "Save as…", () => Command("SAVEAS"), "Ctrl+Shift+S");
        file.Items.Add(new MenuFlyoutSeparator());
        Item(file, "Plot to PDF…", () => Command("PLOT"), "Ctrl+P");
        Item(file, "Export takeoff CSV…", () => Command("TAKEOFF", "Export"));
        file.Items.Add(new MenuFlyoutSeparator());
        Item(file, "Exit", Close);

        var layers = Add("Layers");
        Item(layers, "Layer panel", () => layerPanel.Toggle(), "LA");
        Item(layers, "Isolate layers of objects", () => Command("LAYISO"));
        Item(layers, "Restore isolated layers", () => Command("LAYUNISO"));
        Item(layers, "Turn all layers on", () => Command("LAYON"));
        Item(layers, "Map to standard layers…", () => Command("LAYMAP", "Suggest"));

        var build = Add("Architecture");
        Item(build, "Wall", () => Command("WALL"), "WA");
        Item(build, "Door", () => Command("DOOR"), "DR");
        Item(build, "Window", () => Command("WINDOW"), "WIN");
        Item(build, "Stair", () => Command("STAIR"), "ST");
        Item(build, "Levels…", () => Command("LEVEL"), "LVL");
        Item(build, "Level mark", () => Command("LEVELMARK"), "LM");
        Item(build, "Column grid", () => Command("GRID"), "GR");
        Item(build, "Column", () => Command("COLUMN"), "COL");

        var symbols = Add("Library");
        foreach (var group in Arto.Cad.Library.Names.GroupBy(Arto.Cad.Library.Group))
        {
            var sub = new MenuFlyoutSubItem { Text = Arto.Cad.Library.Groups[group.Key].Title };
            foreach (var name in group)
            {
                var item = new MenuFlyoutItem { Text = name[(name.IndexOf('-') + 1)..] };
                item.Click += (_, _) =>
                {
                    Command("LIBRARY", name);
                    input.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
                };
                sub.Items.Add(item);
            }
            symbols.Items.Add(sub);
        }

        var hatch = Add("Hatch");
        string[] names = ["Diagonal (ANSI31)", "Cross (ANSI37)", "Tiles or grid", "Brickwork", "Sand", "Concrete", "Solid"];
        foreach (var (pattern, name) in HatchEntity.Patterns.Zip(names))
            Item(hatch, name, () => Command("HATCH", pattern));

        var view = Add("View");
        Item(view, "Zoom extents", () => canvas.Zoom("Extents"), "Z E");
        Item(view, "Object snap settings…", () => Command("OSNAP"));
        Item(view, "Command history", () => { expanded = !expanded; Refresh(); }, "F2");
        Item(view, "AI agent…", () => Command("AGENT"));
        Item(view, "All commands", () => Command("HELP"));
        return bar;
    }
}
