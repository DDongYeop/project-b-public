# PROJECT B

턴제 카드 배틀 (Unity 6, 모바일 세로 화면).
덱 8장을 순서대로 순환시키며 카드로 이동·공격하고, 3줄 전장에서 줄을 바꾸거나 점프·숙이기로 적의 공격을 피한다.

## 주요 기능

- **턴제 전투**: 카드 1장 = 1턴. 행동력(웨이브 시작·매 턴·처치 시 충전)으로 카드 비용을 낸다.
- **덱 순환**: 손패 4장 + 다음 카드. 쓴 카드는 덱 맨 뒤로 가서 8장이 정해진 순서로 돈다.
- **3줄 전장**: 같은 줄의 적만 공격할 수 있다. 위로/아래로 카드로 줄을 바꾸고, 몬스터는 플레이어 줄을 따라온다.
- **회피**: 점프(붙어서 하는 공격 회피), 숙이기(멀리서 하는 공격 회피).
- **카드 수집·성장**: 카드 22장(일반·희귀·영웅·전설), 같은 카드 + 골드로 레벨업 (레벨당 피해·회복 +10%), 덱 편성 화면.
- **진행**: 스테이지 클리어 시 다음 스테이지 해금, 골드·카드 보상. 로컬 JSON 저장 (`IPlayerDataService`로 서버 교체 대비).
- **데이터 주도**: 카드·스킬·효과·스테이지·밸런스 수치는 모두 `Assets/Data/Table/*.csv`.
- **UI 코드 생성**: 화면 프리팹은 에디터 코드(`ScreenUIBuilder`, `BattleHUDBuilder`)로 만든다.
- **빌드 환경**: DEV / QA / LIVE Build Profile. LIVE에서는 `Log.Info`·`Log.Warning`이 컴파일에서 제거되고 치트 패널이 빠진다.

## 열기 전에 필요한 것

이 저장소에는 라이선스상 재배포할 수 없는 외부 에셋이 **빠져 있다.** 직접 준비해야 한다.

| 필요한 것 | 넣는 위치 | 비고 |
|---|---|---|
| Unity **6000.3.18f1** | - | Android Build Support 포함 |
| [SPUM (Soonsoon Pixel Unit Maker)](https://assetstore.unity.com/) | `Assets/SPUM/` | Asset Store 유료 에셋. **없으면 컴파일되지 않는다** (`EntityAnimator`, `SPUMUnitGenerator`가 SPUM 타입을 사용) |
| 한글 TMP 폰트 | `Assets/Assets/Font/` | 원본은 PF스타더스트. 다른 한글 폰트로 TMP Font Asset을 만들어 `UIBuildKit.FontPath`를 바꿔도 된다 |

### 준비 순서

1. Asset Store에서 SPUM을 임포트한다 (`Assets/SPUM/`).
2. 한글 폰트를 `Assets/Assets/Font/`에 넣고 TMP Font Asset(Dynamic)을 만든다. 경로가 다르면 `Assets/Scripts/Editor/UIBuildKit/UIBuildKit.cs`의 `FontPath`를 고친다.
3. 메뉴 **Tools > Project B > Build All Generated Assets** 실행 → 몬스터 프리팹, 전투 HUD, 화면 UI 프리팹이 다시 만들어진다.
4. `Assets/Assets/Scene/Battle.unity`를 열고 플레이.

## 개발용 메뉴

- **Tools > Project B > Screens > Build Prefabs**: 화면 UI 프리팹 다시 만들기
- **Tools > Project B > Save**: 저장 폴더 열기 / 저장 삭제 / (플레이 중) 골드·카드 지급, 전 스테이지 클리어
- 게임 화면 왼쪽 **치트** 버튼 (에디터·DEV·QA 빌드만): 즉시 승리, 무적, 행동력 가득 등

## 폴더

```
Assets/
  Data/Table/        CSV 데이터 (카드, 스킬, 효과, 스테이지, 설정)
  Scripts/
    Data/            테이블 로더, 데이터 클래스
    Local/
      Battle/        턴 진행, 덱 순환, 타게팅, 전장(줄)
      Skill/         스킬 순서도, 효과 실행
      Entity/        캐릭터, 스탯, 상태 효과
      Manager/       Flow, UI, Stage, PlayerData(저장·카드) 등
      UI/            화면 스크립트 (로비, 덱, HUD, 팝업)
      Log/ Cheat/    로그 래퍼, 치트
    Editor/          UI·몬스터 프리팹 생성기, 메뉴
  Plugins/UniTask/   UniTask (MIT)
```

## 라이선스

- 이 저장소의 코드·데이터: 별도 표기가 없으면 All rights reserved.
- `Assets/Plugins/UniTask`: MIT License (Cysharp, Inc.) — `Assets/Plugins/UniTask/LICENSE` 참고.
- `Assets/TextMesh Pro`: Unity TextMesh Pro 기본 리소스 (LiberationSans는 SIL OFL).
- SPUM, 폰트 등 외부 에셋은 포함하지 않으며, 각 에셋의 라이선스를 따른다.
