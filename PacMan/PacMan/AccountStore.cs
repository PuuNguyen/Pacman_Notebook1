using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace WinFormsApp1
{
    internal static class AccountStore
    {
        private const int Iterations = 210_000;
        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PacMan",
            "accounts.json");

        public static void Register(string username, string password)
        {
            username = username.Trim();
            if (username.Length is < 3 or > 24 || !IsValidUsername(username))
                throw new ArgumentException("Tên tài khoản cần dài 3–24 ký tự và chỉ gồm chữ, số hoặc dấu gạch dưới.");
            if (password.Length < 8)
                throw new ArgumentException("Mật khẩu cần có ít nhất 8 ký tự.");

            Dictionary<string, Account> accounts = Load();
            if (accounts.ContainsKey(username))
                throw new ArgumentException("Tên tài khoản này đã được sử dụng.");

            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
            accounts.Add(username, new Account(Convert.ToHexString(salt), Convert.ToHexString(hash)));
            Save(accounts);
        }

        public static bool Authenticate(string username, string password)
        {
            Dictionary<string, Account> accounts = Load();
            if (!accounts.TryGetValue(username.Trim(), out Account? account))
                return false;

            byte[] salt = Convert.FromHexString(account.Salt);
            byte[] expected = Convert.FromHexString(account.PasswordHash);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }

        private static Dictionary<string, Account> Load()
        {
            if (!File.Exists(FilePath))
                return new Dictionary<string, Account>(StringComparer.OrdinalIgnoreCase);

            string json = File.ReadAllText(FilePath);
            Dictionary<string, Account>? stored = JsonSerializer.Deserialize<Dictionary<string, Account>>(json);
            return stored == null
                ? throw new InvalidDataException("Tệp tài khoản bị lỗi định dạng.")
                : new Dictionary<string, Account>(stored, StringComparer.OrdinalIgnoreCase);
        }

        private static void Save(Dictionary<string, Account> accounts)
        {
            string directory = Path.GetDirectoryName(FilePath)!;
            Directory.CreateDirectory(directory);
            string temporaryPath = FilePath + ".tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(accounts));
            File.Move(temporaryPath, FilePath, true);
        }

        private static bool IsValidUsername(string username)
        {
            foreach (char character in username)
                if (!char.IsAsciiLetterOrDigit(character) && character != '_')
                    return false;
            return true;
        }

        private sealed class Account
        {
            public string Salt { get; set; } = string.Empty;
            public string PasswordHash { get; set; } = string.Empty;

            public Account() { }

            public Account(string salt, string passwordHash)
            {
                Salt = salt;
                PasswordHash = passwordHash;
            }
        }
    }
}
