using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Arto.Cad;

/// <summary>One takeoff item worked from the objects marked with it, so it follows the drawing as it changes.</summary>
public sealed record TakeoffRow(string Item, string Unit, decimal Quantity, int Objects, string Inputs, string Layers, string Geometry);

public static class Takeoff
{
    public static IReadOnlyList<TakeoffRow> Rows(Drawing drawing) => drawing.Entities
        .SelectMany(e => e.Tags.Select(t => (Entity: e, Tag: t)))
        .GroupBy(x => x.Tag.Item, StringComparer.OrdinalIgnoreCase)
        .Select(group => Row(drawing, group.Key, group.ToList()))
        .OrderBy(row => row.Item, StringComparer.OrdinalIgnoreCase).ToList();

    private static TakeoffRow Row(Drawing drawing, string item, List<(Entity Entity, TakeTag Tag)> marked)
    {
        var metres = drawing.MetresPerUnit;
        decimal total = 0;
        var dimensions = new HashSet<int>();
        var inputs = new List<string>();
        var geometry = new StringBuilder();
        foreach (var (entity, tag) in marked)
        {
            var (measured, dimension) = Measure(drawing, entity, tag.Mode);
            var value = measured * Math.Pow(metres, dimension);
            foreach (var factor in tag.Factors) value *= factor * metres;
            dimensions.Add(dimension + tag.Factors.Count);
            total += (decimal)Math.Round(value, 6) * (tag.Deduct ? -1 : 1);
            var sizes = string.Join(" x ", tag.Factors.Select(f => (f * metres).ToString("0.###", CultureInfo.InvariantCulture) + " m"));
            var input = $"{tag.Mode}{(sizes.Length > 0 ? " x " + sizes : "")}{(tag.Deduct ? " (deduct)" : "")}";
            if (!inputs.Contains(input)) inputs.Add(input);
            foreach (var p in Geo.Flatten(entity.Curves(drawing)))
                geometry.Append(CultureInfo.InvariantCulture, $"{p.X:0.####},{p.Y:0.####};");
            geometry.Append('|');
        }
        var unit = dimensions.Count != 1 ? "mixed" : dimensions.Single() switch { 0 => "nr", 1 => "m", 2 => "m2", 3 => "m3", _ => "mixed" };
        return new(item, unit, total, marked.Count, string.Join("; ", inputs),
            string.Join(", ", marked.Select(m => m.Entity.Layer).Distinct().Order()), Hash(geometry.ToString()));
    }

    /// <summary>The raw length, area or count of one object in drawing units, and its dimension.</summary>
    public static (double Value, int Dimension) Measure(Drawing drawing, Entity entity, string mode)
    {
        if (mode == "Count") return (1, 0);
        if (mode == "Length")
        {
            if (entity is WallEntity run) return (run.Length, 1);
            if (entity is RoomEntity around) return (around.Perimeter, 1);
            if (entity is ElementEntity line) return (line.Length, 1);
            if (entity is IAnnotation or HatchEntity or TextEntity or InsertEntity)
                throw new ArgumentException("Length takes lines, polylines, arcs and circles.");
            return (entity.Curves(drawing).Sum(c => c.Length), 1);
        }
        if (entity is EllipseEntity { Full: true } ellipse) return (ellipse.Area, 2);
        if (entity is RoomEntity room) return (room.Area, 2);
        if (entity is ElementEntity { Area: > 0 } part) return (part.Area, 2);
        if (entity is WallEntity wall) return (wall.Length * wall.Thickness, 2);
        if (entity is HatchEntity hatch)
            return (Geo.Area(hatch.Curves(drawing).ToList()), 2);
        if (Edit.PathOf(entity, drawing) is not (var curves, true))
            throw new ArgumentException("Area takes closed polylines, circles and hatches.");
        return (Geo.Area(curves), 2);
    }

    /// <summary>Marks objects with an item, replacing any mark of that item they had.</summary>
    public static int Mark(Drawing drawing, IEnumerable<int> ids, TakeTag tag)
    {
        var entities = ids.Select(drawing.Find).OfType<Entity>().ToList();
        // Every object is checked before any is marked.
        foreach (var entity in entities) Measure(drawing, entity, tag.Mode);
        var units = Rows(drawing).FirstOrDefault(r => r.Item.Equals(tag.Item, StringComparison.OrdinalIgnoreCase))?.Unit;
        var dimension = tag.Factors.Count + tag.Mode switch { "Length" => 1, "Area" => 2, _ => 0 };
        var unit = dimension switch { 0 => "nr", 1 => "m", 2 => "m2", 3 => "m3", _ => throw new ArgumentException("Too many sizes.") };
        if (units is not null && units != unit)
            throw new ArgumentException($"Item {tag.Item} is in {units}; this would add {unit}. Use another item name.");
        foreach (var entity in entities)
            drawing.Replace(entity with
            {
                Tags = [.. entity.Tags.Where(t => !t.Item.Equals(tag.Item, StringComparison.OrdinalIgnoreCase)), tag]
            });
        return entities.Count;
    }

