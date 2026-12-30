using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Npgsql;
using Serilog;

namespace zidoro;

public sealed class PostgresDatabaseInitializer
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

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true
    };

    public async Task<bool> InitializeAsync()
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
            string configJson = await File.ReadAllTextAsync(configPath);
            DatabaseConfiguration configuration = JsonSerializer.Deserialize<DatabaseConfiguration>(
                configJson,
                JsonOptions)
                ?? throw new JsonException("The database configuration file is empty.");
            configuration.Validate();

            password = WindowsCredentialStore.ReadPassword(CredentialTarget);
            if (string.IsNullOrEmpty(password))
            {
                throw new InvalidOperationException(
                    $"The Windows Credential Manager entry '{CredentialTarget}' has no password.");
            }

            var connectionString = new NpgsqlConnectionStringBuilder
            {
                Host = configuration.Host,
                Port = configuration.Port,
                Database = configuration.Database,
                Username = configuration.Username,
                Password = password,
                Timeout = 5,
                CommandTimeout = 5
            };

            await using var connection = new NpgsqlConnection(connectionString.ConnectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(CreateSessionsTableSql, connection);
            await command.ExecuteNonQueryAsync();

            Log.Information("PostgreSQL connection established and sessions table verified");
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
                "PostgreSQL initialization failed with {ExceptionType}: {ErrorMessage}{NewLine}{StackTrace}",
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
            await JsonSerializer.SerializeAsync(configFile, new DatabaseConfiguration(), JsonOptions);
        }

        Log.Information("Database configuration template created at {ConfigPath}", configPath);
    }

    private sealed class DatabaseConfiguration
    {
        public DatabaseConfiguration()
        {
        }

        [JsonPropertyName("host")]
        public string Host { get; init; } = string.Empty;

        [JsonPropertyName("port")]
        public int Port { get; init; } = 5432;

        [JsonPropertyName("database")]
        public string Database { get; init; } = string.Empty;

        [JsonPropertyName("username")]
        public string Username { get; init; } = string.Empty;

        public void Validate()
        {
            var emptyValues = new List<string>();
            if (string.IsNullOrWhiteSpace(Host))
            {
                emptyValues.Add("host");
            }

            if (string.IsNullOrWhiteSpace(Database))
            {
                emptyValues.Add("database");
            }

            if (string.IsNullOrWhiteSpace(Username))
            {
                emptyValues.Add("username");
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
