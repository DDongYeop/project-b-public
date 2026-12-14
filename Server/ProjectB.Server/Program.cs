using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.IdentityModel.Tokens;
using ProjectB.Server.Auth;
using ProjectB.Server.Players;
using ProjectB.Server.Tables;

// project-b 게임 서버
//   POST /auth/guest              { "DeviceId": "..." }            → { "Token", "PlayerId" }
//   GET  /player                                                   → ApiResponse (최신 PlayerData)
//   POST /player/stage-clear      { "StageId", "Turn" }            → ApiResponse<StageReward>
//   POST /player/cards/upgrade    { "CardId" }                     → ApiResponse
//   POST /player/deck             { "SlotIndex", "CardId" }        → ApiResponse
//   POST /player/shop/buy         { "ItemId" }                     → ApiResponse<ShopPurchase>
//   POST /player/reset                                             → ApiResponse   (Game:AllowCheats일 때만)
//   POST /player/cheat            { "Command": "AddGold" }         → ApiResponse   (Game:AllowCheats일 때만)
//   GET  /health
// /player/* 는 Authorization: Bearer {Token} 필요. 판정 실패도 200 + IsSuccess=false + 최신 Data로 응답한다.

var builder = WebApplication.CreateBuilder(args);

// JSON: Unity(Newtonsoft)와 같은 모양 — 필드 포함, 이름 그대로(PascalCase), enum은 이름으로
var json = new JsonSerializerOptions
{
    IncludeFields = true,
    PropertyNamingPolicy = null,
    Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
};
builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.IncludeFields = true;
    options.SerializerOptions.PropertyNamingPolicy = null;
    options.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
});

// 게임 테이블
var tableDir = Path.Combine(AppContext.BaseDirectory, builder.Configuration["Game:TableDir"] ?? "Tables");
var tables = new ServerGameTables(tableDir);
GlobalInfoStorage.Tables = tables;
builder.Services.AddSingleton<IGameTables>(tables);

// 저장소 · 서비스
// PostgreSQL 연결 문자열이 있으면 PostgreSQL(운영), 없으면 SQLite 파일(로컬 개발)
var postgres = builder.Configuration["Database:PostgresConnectionString"];
var databasePath = builder.Configuration["Database:SqlitePath"] ?? "projectb.db";
IPlayerStore playerStore = string.IsNullOrWhiteSpace(postgres)
    ? new SqlitePlayerStore(databasePath, json)
    : new PostgresPlayerStore(postgres, json);
var databaseName = string.IsNullOrWhiteSpace(postgres) ? $"SQLite {databasePath}" : "PostgreSQL";
builder.Services.AddSingleton(playerStore);
builder.Services.AddSingleton<PlayerService>();

// 인증
var tokens = new TokenService(builder.Configuration["Auth:SigningKey"]);
builder.Services.AddSingleton(tokens);
JwtSecurityTokenHandler.DefaultMapInboundClaims = false;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = TokenService.Issuer,
        ValidAudience = TokenService.Issuer,
        IssuerSigningKey = tokens.Key,
        ClockSkew = TimeSpan.FromMinutes(2),
    };
});
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

bool allowCheats = app.Configuration.GetValue<bool>("Game:AllowCheats");
app.Logger.LogInformation("Tables: {Summary} / DB: {Db} / Cheats: {Cheats}", tables.Summary, databaseName, allowCheats);

app.MapGet("/health", () => Results.Ok(new { Status = "ok", Tables = tables.Summary }));

app.MapPost("/auth/guest", async (GuestLoginRequest request, IPlayerStore store, TokenService tokenService) =>
{
    if (string.IsNullOrWhiteSpace(request.DeviceId) || request.DeviceId.Length > 128)
        return Results.BadRequest(new { Error = "DeviceId가 필요합니다" });

    var playerId = await store.GetOrCreatePlayerIdAsync(request.DeviceId.Trim());
    return Results.Ok(new GuestLoginResponse { Token = tokenService.Issue(playerId), PlayerId = playerId });
});

var player = app.MapGroup("/player").RequireAuthorization();

player.MapGet("/", (ClaimsPrincipal user, PlayerService service) => service.GetAsync(PlayerId(user)));

player.MapPost("/stage-clear", (ClearStageRequest request, ClaimsPrincipal user, PlayerService service)
    => service.ClearStageAsync(PlayerId(user), request.StageId, request.Turn));

player.MapPost("/cards/upgrade", (UpgradeCardRequest request, ClaimsPrincipal user, PlayerService service)
    => service.UpgradeCardAsync(PlayerId(user), request.CardId));

player.MapPost("/shop/buy", (BuyShopItemRequest request, ClaimsPrincipal user, PlayerService service)
    => service.BuyShopItemAsync(PlayerId(user), request.ItemId));

player.MapPost("/deck", (SetDeckCardRequest request, ClaimsPrincipal user, PlayerService service)
    => service.SetDeckCardAsync(PlayerId(user), request.SlotIndex, request.CardId));

player.MapPost("/reset", async (ClaimsPrincipal user, PlayerService service)
    => allowCheats ? Results.Ok(await service.ResetAsync(PlayerId(user))) : Results.Forbid());

player.MapPost("/cheat", async (CheatRequest request, ClaimsPrincipal user, PlayerService service)
    => allowCheats ? Results.Ok(await service.CheatAsync(PlayerId(user), request.Command)) : Results.Forbid());

app.Run();

static string PlayerId(ClaimsPrincipal user) => user.FindFirstValue(JwtRegisteredClaimNames.Sub);

// ---------- 요청 · 응답 ----------

public class GuestLoginRequest { public string DeviceId { get; set; } }
public class GuestLoginResponse { public string Token { get; set; } public string PlayerId { get; set; } }
public class ClearStageRequest { public int StageId { get; set; } public int Turn { get; set; } }
public class UpgradeCardRequest { public int CardId { get; set; } }
public class SetDeckCardRequest { public int SlotIndex { get; set; } public int CardId { get; set; } }
public class BuyShopItemRequest { public int ItemId { get; set; } }
public class CheatRequest { public CheatCommand Command { get; set; } }
