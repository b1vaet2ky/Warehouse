using System;
using System.Security.Cryptography;

namespace WarehouseSecurity
{
    public static class PasswordService
    {
        private const int Iterations = 600000;
        private const int SaltSize = 16;
        private const int HashSize = 32;

        public static string HashPassword(string password)
        {
            byte[] salt =
                RandomNumberGenerator.GetBytes(SaltSize);

            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                HashSize);

            return $"{Iterations}:" +
                   $"{Convert.ToBase64String(salt)}:" +
                   $"{Convert.ToBase64String(hash)}";
        }

        public static bool VerifyPassword(
            string password,
            string storedHash)
        {
            try
            {
                string[] parts = storedHash.Split(':');

                if (parts.Length != 3)
                    return false;

                int iterations = int.Parse(parts[0]);

                if (iterations < 1 || iterations > 2000000)
                    return false;

                byte[] salt =
                    Convert.FromBase64String(parts[1]);

                byte[] expectedHash =
                    Convert.FromBase64String(parts[2]);

                if (salt.Length != SaltSize ||
                    expectedHash.Length != HashSize)
                    return false;

                byte[] actualHash =
                    Rfc2898DeriveBytes.Pbkdf2(
                        password,
                        salt,
                        iterations,
                        HashAlgorithmName.SHA256,
                        HashSize);

                return CryptographicOperations.FixedTimeEquals(
                    expectedHash,
                    actualHash);
            }
            catch
            {
                return false;
            }
        }
    }
}