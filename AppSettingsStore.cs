using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace zidoro;

public sealed record AppSettings(
    int FocusSeconds,
    int BreakSeconds,
    int CancelTimeSeconds,
    bool IdleReminderEnabled,
    int IdleLimitSeconds)
{
    public void Validate()
    {
        if (FocusSeconds <= 0 || BreakSeconds <= 0 || CancelTimeSeconds <= 0)
        {
            throw new InvalidDataException("Pomodoro durations must be greater than zero seconds.");
        }

        if (FocusSeconds <= BreakSeconds || FocusSeconds <= CancelTimeSeconds)
        {
            throw new InvalidDataException(
                "Focus duration must be greater than both break and cancel time.");
        }

        if (IdleLimitSeconds <= 0)
        {
            throw new InvalidDataException("Idle reminder limit must be greater than zero seconds.");
        }
    }
}

public sealed class AppSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _configPath;

    public AppSettingsStore()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            throw new InvalidOperationException("The local application data directory is unavailable.");
        }

        _configPath = Path.Combine(localAppData, "zidoro", "config.json");
    }

    public AppSettings LoadOrCreate()
    {
        string directory = Path.GetDirectoryName(_configPath)
            ?? throw new InvalidOperationException("The configuration directory is unavailable.");
        Directory.CreateDirectory(directory);

        if (!File.Exists(_configPath))
        {
            JsonObject template = CreateTemplate();
            WriteAtomically(template);
            ApplicationLogger.Information(
                "Settings config created",
                $"Created the local configuration at {_configPath}.");
        }

        JsonObject configuration = ReadConfiguration();
        bool changed = AddMissingSettings(configuration);
        AppSettings settings = ReadSettings(configuration);
        settings.Validate();

        if (changed)
        {
            WriteAtomically(configuration);
        }

        return settings;
    }

    public AppSettings Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();

        JsonObject configuration = ReadConfiguration();
        JsonObject pomodoro = GetOrCreateObject(configuration, "pomodoro");
        pomodoro["focus"] = settings.FocusSeconds;
        pomodoro["break"] = settings.BreakSeconds;
        pomodoro["cancelTime"] = settings.CancelTimeSeconds;

        JsonObject idleReminder = GetOrCreateObject(configuration, "idleReminder");
        idleReminder["enabled"] = settings.IdleReminderEnabled;
        idleReminder["limitSeconds"] = settings.IdleLimitSeconds;

        WriteAtomically(configuration);
        return settings;
    }

    private JsonObject ReadConfiguration()
    {
        try
        {
            return JsonNode.Parse(File.ReadAllText(_configPath)) as JsonObject
                ?? throw new JsonException("The configuration root must be a JSON object.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            ApplicationLogger.Error(
                "Settings config could not be read",
                $"Could not read the configuration at {_configPath}.",
                exception);
            throw;
        }
    }

    private static JsonObject CreateTemplate() =>
        new()
        {
            ["database"] = new JsonObject
            {
                ["host"] = "",
                ["port"] = 5432,
                ["database"] = "",
                ["username"] = ""
            },
            ["pomodoro"] = new JsonObject
            {
                ["focus"] = 25 * 60,
                ["break"] = 5 * 60,
                ["cancelTime"] = 5 * 60
            },
            ["idleReminder"] = new JsonObject
            {
                ["enabled"] = true,
                ["limitSeconds"] = 25 * 60 * 5
            }
        };

    private static bool AddMissingSettings(JsonObject configuration)
    {
        bool changed = false;
        JsonObject pomodoro = GetOrCreateObject(configuration, "pomodoro", ref changed);
        int focusSeconds = ReadInt(pomodoro, "focus", 25 * 60);
        if (!pomodoro.ContainsKey("focus"))
        {
            pomodoro["focus"] = focusSeconds;
            changed = true;
        }

        if (!pomodoro.ContainsKey("break"))
        {
            pomodoro["break"] = 5 * 60;
            changed = true;
        }

        if (!pomodoro.ContainsKey("cancelTime"))
        {
            pomodoro["cancelTime"] = 5 * 60;
            changed = true;
        }

        JsonObject idleReminder = GetOrCreateObject(configuration, "idleReminder", ref changed);
        if (!idleReminder.ContainsKey("enabled"))
        {
            idleReminder["enabled"] = true;
            changed = true;
        }

        if (!idleReminder.ContainsKey("limitSeconds"))
        {
            idleReminder["limitSeconds"] = checked(focusSeconds * 5);
            changed = true;
        }

        return changed;
    }

    private static AppSettings ReadSettings(JsonObject configuration)
    {
        JsonObject pomodoro = GetRequiredObject(configuration, "pomodoro");
        JsonObject idleReminder = GetRequiredObject(configuration, "idleReminder");

        bool enabled = idleReminder["enabled"]?.GetValue<bool>()
            ?? throw new InvalidDataException("idleReminder.enabled must be a boolean.");

        return new AppSettings(
            ReadInt(pomodoro, "focus", null),
            ReadInt(pomodoro, "break", null),
            ReadInt(pomodoro, "cancelTime", null),
            enabled,
            ReadInt(idleReminder, "limitSeconds", null));
    }

    private static int ReadInt(JsonObject source, string propertyName, int? defaultValue)
    {
        JsonNode? value = source[propertyName];
        if (value is null && defaultValue.HasValue)
        {
            return defaultValue.Value;
        }

        try
        {
            return value?.GetValue<int>()
                ?? throw new InvalidDataException($"Configuration value '{propertyName}' is required.");
        }
        catch (InvalidOperationException exception)
        {
            throw new InvalidDataException(
                $"Configuration value '{propertyName}' must be an integer number of seconds.",
                exception);
        }
        catch (FormatException exception)
        {
            throw new InvalidDataException(
                $"Configuration value '{propertyName}' must be an integer number of seconds.",
                exception);
        }
    }

    private static JsonObject GetRequiredObject(JsonObject source, string propertyName) =>
        source[propertyName] as JsonObject
        ?? throw new InvalidDataException($"Configuration object '{propertyName}' is required.");

    private static JsonObject GetOrCreateObject(JsonObject source, string propertyName) =>
        source[propertyName] as JsonObject
        ?? AddObject(source, propertyName);

    private static JsonObject AddObject(JsonObject source, string propertyName)
    {
        if (source.ContainsKey(propertyName))
        {
            throw new InvalidDataException($"Configuration value '{propertyName}' must be an object.");
        }

        var created = new JsonObject();
        source[propertyName] = created;
        return created;
    }

    private static JsonObject GetOrCreateObject(
        JsonObject source,
        string propertyName,
        ref bool changed)
    {
        if (source[propertyName] is JsonObject value)
        {
            return value;
        }

        if (source.ContainsKey(propertyName))
        {
            throw new InvalidDataException($"Configuration value '{propertyName}' must be an object.");
        }

        var created = new JsonObject();
        source[propertyName] = created;
        changed = true;
        return created;
    }

    private void WriteAtomically(JsonObject configuration)
    {
        string directory = Path.GetDirectoryName(_configPath)
            ?? throw new InvalidOperationException("The configuration directory is unavailable.");
        string temporaryPath = Path.Combine(directory, $"config-{Guid.NewGuid():N}.tmp");

        try
        {
            File.WriteAllText(temporaryPath, configuration.ToJsonString(JsonOptions));
            File.Move(temporaryPath, _configPath, overwrite: true);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException)
        {
            ApplicationLogger.Error(
                "Settings config could not be saved",
                $"Could not write the configuration at {_configPath}.",
                exception);
            throw;
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

}
