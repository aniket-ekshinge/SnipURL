using System.Security.Cryptography;

namespace SnipURL.Application.Common;

public static class ShortCodeGenerator
{
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    private const int DefaultLength = 7;

    public static string Generate(int length = DefaultLength)
    {
        var bytes = RandomNumberGenerator.GetBytes(length);
        return new string(bytes.Select(b => Alphabet[b % 62]).ToArray());
    }
}
