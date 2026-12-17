using Microsoft.Data.SqlClient;
using System.Data;
using System.Globalization;
using System.IO;

namespace WinFormsApp1
{
    internal static class Provider
    {
        private const string DefaultConnectionString =
            "Server=localhost;Database=PacManDb;Integrated Security=True;TrustServerCertificate=True;Encrypt=False";
        private static readonly string[] DefaultServers =
        [
            "localhost",
            @".\SQLEXPRESS",
            @"(localdb)\MSSQLLocalDB"
        ];
        private static readonly object InitializationLock = new();
        private static bool _hasExplicitConnectionString =
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PACMAN_SQL_CONNECTION_STRING"));
        private static string _connectionString =
            Environment.GetEnvironmentVariable("PACMAN_SQL_CONNECTION_STRING") ?? DefaultConnectionString;
        private static bool _initialized;

        public static string ConnectionString => _connectionString;

        public static void Configure(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Connection string không được để trống.", nameof(connectionString));

            lock (InitializationLock)
            {
                _connectionString = connectionString;
                _hasExplicitConnectionString = true;
                _initialized = false;
            }
        }

        public static void Initialize() => EnsureSchema();

        public static void CreateAccount(string username, byte[] salt, byte[] passwordHash)
        {
            using SqlConnection connection = OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO dbo.Accounts (Username, PasswordSalt, PasswordHash)
                VALUES (@Username, @PasswordSalt, @PasswordHash);
                """;
            command.Parameters.Add("@Username", SqlDbType.NVarChar, 24).Value = NormalizeUsername(username);
            command.Parameters.Add("@PasswordSalt", SqlDbType.VarBinary, 16).Value = salt;
            command.Parameters.Add("@PasswordHash", SqlDbType.VarBinary, 32).Value = passwordHash;
            command.ExecuteNonQuery();
        }

        public static bool TryGetAccountCredentials(string username, out byte[] salt, out byte[] passwordHash)
        {
            using SqlConnection connection = OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT PasswordSalt, PasswordHash
                FROM dbo.Accounts
                WHERE Username = @Username;
                """;
            command.Parameters.Add("@Username", SqlDbType.NVarChar, 24).Value = NormalizeUsername(username);
            using SqlDataReader reader = command.ExecuteReader();
            if (!reader.Read())
            {
                salt = Array.Empty<byte>();
                passwordHash = Array.Empty<byte>();
                return false;
            }

            salt = (byte[])reader["PasswordSalt"];
            passwordHash = (byte[])reader["PasswordHash"];
            return true;
        }

