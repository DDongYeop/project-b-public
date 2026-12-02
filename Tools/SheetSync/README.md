# 구글 시트 → CSV + C# 데이터 클래스

게임 데이터는 구글 시트에서 편집한다. 탭 하나 = CSV 하나 + C# 클래스 하나.

- 시트: [project-b 데이터 테이블](https://docs.google.com/spreadsheets/d/1Q62U5XEuYI4tRqU7q-O05av9SwXgudLj6sm0WJmddt8/edit)
- 시트 공유는 **"링크가 있는 모든 사용자 · 뷰어"** 여야 한다 (CSV 내보내기 주소로 읽기 때문).
- 모든 셀은 "일반 텍스트" 서식 (`true`, `0.30`이 그대로 나오도록). 새 탭도 전체 선택 → 서식 → 숫자 → 일반 텍스트.

## 탭 형식

| 행 | 내용 | 예 |
|---|---|---|
| 1 | 컬럼 이름 = C# 필드 이름 | `Id`, `Rarity`, `UnlockStageId` |
| 2 | 타입 | `ref:Skill`, `CardRarity`, `int` |
| 3 | 설명 (C# 주석이 됨, 비워도 됨) | `해금 스테이지 (0 = 처음부터)` |
| 4~ | 데이터 | |

CSV(`Assets/Data/Table/{탭}.csv`)에는 1행과 4행~만 들어간다. 2·3행은 C# 생성에만 쓴다.

### 2행 타입

| 쓰는 법 | 결과 |
|---|---|
| `int` `float` `bool` `string` `byte` `long` `double` `short` | 그 타입 |
| enum 이름 (대문자로 시작, 예: `SkillType`) | 그 enum. enum 자체는 코드에 직접 정의 |
| `ref:탭이름` (예: `ref:Skill`) | `int` + `[TableRef(typeof(SkillData))]` → 없는 Id면 테이블 검사 에러 |
| `uid:타입` (예: `uid:StatType`) | 이 컬럼이 조회 키 (`[UID]`). 이름이 `Id`인 컬럼은 자동으로 키 |
| 뒤에 `=기본값` (예: `int=-1`, `float=1`, `float=-inf`, `DamageType=Normal`) | 칸이 비었을 때 값 |

## C# 클래스 (한 파일)

필드는 클래스 파일 안의 **구역**에만 자동으로 써진다. 구역 밖은 건드리지 않는다.

```csharp
[Table("Card.csv")]
public class CardData : ITableValidatable
{
    // <sheet-sync tab="Card"> 구글 시트에서 자동 생성 — 이 사이는 직접 고치지 말 것
    [TableRef(typeof(SkillData))] public int Id;     // ← 여기는 시트에서 만든다
    ...
    // </sheet-sync>

    public string Validate() { ... }                 // ← 여기는 직접 쓴다 (그대로 유지)
}
```

- 클래스 파일 위치는 `config.json`의 `classFile`. 없으면 `defaultClassDir/{클래스}.cs`에 **새로 만든다**.
- 클래스 이름은 기본 `{탭}Data`. 다르게 하려면 `className`.
- 구역 시작·끝 줄을 지우면 그 탭은 에러로 멈춘다 (아무 파일도 바꾸지 않음). 다시 넣으면 된다.
- `ProjectSetting`처럼 Key,Value 형식인 탭은 `"kind": "keyvalue"` (2·3행 없음, C# 생성 안 함).

## 가져오는 방법

| 방법 | 결과 |
|---|---|
| Unity 메뉴 **Tools > Project B > Table > Pull From Google Sheets** | CSV·C#이 바뀌고, 컴파일 후 테이블 검사 결과가 뜬다. 커밋은 직접 |
| GitHub Actions **Sync Google Sheets** (매시간 자동, Actions 탭에서 수동 실행) | 바뀌면 `SHEETS_BRANCH`(기본 `data/sheets`)에 커밋 |
| 터미널 `dotnet run --project Tools/SheetSync/Cli -- .` | Unity 메뉴와 같음 (.NET 8 SDK 필요) |

변환 코드는 하나(`Assets/Scripts/Editor/SheetSync/SheetSyncCore.cs`)를 Unity와 Actions가 같이 쓴다.
탭 하나라도 형식이 틀리면(타입 줄 누락, 구역 없음 등) **아무 파일도 바꾸지 않고** 에러만 알려 준다.

## 자동 업로드 브랜치

저장소 Settings → Secrets and variables → Actions → Variables 의 `SHEETS_BRANCH`

- 없으면 `data/sheets`: 매번 "최신 main + 시트 변경"으로 맞춰서 강제 푸시. 확인 후 main에 합친다.
- `main`: main 위에 바로 커밋.
- Actions가 올린 커밋은 다른 워크플로(공개 미러 등)를 실행하지 않는다.
- C# 필드가 바뀐 커밋은 Unity에서 컴파일되는지 확인하고 합칠 것 (Actions는 Unity 컴파일을 못 한다).

## 새 테이블(탭) 추가

1. 시트에 탭 추가: 1행 이름, 2행 타입, 3행 설명. 서식은 일반 텍스트.
2. 탭 주소의 `gid=숫자`를 `config.json`의 `tables`에 `{ "sheet": "탭이름", "gid": 숫자 }`로 추가.
3. 가져오면 `Assets/Scripts/Data/{탭}Data.cs`가 생긴다. 조회 함수(`GlobalInfoStorage.Getters.cs`)·검사 코드는 필요하면 구역 밖에 직접 추가.
