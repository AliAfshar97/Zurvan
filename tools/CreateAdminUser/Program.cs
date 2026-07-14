using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Npgsql;

var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
var config = new ConfigurationBuilder()
    .SetBasePath(root)
    .AddJsonFile("appsettings.json", optional: false)
    .AddJsonFile("appsettings.Development.json", optional: true)
    .Build();

var username = args.Length > 0 ? args[0] : "superadmin";
var password = args.Length > 1 ? args[1] : GeneratePassword();
var roleName = args.Length > 2 ? args[2] : "SuperAdmin";
var connectionString = config.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is missing.");

var hashSettings = config.GetSection("Security:PasswordHashing");
var memorySize = int.Parse(hashSettings["MemorySize"] ?? "8192");
var iterations = int.Parse(hashSettings["Iterations"] ?? "2");
var parallelism = int.Parse(hashSettings["DegreeOfParallelism"] ?? "2");
var saltSize = int.Parse(hashSettings["SaltSize"] ?? "16");
var hashSize = int.Parse(hashSettings["HashSize"] ?? "32");

var passwordHash = HashPassword(password, memorySize, iterations, parallelism, saltSize, hashSize);

await using var connection = new NpgsqlConnection(connectionString);
await connection.OpenAsync();

var roleId = await EnsureRoleAsync(connection, roleName);
var (userId, created) = await UpsertUserAsync(connection, username, passwordHash);
await EnsureUserRoleAsync(connection, userId, roleId);

Console.WriteLine(created ? "CREATED" : "UPDATED");
Console.WriteLine($"USERNAME={username}");
Console.WriteLine($"PASSWORD={password}");
Console.WriteLine($"ROLE={roleName}");
Console.WriteLine("LOGIN_URL=/Zurvan/admin/account/login");

static async Task<int> EnsureRoleAsync(NpgsqlConnection connection, string roleName)
{
    await using var select = new NpgsqlCommand(
        "SELECT \"Id\" FROM \"Roles\" WHERE \"Name\" = @name LIMIT 1",
        connection);
    select.Parameters.AddWithValue("name", roleName);
    var existing = await select.ExecuteScalarAsync();
    if (existing is int roleId)
        return roleId;

    await using var insert = new NpgsqlCommand(
        "INSERT INTO \"Roles\" (\"Name\") VALUES (@name) RETURNING \"Id\"",
        connection);
    insert.Parameters.AddWithValue("name", roleName);
    return (int)(await insert.ExecuteScalarAsync() ?? throw new InvalidOperationException($"Failed to create {roleName} role."));
}

static async Task<(int UserId, bool Created)> UpsertUserAsync(
    NpgsqlConnection connection,
    string username,
    string passwordHash)
{
    await using var select = new NpgsqlCommand(
        "SELECT \"Id\" FROM \"Users\" WHERE \"UserName\" = @username LIMIT 1",
        connection);
    select.Parameters.AddWithValue("username", username);
    var existing = await select.ExecuteScalarAsync();
    if (existing is int userId)
    {
        await using var update = new NpgsqlCommand(
            "UPDATE \"Users\" SET \"PasswordHash\" = @passwordHash, \"IsActive\" = TRUE WHERE \"Id\" = @id",
            connection);
        update.Parameters.AddWithValue("passwordHash", passwordHash);
        update.Parameters.AddWithValue("id", userId);
        await update.ExecuteNonQueryAsync();
        return (userId, false);
    }

    await using var insert = new NpgsqlCommand(
        "INSERT INTO \"Users\" (\"UserName\", \"Name\", \"FullName\", \"IsActive\", \"PasswordHash\") " +
        "VALUES (@username, @name, @fullName, TRUE, @passwordHash) RETURNING \"Id\"",
        connection);
    insert.Parameters.AddWithValue("username", username);
    insert.Parameters.AddWithValue("name", "Administrator");
    insert.Parameters.AddWithValue("fullName", "Zurvan Administrator");
    insert.Parameters.AddWithValue("passwordHash", passwordHash);
    var newId = (int)(await insert.ExecuteScalarAsync() ?? throw new InvalidOperationException("Failed to create user."));
    return (newId, true);
}

static async Task EnsureUserRoleAsync(NpgsqlConnection connection, int userId, int roleId)
{
    await using var exists = new NpgsqlCommand(
        "SELECT 1 FROM \"UserRoles\" WHERE \"UserId\" = @userId AND \"RoleId\" = @roleId LIMIT 1",
        connection);
    exists.Parameters.AddWithValue("userId", userId);
    exists.Parameters.AddWithValue("roleId", roleId);
    if (await exists.ExecuteScalarAsync() is not null)
        return;

    await using var insert = new NpgsqlCommand(
        "INSERT INTO \"UserRoles\" (\"UserId\", \"RoleId\") VALUES (@userId, @roleId)",
        connection);
    insert.Parameters.AddWithValue("userId", userId);
    insert.Parameters.AddWithValue("roleId", roleId);
    await insert.ExecuteNonQueryAsync();
}

static string HashPassword(
    string password,
    int memorySize,
    int iterations,
    int parallelism,
    int saltSize,
    int hashSize)
{
    var salt = RandomNumberGenerator.GetBytes(saltSize);
    var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
    {
        Salt = salt,
        Iterations = iterations,
        MemorySize = memorySize,
        DegreeOfParallelism = parallelism
    };

    var hash = argon2.GetBytes(hashSize);
    return $"$argon2id$v=19$m={memorySize},t={iterations},p={parallelism}$" +
           $"{Convert.ToBase64String(salt)}$" +
           $"{Convert.ToBase64String(hash)}";
}

static string GeneratePassword()
{
    const string chars = "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789!@#$%";
    var bytes = RandomNumberGenerator.GetBytes(16);
    return new string(bytes.Select(b => chars[b % chars.Length]).ToArray());
}