    public static int Remove(Drawing drawing, string item)
    {
        var count = 0;
        foreach (var entity in drawing.Entities.ToArray())
        {
            var kept = entity.Tags.Where(t => !t.Item.Equals(item, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (kept.Length == entity.Tags.Count) continue;
            drawing.Replace(entity with { Tags = kept });
            count++;
        }
        return count;
    }

    /// <summary>The CSV that ARTO reviews and imports, the same columns the ARTO CAD Kit writes.</summary>
    public static (string Csv, int Rows, IReadOnlyList<string> Left) Csv(Drawing drawing, string drawingName)
    {
        var id = new Guid(SHA256.HashData(Encoding.UTF8.GetBytes("artocad:" + drawingName.ToUpperInvariant())).AsSpan(0, 16));
        var csv = new StringBuilder("drawing_id,mark,floor,work,type,unit,quantity,source,geometry_sha256,parent,inputs,basis\r\n");
        var left = new List<string>();
        var written = 0;
        foreach (var row in Rows(drawing))
        {
            var quantity = Math.Round(row.Quantity, row.Unit == "nr" ? 0 : 4);
            if (row.Unit == "mixed" || quantity <= 0) { left.Add(row.Item); continue; }
            string[] fields = [id.ToString("D"), row.Item, "", row.Item, "ARTO CAD takeoff", row.Unit,
                quantity.ToString(CultureInfo.InvariantCulture), $"{drawingName} · {row.Objects} objects on {row.Layers}",
                row.Geometry, "", row.Inputs, $"Drawing units {drawing.Units}; net of deductions"];
            csv.AppendJoin(',', fields.Select(Quote)).Append("\r\n");
            written++;
        }
        return (csv.ToString(), written, left);
    }

    private static string Quote(string value)
    {
        // A leading = + - @ would run as a formula if the file were opened in a spreadsheet.
        if (value.Length > 0 && value[0] is '=' or '+' or '-' or '@') value = "'" + value;
        return value.IndexOfAny([',', '"', '\r', '\n']) < 0 ? value : $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}

public static partial class Commands
{
    private static IEnumerable<Prompt> TakeoffCommand(Session s)
    {
        var option = new Prompt(Ask.Word, "Takeoff <List>", "Length", "Area", "Count", "List", "Remove", "Export");
        yield return option;
        var choice = option.Entered ? "List" : option.Keyword;
        if (choice == "List")
        {
            var rows = Takeoff.Rows(s.Drawing);
            if (rows.Count == 0) s.Say("No takeoff yet. Use TAKEOFF Length, Area or Count.");
            foreach (var row in rows) s.Say($"{row.Item}: {row.Quantity:0.00} {row.Unit}  ({row.Objects} objects; {row.Inputs})");
            s.Request("HISTORY", "show");
            yield break;
        }
        if (choice == "Export") { s.Request("EXPORT", ""); yield break; }
        var name = new Prompt(Ask.Text, "Item name");
        yield return name;
        if (name.Entered) yield break;
        var item = name.Text.Trim();
        if (item.Length is 0 or > 80 || item.Any(c => char.IsControl(c) || c is '|' or ';'))
            throw new ArgumentException("Use an item name of up to 80 characters, without | or ;.");
        if (choice == "Remove") { s.Say($"{Takeoff.Remove(s.Drawing, item)} marks removed"); yield break; }
        var factors = new List<double>();
        var deduct = false;
        // Length can become an area (height) then a volume (thickness); area can become a volume (depth).
        string[] sizes = choice switch { "Length" => ["Height", "Thickness"], "Area" => ["Depth"], _ => [] };
        foreach (var size in sizes)
        {
            Prompt value;
            while (true)
            {
                value = new Prompt(Ask.Distance, $"{size} in {s.Drawing.Units} (Enter to skip)", deduct ? [] : ["Deduct"]);
                yield return value;
                if (value.Keyword != "Deduct") break;
                deduct = true;
            }
            if (value.Entered) break;
            if (value.Value <= 0) throw new ArgumentException("Sizes must be greater than zero.");
            factors.Add(value.Value);
        }
        var objects = new Prompt(Ask.Objects, deduct ? "Select objects to deduct" : "Select objects");
        yield return objects;
        var count = Takeoff.Mark(s.Drawing, objects.Ids, new(item, choice, factors, deduct));
        var total = Takeoff.Rows(s.Drawing).FirstOrDefault(r => r.Item.Equals(item, StringComparison.OrdinalIgnoreCase));
        if (total is not null) s.Say($"{count} marked. {total.Item}: {total.Quantity:0.00} {total.Unit}");
    }
}
