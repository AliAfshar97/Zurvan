namespace Zurvan.Security
{
    public interface IHasher
    {
        string Hash(string password);
        bool Verify(string password, string storedHash);
    }
}
