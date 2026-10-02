using System.Text.Json;

namespace UiAutomationFramework.Framework;

/// <summary>
/// Reads a JSON file from the Resources folder next to the test assembly.
/// Nested values use dot notation, e.g. GetValue&lt;string&gt;("validUser.username").
/// File names are case-sensitive on Linux/macOS, so use the exact name ("Config.json").
/// </summary>
public class JsonSettingsFile
{
    private readonly JsonElement root;

    public JsonSettingsFile(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Resources", fileName);
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        root = document.RootElement.Clone();
    }

    public T GetValue<T>(string path)
    {
        var element = root;
        foreach (var part in path.Split('.'))
        {
            element = element.GetProperty(part);
        }

        return element.Deserialize<T>()!;
    }
}
