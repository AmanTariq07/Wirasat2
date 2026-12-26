using System.Text.Json;
using System.Text.Json.Serialization;

namespace Wirasat.Core.Persistence;

public interface ICaseRepository
{
    void Save(InheritanceCase inheritanceCase, string path);
    InheritanceCase Load(string path);
}

/// <summary>Stores cases as readable JSON files.</summary>
public sealed class JsonCaseRepository : ICaseRepository
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public void Save(InheritanceCase inheritanceCase, string path)
    {
        try
        {
            File.WriteAllText(path, JsonSerializer.Serialize(inheritanceCase, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new CaseFileException($"Could not save '{path}': {ex.Message}", ex);
        }
    }

    public InheritanceCase Load(string path)
    {
        InheritanceCase? loaded;
        try
        {
            loaded = JsonSerializer.Deserialize<InheritanceCase>(File.ReadAllText(path), Options);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new CaseFileException($"Could not read '{Path.GetFileName(path)}': {ex.Message}", ex);
        }

        if (loaded?.Family is null || loaded.Estate is null)
            throw new CaseFileException($"'{Path.GetFileName(path)}' is not a complete case file.",
                new InvalidDataException());

        loaded.Family.Validate();
        loaded.Estate.Validate();
        return loaded;
    }

    /// <summary>Loads every case in a folder, in file-name order.</summary>
    public IReadOnlyList<InheritanceCase> LoadFolder(string folder)
    {
        if (!Directory.Exists(folder)) return Array.Empty<InheritanceCase>();
        return Directory.GetFiles(folder, "*.json").OrderBy(p => p, StringComparer.Ordinal).Select(Load).ToList();
    }
}
