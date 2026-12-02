#!/usr/bin/env bash
# 구글 시트 → CSV (Tools/SheetSync/config.json 기준). GitHub Actions와 로컬 공용.
# Unity 안에서는 메뉴 Tools > Project B > Table > Pull From Google Sheets 가 같은 일을 한다.
#
# 필요: curl, jq
# 사용: Tools/SheetSync/pull.sh           # 바뀐 파일 이름을 출력
# 종료 코드: 0 성공 / 1 실패 (시트 공유 안 됨, 네트워크 오류 등 — 이때는 파일을 하나도 바꾸지 않는다)

set -euo pipefail

ROOT="$(git -C "$(dirname "$0")" rev-parse --show-toplevel)"
CONFIG="$ROOT/Tools/SheetSync/config.json"

SHEET_ID="$(jq -r '.spreadsheetId' "$CONFIG")"
OUT_DIR="$ROOT/$(jq -r '.outputDir' "$CONFIG")"
TMP_DIR="$(mktemp -d)"
trap 'rm -rf "$TMP_DIR"' EXIT

# 1) 전부 받아서 검사 (하나라도 실패하면 아무것도 쓰지 않는다)
while IFS=$'\t' read -r SHEET GID; do
    URL="https://docs.google.com/spreadsheets/d/${SHEET_ID}/export?format=csv&gid=${GID}"
    FILE="$TMP_DIR/$SHEET.csv"
    CONTENT_TYPE="$(curl -sSL --fail --max-time 30 -o "$FILE" -w '%{content_type}' "$URL")" || {
        echo "✗ $SHEET: 받기 실패 ($URL)" >&2
        echo "  401·403이면 시트 공유를 '링크가 있는 사람은 보기 가능'으로 설정하세요." >&2
        exit 1
    }
    if [[ "$CONTENT_TYPE" == *text/html* ]] || head -c 20 "$FILE" | grep -q '^[[:space:]]*<'; then
        echo "✗ $SHEET: CSV 대신 웹페이지가 왔습니다. 시트 공유를 '링크가 있는 사람은 보기 가능'으로 설정하세요." >&2
        exit 1
    fi
    # BOM 제거, CRLF → LF, 끝 줄바꿈 하나
    perl -0pi -e 's/^\xEF\xBB\xBF//; s/\r\n?/\n/g; s/\n*\z/\n/' "$FILE"
    if [ "$(head -1 "$FILE" | tr -d '[:space:]')" = "" ]; then
        echo "✗ $SHEET: 첫 줄(헤더)이 비어 있습니다." >&2
        exit 1
    fi
done < <(jq -r '.tables[] | [.sheet, (.gid|tostring)] | @tsv' "$CONFIG")

# 2) 바뀐 것만 반영
mkdir -p "$OUT_DIR"
CHANGED=0
for FILE in "$TMP_DIR"/*.csv; do
    NAME="$(basename "$FILE")"
    if ! cmp -s "$FILE" "$OUT_DIR/$NAME"; then
        cp "$FILE" "$OUT_DIR/$NAME"
        echo "바뀜: $NAME"
        CHANGED=$((CHANGED + 1))
    fi
done

echo "완료: 바뀐 테이블 ${CHANGED}개"
