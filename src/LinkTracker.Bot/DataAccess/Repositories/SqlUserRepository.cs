using LinkTracker.Bot.DataAccess.Repositories.Interfaces;
using LinkTracker.Shared.Entities;
using Npgsql;

namespace LinkTracker.Bot.DataAccess.Repositories;

public class SqlUserRepository(string connectionString) : IUserRepository
{
    private async Task<NpgsqlConnection> GetConnectionAsync()
    {
        var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        return connection;
    }

    public async Task<ChatEntity?> GetUserAsync(long userId)
    {
        const string sql = @"
            SELECT id, username, first_name, last_name
            FROM chats
            WHERE id = @UserId";

        await using var connection = await GetConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("@UserId", userId);

        await using var reader = await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new ChatEntity
            {
                Id = reader.GetInt64(reader.GetOrdinal("id")),
                Username = reader.IsDBNull(reader.GetOrdinal("username"))
                    ? null
                    : reader.GetString(reader.GetOrdinal("username")),
                FirstName = reader.IsDBNull(reader.GetOrdinal("first_name"))
                    ? null
                    : reader.GetString(reader.GetOrdinal("first_name")),
                LastName = reader.IsDBNull(reader.GetOrdinal("last_name"))
                    ? null
                    : reader.GetString(reader.GetOrdinal("last_name"))
            };
        }

        return null;
    }

    public async Task<ChatEntity> AddOrUpdateUserAsync(ChatEntity chat)
    {
        const string sql = @"
            INSERT INTO chats (id, username, first_name, last_name)
            VALUES (@Id, @Username, @FirstName, @LastName)
            ON CONFLICT (id) DO UPDATE SET
                username = EXCLUDED.username,
                first_name = EXCLUDED.first_name,
                last_name = EXCLUDED.last_name
            RETURNING id, username, first_name, last_name";

        await using var connection = await GetConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Id", chat.Id);
        command.Parameters.AddWithValue("@Username", (object?)chat.Username ?? DBNull.Value);
        command.Parameters.AddWithValue("@FirstName", (object?)chat.FirstName ?? DBNull.Value);
        command.Parameters.AddWithValue("@LastName", (object?)chat.LastName ?? DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();

        return new ChatEntity
        {
            Id = reader.GetInt64(reader.GetOrdinal("id")),
            Username = reader.IsDBNull(reader.GetOrdinal("username"))
                ? null
                : reader.GetString(reader.GetOrdinal("username")),
            FirstName = reader.IsDBNull(reader.GetOrdinal("first_name"))
                ? null
                : reader.GetString(reader.GetOrdinal("first_name")),
            LastName = reader.IsDBNull(reader.GetOrdinal("last_name"))
                ? null
                : reader.GetString(reader.GetOrdinal("last_name"))
        };
    }
}
