using System;
using System.Security.Cryptography;
using LiteDB;

namespace WinFormsApp1
{
    internal static class AccountStore
    {
        private const int Iterations = 210_000;

        public static void Register(string username, string password)
        {
            username = username.Trim();
            if (username.Length is < 3 or > 24 || !IsValidUsername(username))
                throw new ArgumentException("Tên tài khoản cần dài 3–24 ký tự và chỉ gồm chữ, số hoặc dấu gạch dưới.");
            if (password.Length < 8)
                throw new ArgumentException("Mật khẩu cần có ít nhất 8 ký tự.");

            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
            try
            {
                Provider.CreateAccount(username, salt, hash);
            }
            catch (LiteException exception) when (exception.ErrorCode == LiteException.INDEX_DUPLICATE_KEY)
            {
                throw new ArgumentException("Tên tài khoản này đã được sử dụng.", exception);
            }
        }

        public static bool Authenticate(string username, string password)
        {
            if (!Provider.TryGetAccountCredentials(username, out byte[] salt, out byte[] expected))
                return false;

            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }

        public static void ResetPassword(string username, string newPassword, string confirmPassword)
        {
            username = username.Trim();
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Vui lòng nhập tên tài khoản.");
            if (newPassword.Length < 8)
                throw new ArgumentException("Mật khẩu mới cần có ít nhất 8 ký tự.");
            if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
                throw new ArgumentException("Mật khẩu xác nhận không khớp.");

            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(newPassword, salt, Iterations, HashAlgorithmName.SHA256, 32);
            if (!Provider.UpdateAccountPassword(username, salt, hash))
                throw new ArgumentException("Không tìm thấy tài khoản này.");
        }

        private static bool IsValidUsername(string username)
        {
            foreach (char character in username)
                if (!char.IsAsciiLetterOrDigit(character) && character != '_')
                    return false;
            return true;
        }

    }
}
