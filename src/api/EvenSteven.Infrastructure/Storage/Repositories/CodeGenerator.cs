using System.Security.Cryptography;

namespace EvenSteven.Infrastructure.Storage.Repositories
{
    internal static class CodeGenerator
    {
        private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

        public static string Generate(int length = 8)
        {
            return RandomNumberGenerator.GetString(Alphabet, length);
        }
    }
}
