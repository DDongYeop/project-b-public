# 구글 시트 → CSV 동기화

게임 데이터(`Assets/Data/Table/*.csv`)를 구글 시트에서 편집한다. 탭 하나 = CSV 하나 (탭 이름 = 파일 이름).

- 시트: [project-b 데이터 테이블](https://docs.google.com/spreadsheets/d/1Q62U5XEuYI4tRqU7q-O05av9SwXgudLj6sm0WJmddt8/edit)
- 시트 공유는 **"링크가 있는 모든 사용자 · 뷰어"** 여야 한다 (CSV 내보내기 주소로 읽기 때문).
- 모든 셀이 "일반 텍스트" 서식이라 `true`, `0.30` 같은 값이 그대로 CSV로 나온다. 새 탭을 만들면 전체 선택 → 서식 → 숫자 → 일반 텍스트로 맞출 것.

## 가져오는 방법

| 방법 | 언제 | 결과 |
|---|---|---|
| Unity 메뉴 **Tools > Project B > Table > Pull From Google Sheets** | 바로 확인하고 싶을 때 | 로컬 CSV가 바뀌고 테이블 검사 결과가 뜬다. 커밋은 직접 |
| GitHub Actions **Sync Google Sheets** (매시간 자동, Actions 탭에서 수동 실행 가능) | 자동 반영 | 바뀐 게 있으면 `SHEETS_BRANCH`에 커밋 |
| `Tools/SheetSync/pull.sh` | 터미널에서 | Unity 메뉴와 같음 (curl, jq 필요) |

## 자동 업로드 브랜치

저장소 Settings → Secrets and variables → Actions → Variables 의 `SHEETS_BRANCH`

- 없으면 `data/sheets`: 매번 "최신 main + 시트 변경"으로 맞춰서 강제 푸시. 확인 후 main에 합친다.
- `main`: main 위에 바로 커밋.
- Actions가 올린 커밋은 다른 워크플로(공개 미러 등)를 실행하지 않는다. 다음 수동 푸시 때 함께 반영된다.

## 새 테이블(탭) 추가

1. 시트에 탭 추가 (탭 이름 = CSV 파일 이름, 확장자 없이), 서식을 일반 텍스트로.
2. 탭 주소의 `gid=숫자`를 확인해 `config.json`의 `tables`에 `{ "sheet": "탭이름", "gid": 숫자 }` 추가.
3. 코드 쪽 `[Table("탭이름.csv")]` 데이터 클래스 추가.
