namespace dotnetapp.Services;

public sealed class BcryptPasswordHasher : IPasswordHasher
{
    private static readonly string[] BcryptPrefixes = { "$2a$", "$2b$", "$2y$" };
    private const int BcryptHashLength = 60;

    public string Hash(string plaintext) => BCrypt.Net.BCrypt.HashPassword(plaintext);

    public bool Verify(string plaintext, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(plaintext, hash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }

    public bool LooksLikeHash(string value)
    {
        if (string.IsNullOrEmpty(value)) return false;
        if (value.Length != BcryptHashLength) return false;

        for (int i = 0; i < BcryptPrefixes.Length; i++)
        {
            if (value.StartsWith(BcryptPrefixes[i], StringComparison.Ordinal))
                return true;
        }
        return false;
    }
}
