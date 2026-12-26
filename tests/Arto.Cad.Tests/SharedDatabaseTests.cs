using Xunit;

namespace Arto.Cad.Tests;

public class SharedDatabaseTests
{
    private static Dictionary<string, string> Read(string file)
    {
        using var db = SharedDatabase.Connect(file);
        using var transaction = db.BeginTransaction();
        return SharedDatabase.Read(db, transaction);
    }

    private static void Put(string file, string id, string? payload)
    {
        using var db = SharedDatabase.Connect(file);
        using var transaction = db.BeginTransaction();
        SharedDatabase.Put(db, transaction, id, payload);
        transaction.Commit();
    }

    [Fact]
    public void A_drawing_and_its_database_take_each_others_changes()
    {
        var folder = Directory.CreateTempSubdirectory("arto-db-").FullName;
        try
        {
            var file = Path.Combine(folder, "House.artodb");
            SharedDatabase.Create(file);
            var s = new Session(Drawing.New());
            Assert.True(s.Script(["STANDARDS Door D7 Sliding 1650 2250", "SPEC FL1 Tile", "RECTANG 0,0 4000,3000"]).Ok);
            Assert.True(s.Script([$"TAKEOFF Area Flooring  #{s.Drawing.Entities[0].Id}"]).Ok);
            var sync = new SharedSync(file);
            bool Sync() => sync.Sync(s.Drawing, "plan.dxf", s.Change);

            Assert.False(Sync());
            var rows = Read(file);
            Assert.Contains("type/door/D7", rows.Keys);
            Assert.Contains("spec/FL1", rows.Keys);
            Assert.Contains("\"quantity\":12", rows.Single(r => r.Key.StartsWith("takeoff/", StringComparison.Ordinal)).Value);
            var revision = SharedDatabase.Revision(file);
            Assert.False(Sync());
            Assert.Equal(revision, SharedDatabase.Revision(file));

            // The other application changes a client and a type and takes a specification away.
            Put(file, "project/client.name", "\"A client\"");
            Put(file, "type/door/D7", """{"code":"D7","kind":"Sliding","width":1800,"height":2250,"sill":0,"spec":""}""");
            Put(file, "spec/FL1", null);
            Assert.True(Sync());
            Assert.Equal("A client", Project.Get(s.Drawing, "client.name"));
            Assert.Equal(1800, Standards.Find(s.Drawing, Standards.Door, "D7")!.Width);
            Assert.Null(Specifications.Find(s.Drawing, "FL1"));

            // And the drawing's own change goes out.
            Assert.True(s.Script(["SPEC WL1 Paint"]).Ok);
            Assert.False(Sync());
            Assert.Contains("spec/WL1", Read(file).Keys);
        }
        finally { Directory.Delete(folder, true); }
    }
}
