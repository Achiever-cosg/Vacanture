namespace dotnetapp.Services;

public interface IPasswordHasher
{
    string Hash(string plaintext);

    bool Verify(string plaintext, string hash);

    bool LooksLikeHash(string value);
}
