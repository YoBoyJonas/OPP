using System.Text.Json;

namespace CastleEscape;

public static class ContentLoader
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public static readonly string DefaultDirectory = Path.Combine(AppContext.BaseDirectory, "Content");

    public static ContentData ReadDirectory(string directory)
    {
        return new ContentData
        {
            Characters = Read<List<Character>>(directory, "characters.json"),
            Consumables = Read<List<Consumable>>(directory, "consumables.json"),
            Combos = Read<List<PowerCombo>>(directory, "combos.json"),
            Zombies = Read<List<ZombieDefinition>>(directory, "zombies.json"),
            Levels = Read<List<Level>>(directory, "levels.json")
        };
    }

    // the rows of a map in Content/presets
    public static string[] ReadPreset(string name)
    {
        // the name comes from a client, so only files that are in the folder can be opened
        var file = Directory.GetFiles(Path.Combine(DefaultDirectory, "presets"), "*.txt")
            .FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == name);
        if (file == null) throw new InvalidOperationException("No preset " + name);
        return File.ReadAllLines(file).Where(row => row.Length > 0).ToArray();
    }

    private static T Read<T>(string directory, string fileName)
    {
        return JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(directory, fileName)), JsonOptions);
    }
}

// SINGLETON
public class ContentCatalog
{
    private static ContentCatalog _instance;
    private static readonly object _lock = new();

    public static ContentCatalog Instance
    {
        get
        {
            lock (_lock) // thread-safe: two threads can not create two catalogs
            {
                if (_instance == null)
                    _instance = new ContentCatalog(ContentLoader.ReadDirectory(ContentLoader.DefaultDirectory));
                return _instance;
            }
        }
    }

    public ContentData Data { get; }

    private ContentCatalog(ContentData data)
    {
        Data = data;
    }

    public Character FindCharacter(string id) => Data.Characters.FirstOrDefault(c => c.Id == id);

    public Character GetCharacter(string id) => FindCharacter(id) ?? throw new InvalidOperationException("No character " + id);

    public Consumable GetConsumable(string id) => Data.Consumables.First(c => c.Id == id);

    public ZombieDefinition GetZombie(string id) => Data.Zombies.First(z => z.Id == id);

    public Level GetLevel(int index) => Data.Levels.First(l => l.Index == index);
}