        public static Dictionary<int, int> GetBestScores(string username)
        {
            var scores = new Dictionary<int, int> { [1] = 0, [2] = 0, [3] = 0, [4] = 0 };
            using SqlConnection connection = OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT hs.Round1, hs.Round2, hs.Round3, hs.Round4
                FROM dbo.HighScores AS hs
                INNER JOIN dbo.Accounts AS a ON a.AccountId = hs.AccountId
                WHERE a.Username = @Username;
                """;
            command.Parameters.Add("@Username", SqlDbType.NVarChar, 24).Value = NormalizeUsername(username);
            using SqlDataReader reader = command.ExecuteReader();
            if (reader.Read())
            {
                for (int round = 1; round <= 4; round++)
                    scores[round] = reader.GetInt32(round - 1);
            }

            return scores;
        }

        public static void SaveBestScore(string username, string mapName, int score)
        {
            int round = GetRoundNumber(mapName);
            string column = round switch
            {
                1 => "Round1",
                2 => "Round2",
                3 => "Round3",
                4 => "Round4",
                _ => throw new InvalidOperationException("Round ngoài phạm vi hỗ trợ.")
            };

            using SqlConnection connection = OpenConnection();
            using SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable);

            using var accountCommand = connection.CreateCommand();
            accountCommand.Transaction = transaction;
            accountCommand.CommandText = """
                SELECT AccountId
                FROM dbo.Accounts WITH (UPDLOCK, HOLDLOCK)
                WHERE Username = @Username;
                """;
            accountCommand.Parameters.Add("@Username", SqlDbType.NVarChar, 24).Value = NormalizeUsername(username);
            object? accountIdResult = accountCommand.ExecuteScalar();
            if (accountIdResult == null || accountIdResult == DBNull.Value)
                throw new InvalidOperationException($"Không tìm thấy tài khoản '{username}' trong database.");
            int accountId = Convert.ToInt32(accountIdResult, CultureInfo.InvariantCulture);

            using var ensureScoreCommand = connection.CreateCommand();
            ensureScoreCommand.Transaction = transaction;
            ensureScoreCommand.CommandText = """
                IF NOT EXISTS (
                    SELECT 1 FROM dbo.HighScores WITH (UPDLOCK, HOLDLOCK)
                    WHERE AccountId = @AccountId
                )
                    INSERT INTO dbo.HighScores (AccountId) VALUES (@AccountId);
                """;
            ensureScoreCommand.Parameters.Add("@AccountId", SqlDbType.Int).Value = accountId;
            ensureScoreCommand.ExecuteNonQuery();

            using var updateCommand = connection.CreateCommand();
            updateCommand.Transaction = transaction;
            updateCommand.CommandText = $"""
                UPDATE dbo.HighScores
                SET [{column}] = CASE WHEN [{column}] < @Score THEN @Score ELSE [{column}] END
                WHERE AccountId = @AccountId;
                """;
            updateCommand.Parameters.Add("@Score", SqlDbType.Int).Value = score;
            updateCommand.Parameters.Add("@AccountId", SqlDbType.Int).Value = accountId;
            updateCommand.ExecuteNonQuery();

            transaction.Commit();
        }

        public static int GetRoundNumber(string mapName)
        {
            string name = Path.GetFileNameWithoutExtension(mapName);
            int firstDigit = name.Length;
            while (firstDigit > 0 && char.IsDigit(name[firstDigit - 1]))
                firstDigit--;

            if (firstDigit == name.Length ||
                !int.TryParse(name.AsSpan(firstDigit), NumberStyles.None, CultureInfo.InvariantCulture, out int round) ||
                round is < 1 or > 4)
            {
                throw new ArgumentException(
                    $"Tên map '{mapName}' phải kết thúc bằng số round từ 1 đến 4.", nameof(mapName));
            }

            return round;
        }

        private static string NormalizeUsername(string username) => username.Trim().ToUpperInvariant();

        private static SqlConnection OpenConnection()
        {
            EnsureSchema();
            var connection = new SqlConnection(_connectionString);
            try
            {
                connection.Open();
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        private static void EnsureSchema()
        {
            lock (InitializationLock)
            {
                if (_initialized)
                    return;

                if (_hasExplicitConnectionString)
                {
                    InitializeSchemaForConnection(_connectionString);
                    _initialized = true;
                    return;
                }

                SqlException? lastException = null;
                foreach (string server in DefaultServers)
                {
                    var probeBuilder = new SqlConnectionStringBuilder(_connectionString)
                    {
                        DataSource = server,
                        ConnectTimeout = 3
                    };

                    try
                    {
                        InitializeSchemaForConnection(probeBuilder.ConnectionString);
                        var resolvedBuilder = new SqlConnectionStringBuilder(_connectionString)
                        {
                            DataSource = server
                        };
                        _connectionString = resolvedBuilder.ConnectionString;
                        _initialized = true;
                        return;
                    }
                    catch (SqlException exception)
                    {
                        lastException = exception;
                    }
                }

                if (lastException != null)
                    throw lastException;
            }
        }

        private static void InitializeSchemaForConnection(string connectionString)
        {
            var targetBuilder = new SqlConnectionStringBuilder(connectionString);
            if (string.IsNullOrWhiteSpace(targetBuilder.InitialCatalog))
                throw new InvalidOperationException("Connection string cần chỉ định Database.");

            string databaseName = targetBuilder.InitialCatalog;
            var masterBuilder = new SqlConnectionStringBuilder(connectionString)
            {
                InitialCatalog = "master"
            };

            using (var masterConnection = new SqlConnection(masterBuilder.ConnectionString))
            {
                masterConnection.Open();
                using var createDatabase = masterConnection.CreateCommand();
                createDatabase.CommandText = """
                    IF DB_ID(@DatabaseName) IS NULL
                    BEGIN
                        DECLARE @CreateDatabaseSql nvarchar(max) =
                            N'CREATE DATABASE ' + QUOTENAME(@DatabaseName);
                        EXEC(@CreateDatabaseSql);
                    END;
                    """;
                createDatabase.Parameters.Add("@DatabaseName", SqlDbType.NVarChar, 128).Value = databaseName;
                createDatabase.ExecuteNonQuery();
            }

            using (var databaseConnection = new SqlConnection(connectionString))
            {
                databaseConnection.Open();
                using var createTables = databaseConnection.CreateCommand();
                createTables.CommandText = """
                    IF OBJECT_ID(N'dbo.Accounts', N'U') IS NULL
                    BEGIN
                        CREATE TABLE dbo.Accounts
                        (
                            AccountId int IDENTITY(1,1) NOT NULL
                                CONSTRAINT PK_Accounts PRIMARY KEY,
                            Username nvarchar(24) NOT NULL
                                CONSTRAINT UQ_Accounts_Username UNIQUE,
                            PasswordSalt varbinary(16) NOT NULL,
                            PasswordHash varbinary(32) NOT NULL,
                            CreatedAt datetime2 NOT NULL
                                CONSTRAINT DF_Accounts_CreatedAt DEFAULT SYSUTCDATETIME()
                        );
                    END;

                    IF OBJECT_ID(N'dbo.HighScores', N'U') IS NULL
                    BEGIN
                        CREATE TABLE dbo.HighScores
                        (
                            AccountId int NOT NULL
                                CONSTRAINT PK_HighScores PRIMARY KEY
                                CONSTRAINT FK_HighScores_Accounts
                                    REFERENCES dbo.Accounts(AccountId),
                            Round1 int NOT NULL CONSTRAINT DF_HighScores_Round1 DEFAULT 0,
                            Round2 int NOT NULL CONSTRAINT DF_HighScores_Round2 DEFAULT 0,
                            Round3 int NOT NULL CONSTRAINT DF_HighScores_Round3 DEFAULT 0,
                            Round4 int NOT NULL CONSTRAINT DF_HighScores_Round4 DEFAULT 0
                        );
                    END;
                    """;
                createTables.ExecuteNonQuery();
            }
        }
    }
}
