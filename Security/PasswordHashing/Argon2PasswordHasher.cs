using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using Microsoft.Extensions.Options;
using Zorvan.Config;

namespace Zorvan.Security.PasswordHashing
{
    public class Argon2PasswordHasher : IPasswordHasher
    {
        private readonly AppSettings _options;


        public Argon2PasswordHasher(IOptions<AppSettings> options)
        {
            _options = options.Value;
        }

        public string Hash(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(_options.Security.PasswordHashing.SaltSize);

            var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
            {
                Salt = salt,
                Iterations = _options.Security.PasswordHashing.Iterations,
                MemorySize = _options.Security.PasswordHashing.MemorySize,
                DegreeOfParallelism = _options.Security.PasswordHashing.DegreeOfParallelism
            };

            var hash = argon2.GetBytes(_options.Security.PasswordHashing.HashSize);

            return Encode(hash, salt);
        }

        public bool Verify(string password, string storedHash)
        {
            var decoded = Decode(storedHash);

            var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
            {
                Salt = decoded.Salt,
                Iterations = decoded.Iterations,
                MemorySize = decoded.Memory,
                DegreeOfParallelism = decoded.Parallelism
            };

            var computedHash = argon2.GetBytes(decoded.Hash.Length);

            return CryptographicOperations.FixedTimeEquals(computedHash, decoded.Hash);
        }

        private string Encode(byte[] hash, byte[] salt)
        {
            return $"$argon2id$v=19$m={_options.Security.PasswordHashing.MemorySize},t={_options.Security.PasswordHashing.Iterations},p={_options.Security.PasswordHashing.DegreeOfParallelism}$" +
                   $"{Convert.ToBase64String(salt)}$" +
                   $"{Convert.ToBase64String(hash)}";
        }

        private (byte[] Salt, byte[] Hash, int Memory, int Iterations, int Parallelism) Decode(string encoded)
        {
            var parts = encoded.Split('$');

            var parameters = parts[3].Split(',');
            int memory = int.Parse(parameters[0].Split('=')[1]);
            int iterations = int.Parse(parameters[1].Split('=')[1]);
            int parallelism = int.Parse(parameters[2].Split('=')[1]);

            var salt = Convert.FromBase64String(parts[4]);
            var hash = Convert.FromBase64String(parts[5]);

            return (salt, hash, memory, iterations, parallelism);
        }
    }
}
