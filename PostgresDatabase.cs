using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Npgsql;
using NpgsqlTypes;
using Serilog;

namespace zidoro;

public sealed class PostgresDatabase
{
    private const string CredentialTarget = "zidoro/postgresql";
    private const string CreateSessionsTableSql = """
        CREATE TABLE IF NOT EXISTS public.sessions (
            id uuid PRIMARY KEY,
            tanggal date NOT NULL,
            mulai time without time zone NOT NULL,
            selesai time without time zone NOT NULL,
            durasi_fokus_detik integer NOT NULL,
            status text NOT NULL,
            project text NOT NULL,
            tasks text[] NOT NULL
        );
        """;
    private const string InsertSessionSql = """
        INSERT INTO public.sessions (
            id,
            tanggal,
            mulai,
            selesai,
            durasi_fokus_detik,
            status,
            project,
            tasks
        )
        VALUES (
            @id,
            @tanggal,
            @mulai,
            @selesai,
            @durasi_fokus_detik,
            @status,
            @project,
            @tasks
        );
        """;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true
    };

    public PomodoroOptions TimerSettings { get; private set; } = new();
    public bool TimerSettingsLoaded { get; private set; }

    public async Task<bool> InitializeAsync()
    {
        bool initialized = await ExecuteWithConnectionAsync(async connection =>
        {
            await using var command = new NpgsqlCommand(CreateSessionsTableSql, connection);
            await command.ExecuteNonQueryAsync();
        });

        if (initialized)
        {
            Log.Information("PostgreSQL connection established and sessions table verified");
        }

        return initialized;
    }

    public async Task<bool> SaveSessionAsync(SessionEndedEventArgs session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!session.ShouldPersist)
        {
            return false;
        }

        bool saved = await ExecuteWithConnectionAsync(connection => InsertSessionAsync(connection, session));
        if (saved)
        {
            Log.Information(
                "Session saved to PostgreSQL with ID {SessionId}, status {SessionStatus}, focus duration {FocusDuration}, project {ProjectName}, and task count {TaskCount}",
                session.Id,
                session.StatusText,
                session.FocusDurationText,
                session.ProjectName,
                session.Tasks.Count);
        }

        return saved;
    }

    private static async Task InsertSessionAsync(
        NpgsqlConnection connection,
        SessionEndedEventArgs session)
    {
        DateTime startedAt = session.StartedAt.DateTime;
        DateTime focusEndedAt = session.FocusEndedAt.DateTime;

        await using var command = new NpgsqlCommand(InsertSessionSql, connection);
        command.Parameters.Add("id", NpgsqlDbType.Uuid).Value = session.Id;
        command.Parameters.Add("tanggal", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(startedAt);
        command.Parameters.Add("mulai", NpgsqlDbType.Time).Value = TimeOnly.FromDateTime(startedAt);
        command.Parameters.Add("selesai", NpgsqlDbType.Time).Value = TimeOnly.FromDateTime(focusEndedAt);
        command.Parameters.Add("durasi_fokus_detik", NpgsqlDbType.Integer).Value =
            session.FocusDurationSeconds;
        command.Parameters.Add("status", NpgsqlDbType.Text).Value = session.StatusText;
        command.Parameters.Add("project", NpgsqlDbType.Text).Value = session.ProjectName;
        command.Parameters.Add("tasks", NpgsqlDbType.Array | NpgsqlDbType.Text).Value =
            session.Tasks.ToArray();

        await command.ExecuteNonQueryAsync();
    }

    private async Task<bool> ExecuteWithConnectionAsync(
        Func<NpgsqlConnection, Task> databaseOperation)
    {
        string? password = null;

        try
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localAppData))
            {
                throw new InvalidOperationException("The local application data directory is unavailable.");
            }

            string configPath = Path.Combine(localAppData, "zidoro", "config.json");
            await CreateConfigTemplateIfMissingAsync(configPath);
            AppConfiguration configuration = await ReadConfigurationAsync(configPath);
            PomodoroOptions timerSettings = configuration.Pomodoro
                ?? throw new InvalidDataException("The required 'pomodoro' object is missing from config.json.");
            timerSettings.Validate();
            TimerSettings = timerSettings;
            TimerSettingsLoaded = true;

            DatabaseSettings databaseSettings = configuration.Database
                ?? throw new InvalidDataException("The required 'database' object is missing from config.json.");
            databaseSettings.Validate();

            password = WindowsCredentialStore.ReadPassword(CredentialTarget);
            if (string.IsNullOrEmpty(password))
            {
                throw new InvalidOperationException(
                    $"The Windows Credential Manager entry '{CredentialTarget}' has no password.");
            }

            var connectionString = new NpgsqlConnectionStringBuilder
            {
                Host = databaseSettings.Host,
                Port = databaseSettings.Port,
                Database = databaseSettings.Name,
                Username = databaseSettings.Username,
                Password = password,
                Timeout = 5,
                CommandTimeout = 5
            };

            await using var connection = new NpgsqlConnection(connectionString.ConnectionString);
            await connection.OpenAsync();
            await databaseOperation(connection);
            return true;
        }
        catch (Exception exception)
        {
            string errorMessage = exception.Message;
            if (!string.IsNullOrEmpty(password))
            {
                errorMessage = errorMessage.Replace(password, "[REDACTED]", StringComparison.Ordinal);
            }

            Log.Error(
                "PostgreSQL operation failed with {ExceptionType}: {ErrorMessage}{NewLine}{StackTrace}",
                exception.GetType().Name,
                errorMessage,
                Environment.NewLine,
                exception.StackTrace ?? "(stack trace unavailable)");
            return false;
        }
    }

    private static async Task CreateConfigTemplateIfMissingAsync(string configPath)
    {
        string configDirectory = Path.GetDirectoryName(configPath)
            ?? throw new InvalidOperationException("The database configuration directory is unavailable.");
        Directory.CreateDirectory(configDirectory);

        FileStream configFile;
        try
        {
            configFile = new FileStream(
                configPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);
        }
        catch (IOException) when (File.Exists(configPath))
        {
            return;
        }

        await using (configFile)
        {
            await JsonSerializer.SerializeAsync(
                configFile,
                new AppConfiguration
                {
                    Database = new DatabaseSettings(),
                    Pomodoro = new PomodoroOptions()
                },
                JsonOptions);
        }

        Log.Information("Database configuration template created at {ConfigPath}", configPath);
    }

    private static async Task<AppConfiguration> ReadConfigurationAsync(string configPath)
    {
        string json = await File.ReadAllTextAsync(configPath);
        using JsonDocument document = JsonDocument.Parse(json);
        if (!IsLegacyConfiguration(document.RootElement))
        {
            return JsonSerializer.Deserialize<AppConfiguration>(json, JsonOptions)
                ?? throw new JsonException("The database configuration file is empty.");
        }

        LegacyDatabaseSettings legacyDatabase = JsonSerializer.Deserialize<LegacyDatabaseSettings>(
            json,
            JsonOptions)
            ?? throw new JsonException("The legacy database configuration file is empty.");

        var migratedConfiguration = new AppConfiguration
        {
            Database = new DatabaseSettings
            {
                Host = legacyDatabase.Host,
                Port = legacyDatabase.Port,
                Name = legacyDatabase.Name,
                Username = legacyDatabase.Username
            },
            Pomodoro = new PomodoroOptions()
        };

        await WriteConfigurationAsync(configPath, migratedConfiguration);
        Log.Information("Legacy database configuration migrated to database and pomodoro objects");
        return migratedConfiguration;
    }

    private static bool IsLegacyConfiguration(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        foreach (JsonProperty property in root.EnumerateObject())
        {
            if (property.Name.Equals("host", StringComparison.OrdinalIgnoreCase) ||
                property.Name.Equals("port", StringComparison.OrdinalIgnoreCase) ||
                property.Name.Equals("username", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (property.Name.Equals("database", StringComparison.OrdinalIgnoreCase) &&
                property.Value.ValueKind != JsonValueKind.Object)
            {
                return true;
            }
        }

        return false;
    }

    private static async Task WriteConfigurationAsync(
        string configPath,
        AppConfiguration configuration)
    {
        string configDirectory = Path.GetDirectoryName(configPath)
            ?? throw new InvalidOperationException("The database configuration directory is unavailable.");
        string temporaryPath = Path.Combine(configDirectory, $"config-{Guid.NewGuid():N}.tmp");

        try
        {
            await using (var file = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                await JsonSerializer.SerializeAsync(file, configuration, JsonOptions);
            }

            File.Move(temporaryPath, configPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private sealed class AppConfiguration
    {
        public AppConfiguration()
        {
        }

        [JsonPropertyName("database")]
        public DatabaseSettings? Database { get; init; }

        [JsonPropertyName("pomodoro")]
        public PomodoroOptions? Pomodoro { get; init; }
    }

    private sealed class DatabaseSettings
    {
        public DatabaseSettings()
        {
        }

        [JsonPropertyName("host")]
        public string Host { get; init; } = string.Empty;

        [JsonPropertyName("port")]
        public int Port { get; init; } = 5432;

        [JsonPropertyName("database")]
        public string Name { get; init; } = string.Empty;

        [JsonPropertyName("username")]
        public string Username { get; init; } = string.Empty;

        public void Validate()
        {
            var emptyValues = new List<string>();
            if (string.IsNullOrWhiteSpace(Host))
            {
                emptyValues.Add("database.host");
            }

            if (string.IsNullOrWhiteSpace(Name))
            {
                emptyValues.Add("database.database");
            }

            if (string.IsNullOrWhiteSpace(Username))
            {
                emptyValues.Add("database.username");
            }

            if (emptyValues.Count > 0)
            {
                throw new InvalidDataException(
                    $"Required database configuration values are empty: {string.Join(", ", emptyValues)}.");
            }

            if (Port is < 1 or > 65535)
            {
                throw new InvalidDataException("Database port must be between 1 and 65535.");
            }
        }
    }

    private sealed class LegacyDatabaseSettings
    {
        public LegacyDatabaseSettings()
        {
        }

        [JsonPropertyName("host")]
        public string Host { get; init; } = string.Empty;

        [JsonPropertyName("port")]
        public int Port { get; init; } = 5432;

        [JsonPropertyName("database")]
        public string Name { get; init; } = string.Empty;

        [JsonPropertyName("username")]
        public string Username { get; init; } = string.Empty;
    }

    public sealed class PomodoroOptions
    {
        public PomodoroOptions()
        {
        }

        [JsonPropertyName("focus")]
        [JsonRequired]
        public int Focus { get; init; } = 30;

        [JsonPropertyName("break")]
        [JsonRequired]
        public int Break { get; init; } = 10;

        [JsonPropertyName("cancelTime")]
        [JsonRequired]
        public int CancelTime { get; init; } = 5;

        public void Validate()
        {
            Log.Debug(
                "Pomodoro configuration values: focus={Focus} seconds, break={Break} seconds, cancelTime={CancelTime} seconds",
                Focus,
                Break,
                CancelTime);

            if (Focus <= 0)
            {
                throw new InvalidDataException("pomodoro.focus must be greater than zero seconds.");
            }

            if (Break <= 0)
            {
                throw new InvalidDataException("pomodoro.break must be greater than zero seconds.");
            }

            if (CancelTime < 0)
            {
                throw new InvalidDataException("pomodoro.cancelTime cannot be negative.");
            }

            if (Focus <= CancelTime)
            {
                throw new InvalidDataException("pomodoro.focus must be greater than pomodoro.cancelTime.");
            }

            if (Focus <= Break)
            {
                throw new InvalidDataException("pomodoro.focus must be greater than pomodoro.break.");
            }

            Log.Debug("Pomodoro configuration is valid");
        }
    }

    private static class WindowsCredentialStore
    {
        private const uint GenericCredentialType = 1;

        public static string ReadPassword(string target)
        {
            if (!CredRead(target, GenericCredentialType, 0, out IntPtr credentialPointer))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    $"Could not read the Windows Credential Manager entry '{target}'.");
            }

            try
            {
                NativeCredential credential = Marshal.PtrToStructure<NativeCredential>(credentialPointer);
                if (credential.CredentialBlob == IntPtr.Zero || credential.CredentialBlobSize == 0)
                {
                    return string.Empty;
                }

                if (credential.CredentialBlobSize % 2 != 0)
                {
                    throw new InvalidDataException("The saved database credential has an invalid format.");
                }

                int characterCount = checked((int)(credential.CredentialBlobSize / 2));
                return Marshal.PtrToStringUni(credential.CredentialBlob, characterCount)?
                    .TrimEnd('\0') ?? string.Empty;
            }
            finally
            {
                CredFree(credentialPointer);
            }
        }

        [DllImport("Advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CredRead(
            string target,
            uint type,
            uint flags,
            out IntPtr credential);

        [DllImport("Advapi32.dll", SetLastError = false)]
        private static extern void CredFree(IntPtr credential);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct NativeCredential
        {
            public uint Flags;
            public uint Type;
            public IntPtr TargetName;
            public IntPtr Comment;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
            public uint CredentialBlobSize;
            public IntPtr CredentialBlob;
            public uint Persist;
            public uint AttributeCount;
            public IntPtr Attributes;
            public IntPtr TargetAlias;
            public IntPtr UserName;
        }
    }
}
