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
        void Item(MenuBarItem menu, string text, Action run, string keys = "", string icon = "")
        {
            var item = new MenuFlyoutItem { Text = text, KeyboardAcceleratorTextOverride = keys };
            if (icon.Length > 0) item.Icon = Icons.Get(icon);
            item.Click += (_, _) =>
            {
                run();
                input.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
            };
            menu.Items.Add(item);
        }
        void Command(params string[] words) => Run(words);

        var file = Add("File");
        Item(file, "New", () => Command("NEW"), "Ctrl+N", icon: "document--add");
        Item(file, "Open…", () => Command("OPEN"), "Ctrl+O", icon: "folder--open");
        Item(file, "Import DWG, DXF or PDF…", () => Command("IMPORT"), icon: "upload");
        Item(file, "Attach drawing underneath…", () => Command("XREF", "Attach"), "XR", icon: "upload");
        file.Items.Add(new MenuFlyoutSeparator());
        Item(file, "Save", () => Command("SAVE"), "Ctrl+S", icon: "save");
        Item(file, "Save as…", () => Command("SAVEAS"), "Ctrl+Shift+S", icon: "save");
        file.Items.Add(new MenuFlyoutSeparator());
        Item(file, "Drawings of this project…", () => Command("DRAWING", "List"), "DRG", icon: "folder--open");
        Item(file, "Split into floor and discipline files…", () => Command("DRAWING", "Split"), icon: "floorplan");
        Item(file, "Project details…", () => Command("PROJECT"), "PJ", icon: "floorplan");
        Item(file, "Project standards…", () => Command("STANDARDS"), "STD", icon: "list");
        Item(file, "Specifications…", () => Command("SPECLIST"), icon: "list");
        var schedules = new MenuFlyoutSubItem { Text = "Schedules" };
        foreach (var name in Schedules.Names)
        {
            var entry = new MenuFlyoutItem { Text = (name == "FinishQuantities" ? "Finish quantities" : name) + "…" };
            entry.Click += (_, _) => Command("SCHEDULE", name);
            schedules.Items.Add(entry);
        }
        schedules.Items.Add(new MenuFlyoutSeparator());
        foreach (var (text, word) in new[] { ("Bring placed tables up to date", "Update"), ("Export all to Excel…", "Export") })
        {
            var entry = new MenuFlyoutItem { Text = text };
            entry.Click += (_, _) => Command("SCHEDULE", word);
            schedules.Items.Add(entry);
        }
        file.Items.Add(schedules);
        Item(file, "Sync with ARTO (live)", () => Command("SYNC"), icon: "link");
        Item(file, "Version history…", () => Command("VERSION"), "VER", icon: "list");
        file.Items.Add(new MenuFlyoutSeparator());
        Item(file, "Plot to PDF…", () => Command("PLOT"), "Ctrl+P", icon: "document--pdf");
        Item(file, "Save a permit copy…", () => Command("PERMIT"), icon: "document--pdf");
        Item(file, "Title block designer…", () => Command("TITLEBLOCK"), "TB", icon: "settings");
        file.Items.Add(new MenuFlyoutSeparator());
        Item(file, "Exit", Close, icon: "logout");

        var edit = Add("Edit");
        Item(edit, "Undo", () => Command("UNDO"), "Ctrl+Z");
        Item(edit, "Redo", () => Command("REDO"), "Ctrl+Y");
        edit.Items.Add(new MenuFlyoutSeparator());
        Item(edit, "Cut", () => EditCommand("CUTCLIP"), "Ctrl+X");
        Item(edit, "Copy", () => EditCommand("COPYCLIP"), "Ctrl+C");
        Item(edit, "Paste", () => EditCommand("PASTECLIP"), "Ctrl+V");
        Item(edit, "Paste to original coordinates", () => EditCommand("PASTEORIG"));
        Item(edit, "Erase", () => EditCommand("ERASE"), "Del");
        edit.Items.Add(new MenuFlyoutSeparator());
        Item(edit, "Select all", session.SelectAll, "Ctrl+A");

        var tools = Add("Tools");
        Item(tools, "Staircase…", () => Command("STAIR"), "ST", icon: "stair");
        Item(tools, "Lift…", () => Command("LIFT"), icon: "column");
        Item(tools, "Escalator…", () => Command("ESCALATOR"), icon: "stair");
        Item(tools, "Balustrade…", () => Command("BALUSTRADE"), icon: "beam");
        Item(tools, "Change a staircase, lift, escalator or balustrade", () => Command("STAIREDIT"), "SE", icon: "settings");
        tools.Items.Add(new MenuFlyoutSeparator());
        Item(tools, "Number objects", () => Command("AUTONUMBER"), "NUM", icon: "list");
        Item(tools, "Copy with numbers going up", () => Command("NUMBERCOPY"), icon: "list");
        Item(tools, "Grid from columns", () => Command("GRID", "Columns"), icon: "grid");
        Item(tools, "Add a grid line", () => Command("GRID", "Add"), icon: "grid");
        Item(tools, "Remove a grid line", () => Command("GRID", "Remove"), icon: "grid");
        Item(tools, "Plain grid of lines", () => Command("LINEGRID"), icon: "grid");
        tools.Items.Add(new MenuFlyoutSeparator());
        Item(tools, "Walls from centre lines", () => Command("LINEWALLS"), "LW", icon: "wall");
        Item(tools, "Change doors and windows together", () => Command("OPENINGEDIT"), "OE", icon: "door");
        foreach (var (text, icon, command, words) in new (string, string, string, (string, string)[])[]
        {
            ("Dimension", "annotation", "AUTODIM", [("Outside of the building", "All"), ("Rooms", "ROoms"), ("Walls", "Walls"), ("Grid", "Grid"), ("Columns", "Columns"), ("Remove these dimensions", "CLear")]),
            ("Electrical", "electrical", "ELECTRICAL", [("Number new points", "Number"), ("Number all again", "All"), ("Check the wiring", "Check"), ("Say what a symbol is", "Kind"), ("Loads and settings", "Set"), ("Take the numbers off", "Clear")])
        })
        {
            var sub = new MenuFlyoutSubItem { Text = text, Icon = Icons.Get(icon) };
            foreach (var (label, word) in words)
            {
                var entry = new MenuFlyoutItem { Text = label };
                entry.Click += (_, _) => Command(command, word);
                sub.Items.Add(entry);
            }
            tools.Items.Add(sub);
        }
        tools.Items.Add(new MenuFlyoutSeparator());
        Item(tools, "Line up text", () => Command("TEXTALIGN"), "TA", icon: "annotation");
        Item(tools, "Push overlapping text apart", () => Command("TEXTSPREAD"), "TS", icon: "annotation");
        Item(tools, "Fit text to its room", () => Command("TEXTFIT"), "TF", icon: "annotation");
        Item(tools, "Areas with a table", () => Command("AREATABLE"), "AT", icon: "tiles");

        var view = Add("View");
        Item(view, "Zoom extents", () => canvas.Zoom("Extents"), "Z E", icon: "view");
        Item(view, "Object snap settings…", () => Command("OSNAP"), icon: "snap");
        Item(view, "Command history", () => { expanded = !expanded; Refresh(); }, "F2", icon: "list");
        Item(view, "Attach text or images for the AI…", () => Command("ATTACH"), icon: "attachment");
        Item(view, "AI agent…", () => Command("AGENT"), icon: "settings");
        Item(view, "All commands", () => Command("HELP"), icon: "help");
        return bar;
    }
}
