using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using LiteDB;

namespace WinFormsApp1
{
    internal static class Provider
    {
        private const string AccountsCollection = "accounts";
        private const string HighScoresCollection = "highscores";

        private static readonly string DefaultDatabasePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PacMan",
            "pacman.db");

        private static readonly object DatabaseLock = new();
        private static string _databasePath =
            Environment.GetEnvironmentVariable("PACMAN_LITEDB_PATH") ?? DefaultDatabasePath;

        public static string ConnectionString => _databasePath;

        public static void Configure(string databasePath)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Đường dẫn database không được để trống.", nameof(databasePath));

            lock (DatabaseLock)
            {
                _databasePath = databasePath;
            }
        }

        public static void Initialize()
        {
            lock (DatabaseLock)
            {
                using LiteDatabase db = OpenDatabase();
            }
        }

        public static void CreateAccount(string username, byte[] salt, byte[] passwordHash)
        {
            lock (DatabaseLock)
            {
                using LiteDatabase db = OpenDatabase();
                ILiteCollection<AccountRecord> accounts = db.GetCollection<AccountRecord>(AccountsCollection);
                accounts.Insert(new AccountRecord
                {
                    Username = NormalizeUsername(username),
                    PasswordSalt = salt,
                    PasswordHash = passwordHash,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        public static bool TryGetAccountCredentials(string username, out byte[] salt, out byte[] passwordHash)
        {
            string normalized = NormalizeUsername(username);
            lock (DatabaseLock)
            {
                using LiteDatabase db = OpenDatabase();
                ILiteCollection<AccountRecord> accounts = db.GetCollection<AccountRecord>(AccountsCollection);
                AccountRecord? account = accounts.FindOne(item => item.Username == normalized);
                if (account == null)
                {
                    salt = Array.Empty<byte>();
                    passwordHash = Array.Empty<byte>();
                    return false;
                }

                salt = account.PasswordSalt;
                passwordHash = account.PasswordHash;
                return true;
            }
        }

        public static bool UpdateAccountPassword(string username, byte[] salt, byte[] passwordHash)
        {
            string normalized = NormalizeUsername(username);
            lock (DatabaseLock)
            {
                using LiteDatabase db = OpenDatabase();
                ILiteCollection<AccountRecord> accounts = db.GetCollection<AccountRecord>(AccountsCollection);
                AccountRecord? account = accounts.FindOne(item => item.Username == normalized);
                if (account == null)
                    return false;

                account.PasswordSalt = salt;
                account.PasswordHash = passwordHash;
                accounts.Update(account);
                return true;
            }
        }

        public static Dictionary<int, int> GetBestScores(string username)
        {
            var scores = new Dictionary<int, int> { [1] = 0, [2] = 0, [3] = 0, [4] = 0 };
            string normalized = NormalizeUsername(username);

            lock (DatabaseLock)
            {
                using LiteDatabase db = OpenDatabase();
                ILiteCollection<AccountRecord> accounts = db.GetCollection<AccountRecord>(AccountsCollection);
                AccountRecord? account = accounts.FindOne(item => item.Username == normalized);
                if (account == null)
                    return scores;

                ILiteCollection<HighScoreRecord> highScores = db.GetCollection<HighScoreRecord>(HighScoresCollection);
                HighScoreRecord? record = highScores.FindById(account.Id);
                if (record != null)
                {
                    scores[1] = record.Round1;
                    scores[2] = record.Round2;
                    scores[3] = record.Round3;
                    scores[4] = record.Round4;
                }

                return scores;
            }
        }

        public static void SaveBestScore(string username, string mapName, int score)
        {
            int round = GetRoundNumber(mapName);
            string normalized = NormalizeUsername(username);

            lock (DatabaseLock)
            {
                using LiteDatabase db = OpenDatabase();
                ILiteCollection<AccountRecord> accounts = db.GetCollection<AccountRecord>(AccountsCollection);
                AccountRecord? account = accounts.FindOne(item => item.Username == normalized);
                if (account == null)
                    throw new InvalidOperationException($"Không tìm thấy tài khoản '{username}' trong database.");

                ILiteCollection<HighScoreRecord> highScores = db.GetCollection<HighScoreRecord>(HighScoresCollection);
                HighScoreRecord record = highScores.FindById(account.Id) ?? new HighScoreRecord { Id = account.Id };

                switch (round)
                {
                    case 1:
                        if (record.Round1 < score) record.Round1 = score;
                        break;
                    case 2:
                        if (record.Round2 < score) record.Round2 = score;
                        break;
                    case 3:
                        if (record.Round3 < score) record.Round3 = score;
                        break;
                    case 4:
                        if (record.Round4 < score) record.Round4 = score;
                        break;
                    default:
                        throw new InvalidOperationException("Round ngoài phạm vi hỗ trợ.");
                }

                highScores.Upsert(record);
            }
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

        private static LiteDatabase OpenDatabase()
        {
            string? directory = Path.GetDirectoryName(_databasePath);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            var db = new LiteDatabase(_databasePath);
            try
            {
                ILiteCollection<AccountRecord> accounts = db.GetCollection<AccountRecord>(AccountsCollection);
                accounts.EnsureIndex(item => item.Username, unique: true);
                return db;
            }
            catch
            {
                db.Dispose();
                throw;
            }
        }

        private sealed class AccountRecord
        {
            public int Id { get; set; }
            public string Username { get; set; } = string.Empty;
            public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();
            public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
            public DateTime CreatedAt { get; set; }
        }

        private sealed class HighScoreRecord
        {
            public int Id { get; set; }
            public int Round1 { get; set; }
            public int Round2 { get; set; }
            public int Round3 { get; set; }
            public int Round4 { get; set; }
        }
    }
}
