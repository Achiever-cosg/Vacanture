namespace dotnetapp.Services;

/// <summary>
/// One-way password hashing abstraction. Hashes are self-describing (algorithm + salt + work factor + hash).
/// </summary>
public interface IPasswordHasher
{
    /// <summary>Produce a one-way hash of <paramref name="plaintext"/>.</summary>
    string Hash(string plaintext);

    /// <summary>Verify <paramref name="plaintext"/> against a previously produced <paramref name="hash"/>.</summary>
    bool Verify(string plaintext, string hash);

    /// <summary>True iff <paramref name="value"/> looks like a hash produced by this hasher (BCrypt format).</summary>
    bool LooksLikeHash(string value);
}
