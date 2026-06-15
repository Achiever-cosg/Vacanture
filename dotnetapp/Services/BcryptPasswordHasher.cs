namespace dotnetapp.Services;

/// <summary>
/// <see cref="IPasswordHasher"/> implementation backed by the <c>BCrypt.Net-Next</c> package.
/// Hashes are self-describing strings of the form <c>$2a$|$2b$|$2y$&lt;cost&gt;$&lt;22-char salt&gt;&lt;31-char hash&gt;</c>
/// (60 characters total).
/// </summary>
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
            // Hash is corrupt or not in BCrypt format — treat as a verification failure
            // rather than letting the exception escape to the caller.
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
