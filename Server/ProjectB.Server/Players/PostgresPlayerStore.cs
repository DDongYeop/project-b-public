using System.Text.Json;
using Npgsql;

namespace ProjectB.Server.Players;

/// <summary>
/// 운영용 플레이어 저장소 (PostgreSQL. 예: Neon 무료 요금제). 표 구조는 SQLite와 같다: 플레이어 한 명 = 한 줄.
/// 연결 문자열은 Database:PostgresConnectionString (환경 변수 Database__PostgresConnectionString).
/// "postgres://user:pass@host/db?sslmode=require" 형식(Neon이 주는 주소)도 받는다.
/// </summary>
public class PostgresPlayerStore : IPlayerStore
{
    private readonly NpgsqlDataSource dataSource;
    private readonly JsonSerializerOptions json;

    public PostgresPlayerStore(string connectionString, JsonSerializerOptions json)
    {
        dataSource = NpgsqlDataSource.Create(ToNpgsqlConnectionString(connectionString));
        this.json = json;

        using var command = dataSource.CreateCommand("""
            CREATE TABLE IF NOT EXISTS players (
                id         TEXT PRIMARY KEY,
                device_id  TEXT NOT NULL UNIQUE,
                data       JSONB,
                created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
                updated_at TIMESTAMPTZ NOT NULL DEFAULT now()
            );
            """);
        command.ExecuteNonQuery();
    }

    public async Task<string> GetOrCreatePlayerIdAsync(string deviceId)
    {
        // 같은 기기에서 동시에 로그인해도 한 명만 생기게: 넣기를 시도하고(충돌하면 무시) 다시 읽는다
        await using (var insert = dataSource.CreateCommand(
            "INSERT INTO players (id, device_id) VALUES ($1, $2) ON CONFLICT (device_id) DO NOTHING"))
        {
            insert.Parameters.AddWithValue(Guid.NewGuid().ToString("N"));
            insert.Parameters.AddWithValue(deviceId);
            await insert.ExecuteNonQueryAsync();
        }

        await using var select = dataSource.CreateCommand("SELECT id FROM players WHERE device_id = $1");
        select.Parameters.AddWithValue(deviceId);
        return (string)await select.ExecuteScalarAsync();
    }

    public async Task<PlayerData> LoadAsync(string playerId)
    {
        await using var command = dataSource.CreateCommand("SELECT data::text FROM players WHERE id = $1");
        command.Parameters.AddWithValue(playerId);
        var text = await command.ExecuteScalarAsync() as string;
        return string.IsNullOrEmpty(text) ? null : JsonSerializer.Deserialize<PlayerData>(text, json);
    }

    public async Task SaveAsync(string playerId, PlayerData data)
    {
        await using var command = dataSource.CreateCommand("UPDATE players SET data = $2::jsonb, updated_at = now() WHERE id = $1");
        command.Parameters.AddWithValue(playerId);
        command.Parameters.AddWithValue(JsonSerializer.Serialize(data, json));
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>postgres://user:pass@host:port/db?sslmode=require → Npgsql 형식. 이미 Npgsql 형식이면 그대로.</summary>
    public static string ToNpgsqlConnectionString(string value)
    {
        if (value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) is false
            && value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) is false)
            return value;

        var uri = new Uri(value);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null,
            SslMode = SslMode.Require,
        };

        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (parts.Length == 2 && parts[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase)
                && Enum.TryParse<SslMode>(parts[1], true, out var mode))
                builder.SslMode = mode;
        }

        return builder.ConnectionString;
    }
}
