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
| `POST /player/shop/buy` `{ ItemId }` | 상점 구매 (골드 → 카드, Shop 탭) |
| `POST /player/reset` · `/player/cheat` `{ Command }` | 개발 환경에서만 |

- `/player/*`는 `Authorization: Bearer {Token}` 필요.
- 판정 실패도 HTTP 200 + `IsSuccess: false` + `Error`(이유) + 최신 `Data`로 응답한다.
- 같은 플레이어의 요청은 한 번에 하나씩 처리한다 (연타로 재화가 두 번 바뀌지 않게).

## 공유 코드 규칙

`ProjectB.Server.csproj`의 Shared 항목은 Unity 파일을 그대로 컴파일한다.
이 파일들에는 **UnityEngine·UniTask를 쓰지 말 것**:
`PlayerRules.cs`, `PlayerData.cs`, `IGameTables.cs`, `ApiResponse.cs`, `CardData.cs`, `SkillData.cs`, `StageData.cs`, `ShopData.cs`, `TableAttributes.cs`

## 설정

| 키 | 개발 | 운영 |
|---|---|---|
| `Auth:SigningKey` | appsettings.Development.json의 개발용 키 | **환경 변수 `Auth__SigningKey`로 반드시 지정** (32자 이상). 비어 있으면 서버가 시작하지 않는다 |
| `Game:AllowCheats` | true | false |
| `Database:SqlitePath` | projectb.db | (안 씀) |
| `Database:PostgresConnectionString` | 비움 → SQLite | Neon 등의 `postgres://...` 주소. 있으면 PostgreSQL을 쓴다 |

## 배포 (Google Cloud Run + Neon PostgreSQL)

둘 다 무료 한도 안에서 시작할 수 있다. 사용자가 없을 때는 서버가 꺼져 있다가(min 0) 요청이 오면 켜진다 (첫 요청이 몇 초 느릴 수 있음).

### 처음 한 번: 직접 할 일

1. **Neon** (https://neon.tech) 가입 → 프로젝트 만들기
   - 데이터베이스 두 개를 만든다: `projectb_dev`, `projectb_live` (또는 브랜치 두 개)
   - 각각의 연결 주소(`postgres://...?sslmode=require`)를 복사해 둔다. 표는 서버가 처음 켜질 때 만든다.
2. **Google Cloud** (https://console.cloud.google.com) 프로젝트 만들기
   - 결제 계정 연결 (Cloud Run은 무료 한도가 있어도 결제 계정이 필요하다)
   - API 사용 설정: **Cloud Run Admin API**, **Artifact Registry API**
   - IAM > 서비스 계정 만들기 (예: `github-deploy`), 역할: **Cloud Run 관리자**, **Artifact Registry 관리자**, **서비스 계정 사용자**
   - 그 서비스 계정 > 키 > JSON 키 만들기 → 파일 내용을 복사
3. **GitHub 저장소** Settings > Secrets and variables > Actions
   - Variables: `GCP_PROJECT_ID` (프로젝트 ID), 필요하면 `GCP_REGION` (기본 서울 `asia-northeast3`)
   - Secrets: `GCP_SA_KEY` (JSON 키 내용), `SERVER_SIGNING_KEY` (32자 이상 무작위 문자열), `SERVER_DB_DEV`, `SERVER_DB_LIVE` (Neon 주소)

### 배포

Actions > **Deploy Server** > Run workflow > `dev` 또는 `live`.
끝나면 실행 요약에 서버 주소가 나온다 (`https://projectb-server-dev-xxxx.run.app`).

- `dev`: 치트·초기화 허용 (DEV·QA 빌드용)
- `live`: 치트 꺼짐

그 주소를 `Assets/Scripts/Local/PlayerData/ServerConfig.cs`의 `DevUrl` / `QAUrl` / `LiveUrl`에 넣으면
해당 빌드가 서버를 쓴다 (비어 있으면 로컬 저장).

### 로컬에서 이미지 확인 (Docker가 있을 때)

```
docker build -f Server/Dockerfile -t projectb-server .
docker run -p 8080:8080 -e Auth__SigningKey=0123456789abcdef0123456789abcdef projectb-server
```

## 남은 일

- Google Play 게임즈 / Apple 로그인 (지금은 기기 ID 게스트 로그인)
