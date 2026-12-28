using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using CommunityToolkit.Mvvm.ComponentModel;

namespace VoiceJibon;

public class Item
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Kind { get; set; } = "speech";
    public string Title { get; set; } = "";
    public string Script { get; set; } = "";
    public string Voice { get; set; } = "";
    public DateTime Created { get; set; } = DateTime.UtcNow;
    internal string? PrivatePath {get;init;}
    public string FileName => PrivatePath??Path.Combine(App.Root, "audio", Guid.ParseExact(Id, "N").ToString("N") + ".wav");
}
internal static class SavedReading
{
    internal static bool Intact(Library library,Item item,CancellationToken token=default)
    {
        token.ThrowIfCancellationRequested();
        if(item.PrivatePath!=null || item.Kind is not ("speech" or "cloned speech") ||
            !Guid.TryParseExact(item.Id,"N",out _) || !File.Exists(item.FileName)) return false;
        try
        {
            var key=AudioRecovery.Key(item);
            var digest=library.Preferences.AsNoTracking().Where(p=>p.Key==key).Select(p=>p.Value).SingleOrDefault();
            return Media.MatchesSpeechPcm(item.FileName,digest??"",token);
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException
            or FormatException or ArgumentException or OverflowException or NotSupportedException) {return false;}
    }
    internal static (Item? Sample,bool Skipped) Find(Library library,string voice,Func<Item,bool> available,
        CancellationToken token=default)
    {
        // Stream only this narrator's original readings. Never substitute a reference or a cloned take.
        var readings=library.Items.AsNoTracking().Where(i=>i.Kind=="speech" && i.Voice==voice)
            .OrderByDescending(i=>i.Created).ThenByDescending(i=>i.Id);
        return Available(library,readings,available,token);
    }
    internal static (Item? Sample,bool Skipped) Adjacent(Library library,Item current,bool earlier,Func<Item,bool> available,
        CancellationToken token=default)
    {
        var takes=library.Items.AsNoTracking().Where(i=>i.Kind=="speech" || i.Kind=="cloned speech");
        var candidates=earlier
            ? takes.Where(i=>i.Created<current.Created || i.Created==current.Created && string.Compare(i.Id,current.Id)<0).OrderByDescending(i=>i.Created).ThenByDescending(i=>i.Id)
            : takes.Where(i=>i.Created>current.Created || i.Created==current.Created && string.Compare(i.Id,current.Id)>0).OrderBy(i=>i.Created).ThenBy(i=>i.Id);
        return Available(library,candidates,available,token);
    }
    static (Item? Sample,bool Skipped) Available(Library library,IQueryable<Item> readings,
        Func<Item,bool> available,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        // Do not materialize whole chapters while skipping unavailable WAVs.
        // Re-read the chosen identity only, including its title and original script.
        bool skipped=false;
        foreach(var item in readings.Select(i=>new Item{Id=i.Id,Kind=i.Kind,Voice=i.Voice,Created=i.Created}))
        {
            token.ThrowIfCancellationRequested();
            if(Guid.TryParseExact(item.Id,"N",out _) && available(item))
            {
                token.ThrowIfCancellationRequested();
                var sample=library.Items.AsNoTracking().SingleOrDefault(i=>i.Id==item.Id &&
                    i.Kind==item.Kind && i.Voice==item.Voice && i.Created==item.Created);
                token.ThrowIfCancellationRequested();
                if(sample!=null) return (sample,skipped);
            }
            skipped=true;
        }
        token.ThrowIfCancellationRequested();
        return (null,skipped);
    }
}

public record Preference(string Key, string Value);
[DbContext(typeof(Library)), Migration("20261220000100_Library")]
public class Initial : Migration
{
    protected override void Up(MigrationBuilder b) => b.Sql("""
    CREATE TABLE Items (Id TEXT PRIMARY KEY, Kind TEXT NOT NULL, Title TEXT NOT NULL, Script TEXT NOT NULL, Voice TEXT NOT NULL, Created TEXT NOT NULL);
    CREATE INDEX IX_Items_Kind_Created ON Items(Kind,Created);
    CREATE TABLE Preferences (Key TEXT PRIMARY KEY, Value TEXT NOT NULL);
    """);
    protected override void Down(MigrationBuilder b) => b.Sql("DROP TABLE Items; DROP TABLE Preferences;");
}
public class Library(string? databasePath=null) : DbContext
{
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Preference> Preferences => Set<Preference>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Preference>().HasKey(p => p.Key);
        b.Entity<Item>().HasIndex(i => new { i.Kind, i.Created });
    }
    protected override void OnConfiguring(DbContextOptionsBuilder options) =>
        options.UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = databasePath ?? Path.Combine(App.Root, "library.db") }.ToString());
    internal bool ReferenceAvailable(string id) =>
        Guid.TryParseExact(id,"N",out _) && Items.AsNoTracking().SingleOrDefault(i=>i.Id==id &&
            i.Kind=="reference" && i.Voice=="Consent confirmed") is { } reference && File.Exists(reference.FileName);
    public string Get(string key, string fallback = "") => Preferences.Find(key)?.Value ?? fallback;
    public void Put(string key, string value) => PutTogether((key, value));
    public void PutTogether(params (string Key, string Value)[] changes)
    {
        foreach (var (key, value) in changes)
        {
            var p = Preferences.Find(key);
            if (p == null) Preferences.Add(new(key, value));
            else Entry(p).Property(x => x.Value).CurrentValue = value;
        }
        SaveChanges();
    }
}
public partial class Session : ObservableObject
{
    [ObservableProperty] public partial string Status { get; set; } = "Starting engine…";
    [ObservableProperty] public partial string Draft { get; set; } = "";
    [ObservableProperty] public partial string Voice { get; set; } = "en";
    [ObservableProperty] public partial double Speed { get; set; } = 1;
}

