using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace ProjectB.Server.Players;

/// <summary>
/// 플레이어 저장소. 플레이어 한 명 = 한 줄 (PlayerData를 JSON으로 통째로 저장).
/// 지금은 SQLite(파일 하나, 설치 불필요). 배포할 때 같은 인터페이스로 PostgreSQL 구현을 추가한다.
/// </summary>
public interface IPlayerStore
{
    /// <summary>기기 ID로 플레이어를 찾고, 없으면 새로 만든다.</summary>
    Task<string> GetOrCreatePlayerIdAsync(string deviceId);

    /// <summary>없으면 null</summary>
    Task<PlayerData> LoadAsync(string playerId);

    Task SaveAsync(string playerId, PlayerData data);
}

public class SqlitePlayerStore : IPlayerStore
{
    private readonly string connectionString;
    private readonly JsonSerializerOptions json;

    public SqlitePlayerStore(string databasePath, JsonSerializerOptions json)
    {
        connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();
        this.json = json;

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS players (
                id         TEXT PRIMARY KEY,
                device_id  TEXT NOT NULL UNIQUE,
                data       TEXT,
                created_at TEXT NOT NULL,
                updated_at TEXT NOT NULL
            );
            """;
        command.ExecuteNonQuery();
    }

    public async Task<string> GetOrCreatePlayerIdAsync(string deviceId)
    {
        await using var connection = Open();
        await using (var select = connection.CreateCommand())
        {
            select.CommandText = "SELECT id FROM players WHERE device_id = $device";
            select.Parameters.AddWithValue("$device", deviceId);
            if (await select.ExecuteScalarAsync() is string existing)
                return existing;
        }

        var id = Guid.NewGuid().ToString("N");
        var now = DateTimeOffset.UtcNow.ToString("O");
        await using var insert = connection.CreateCommand();
        insert.CommandText = "INSERT INTO players (id, device_id, data, created_at, updated_at) VALUES ($id, $device, NULL, $now, $now)";
        insert.Parameters.AddWithValue("$id", id);
        insert.Parameters.AddWithValue("$device", deviceId);
        insert.Parameters.AddWithValue("$now", now);
        await insert.ExecuteNonQueryAsync();
        return id;
    }

    public async Task<PlayerData> LoadAsync(string playerId)
    {
        await using var connection = Open();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT data FROM players WHERE id = $id";
        command.Parameters.AddWithValue("$id", playerId);
        var text = await command.ExecuteScalarAsync() as string;
        return string.IsNullOrEmpty(text) ? null : JsonSerializer.Deserialize<PlayerData>(text, json);
    }

    public async Task SaveAsync(string playerId, PlayerData data)
    {
        await using var connection = Open();
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE players SET data = $data, updated_at = $now WHERE id = $id";
        command.Parameters.AddWithValue("$id", playerId);
        command.Parameters.AddWithValue("$data", JsonSerializer.Serialize(data, json));
        command.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        await command.ExecuteNonQueryAsync();
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }
}
