# project-b 게임 서버

ASP.NET Core (.NET 8). 플레이어 데이터(진행도·재화·카드·덱)의 **판정과 저장**을 맡는다.
게임 규칙은 Unity 코드의 `PlayerRules.cs`를 **그대로 컴파일**해서 쓴다 → 클라이언트와 서버가 같은 규칙.

```
Unity (ServerPlayerApi) ──HTTP──▶ ProjectB.Server ──▶ PlayerRules (Unity와 같은 파일) ──▶ DB
                                        └── 게임 테이블: Assets/Data/Table/*.csv (빌드 때 복사)
```

## 로컬에서 실행

필요: .NET 8 SDK (`~/.dotnet/dotnet`에 설치돼 있으면 그걸 써도 됨)

```
dotnet run --project Server/ProjectB.Server
```

- 주소: http://localhost:5080 (확인: http://localhost:5080/health)
- DB: `Server/ProjectB.Server/projectb.db` (SQLite 파일. 지우면 초기화)
- 개발 환경(Development)에서는 치트·초기화 API가 열려 있다.

Unity에서: 메뉴 **Tools > Project B > Server > Use Local Server** 를 켜고 플레이.
끄면 서버 없이 로컬 저장(save.json)으로 동작한다.

## API

| 요청 | 내용 |
|---|---|
| `POST /auth/guest` `{ "DeviceId" }` | 게스트 로그인 → `{ Token, PlayerId }` (같은 기기 = 같은 플레이어) |
| `GET /player` | 최신 플레이어 데이터 (처음이면 시작 카드 지급) |
| `POST /player/stage-clear` `{ StageId, Turn }` | 클리어 기록 + 보상 (잠긴 스테이지면 거절) |
| `POST /player/cards/upgrade` `{ CardId }` | 카드 레벨업 (카드·골드 부족이면 거절) |
| `POST /player/deck` `{ SlotIndex, CardId }` | 덱 교체 |
| `POST /player/reset` · `/player/cheat` `{ Command }` | 개발 환경에서만 |

- `/player/*`는 `Authorization: Bearer {Token}` 필요.
- 판정 실패도 HTTP 200 + `IsSuccess: false` + `Error`(이유) + 최신 `Data`로 응답한다.
- 같은 플레이어의 요청은 한 번에 하나씩 처리한다 (연타로 재화가 두 번 바뀌지 않게).

## 공유 코드 규칙

`ProjectB.Server.csproj`의 Shared 항목은 Unity 파일을 그대로 컴파일한다.
이 파일들에는 **UnityEngine·UniTask를 쓰지 말 것**:
`PlayerRules.cs`, `PlayerData.cs`, `IGameTables.cs`, `ApiResponse.cs`, `CardData.cs`, `SkillData.cs`, `StageData.cs`, `TableAttributes.cs`

## 설정

| 키 | 개발 | 운영 |
|---|---|---|
| `Auth:SigningKey` | appsettings.Development.json의 개발용 키 | **환경 변수 `Auth__SigningKey`로 반드시 지정** (32자 이상). 비어 있으면 서버가 시작하지 않는다 |
| `Game:AllowCheats` | true | false |
| `Database:SqlitePath` | projectb.db | (배포 단계에서 PostgreSQL로 교체 예정) |

## 남은 일 (다음 단계)

- PostgreSQL 저장소 + 배포 (Cloud Run 등) + Dockerfile + Actions 배포
- 빌드별 서버 주소 (`Assets/Scripts/Local/PlayerData/ServerConfig.cs`의 DEV·QA·LIVE)
- Google Play 게임즈 / Apple 로그인
