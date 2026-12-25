#!/usr/bin/env sh
# Фіксація поведінки для рефакторингу: знімає «зліпок» результатів до змін і звіряє з ним після.
# Рефакторинг не має збільшити кількість попереджень збірки й не має зменшити кількість зелених тестів.
#
#   sh tools/behavior-lock.sh snapshot   — зняти зліпок (один раз, на чистому коді перед першою хвилею)
#   sh tools/behavior-lock.sh verify     — перезібрати й перевірити та звірити зі зліпком (ворота кожної хвилі)
#
# Шари: build (попередження збірки AgentCommunication.slnx), test (dotnet test: усі проєкти зелені, пройдених тестів не менше).
# Вибір шарів: LAYERS="build" sh tools/behavior-lock.sh verify
#
# Зліпок лежить у `.behavior-baseline/` (у .gitignore).
# Збірка йде в окремий каталог артефактів поза репозиторієм, щоб не заважати запущеній утиліті (вона блокує DLL).

set -u

MODE="${1:-}"
ROOT=$(cd "$(dirname "$0")/.." && pwd)

BASELINE="$ROOT/.behavior-baseline"
# Робоча тека — окрема для кожного checkout (за хешем шляху), щоб паралельні сесії в різних worktree
# не перезаписували одна одній артефакти збірки.
ROOT_KEY=$(printf '%s' "$ROOT" | cksum | cut -d' ' -f1)
WORK="${TMPDIR:-${TEMP:-/tmp}}/agentcomm-behavior-lock-$ROOT_KEY"
ARTIFACTS="$WORK/artifacts"
LAYERS="${LAYERS:-build test}"
SOLUTION="$ROOT/AgentCommunication.slnx"

FAILED=""

say() { printf '%s\n' "$*"; }
fail() { FAILED="$FAILED $1"; say "FAIL [$1] $2"; }
has_layer() { case " $LAYERS " in *" $1 "*) return 0 ;; *) return 1 ;; esac; }

layer_build() {
  dotnet build "$SOLUTION" --no-incremental --artifacts-path "$ARTIFACTS" > "$WORK/build.log" 2>&1
  if [ $? -ne 0 ]; then
    fail build "збірка впала, див. $WORK/build.log"
    grep -E ' error ' "$WORK/build.log" | sort -u | head -20
    return
  fi
  grep -E ' warning ' "$WORK/build.log" | grep -v 'NU19' | sed -E 's/\([0-9]+,[0-9]+\)//' | LC_ALL=C sort -u > "$WORK/warnings.txt"
  wc -l < "$WORK/warnings.txt" | tr -d ' ' > "$WORK/warning-count.txt"
  if [ "$MODE" = "snapshot" ]; then
    cp "$WORK/warning-count.txt" "$BASELINE/warning-count.txt"
    say "saved [build] попереджень: $(cat "$WORK/warning-count.txt")"
    return
  fi
  before=$(cat "$BASELINE/warning-count.txt" 2>/dev/null || echo 0)
  now=$(cat "$WORK/warning-count.txt")
  if [ "$now" -gt "$before" ]; then
    fail build "попереджень стало більше: $before → $now, див. $WORK/warnings.txt"
  else
    say "ok   [build] попереджень: $before → $now"
  fi
}

# Сума «Passed: N» з підсумкових рядків усіх тестових проєктів (`Passed!  - Failed: 0, Passed: 12, …`).
count_passed_tests() {
  grep -E 'Passed!|Пройдено' "$WORK/test.log" | sed -nE 's/.*(Passed|Пройдено): *([0-9]+).*/\2/p' \
    | awk '{ sum += $1 } END { print sum + 0 }'
}

layer_test() {
  dotnet test "$SOLUTION" --artifacts-path "$ARTIFACTS" --logger "console;verbosity=minimal" > "$WORK/test.log" 2>&1
  if [ $? -ne 0 ]; then
    fail test "тести червоні, див. $WORK/test.log"
    tail -30 "$WORK/test.log"
    return
  fi
  now=$(count_passed_tests)
  if [ "$MODE" = "snapshot" ]; then
    printf '%s\n' "$now" > "$BASELINE/passed-count.txt"
    say "saved [test] пройдено тестів: $now"
    return
  fi
  before=$(cat "$BASELINE/passed-count.txt" 2>/dev/null || echo 0)
  if [ "$now" -lt "$before" ]; then
    fail test "зелених тестів стало менше: $before → $now, див. $WORK/test.log"
  else
    say "ok   [test] тести зелені, пройдено: $before → $now"
  fi
}

case "$MODE" in
  snapshot|verify) ;;
  *) say "Використання: sh tools/behavior-lock.sh snapshot|verify   (шари: LAYERS=\"$LAYERS\")"; exit 2 ;;
esac

if [ ! -f "$SOLUTION" ]; then
  say "Немає $SOLUTION — зліпок поки неможливий."
  exit 2
fi

mkdir -p "$WORK"
[ "$MODE" = "snapshot" ] && mkdir -p "$BASELINE"
trap 'exit 130' INT TERM HUP
say "Режим: $MODE; шари: $LAYERS; зліпок: $BASELINE"

for layer in build test; do
  has_layer "$layer" && "layer_$layer"
done

if [ "$MODE" = "snapshot" ]; then
  git -C "$ROOT" rev-parse HEAD > "$BASELINE/commit.txt" 2>/dev/null || say "git-коміту ще немає — commit.txt не записано"
  say "Зліпок знято з коміту $(cat "$BASELINE/commit.txt" 2>/dev/null || echo '?')"
fi

if [ -n "$FAILED" ]; then
  say "ПІДСУМОК: не пройдено —$FAILED"
  exit 1
fi
say "ПІДСУМОК: усі шари пройдено"
exit 0
