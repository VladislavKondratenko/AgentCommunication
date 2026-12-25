#!/usr/bin/env sh
# Перевірка структури C#-коду, якої не робить компілятор: теки-підкейси (A2) і простір імен за текою (S3).
# Лише читає файли, нічого не збирає — можна запускати будь-коли.
#
#   sh tools/check-structure.sh            — усі перевірки по src/ і tests/
#   sh tools/check-structure.sh --summary  — лише кількості
#
# Код виходу: 0 — порушень немає, 1 — є.

set -u

ROOT=$(cd "$(dirname "$0")/.." && pwd)
SUMMARY="${1:-}"
# A2: понад стільки файлів у загальній теці — зріз треба ділити на підкейси.
MAX_FILES_IN_GENERIC_FOLDER=10
GENERIC_FOLDERS="Services Models Builders Handlers Helpers Utils Common"

cd "$ROOT" || exit 2

# Каталогів src/ і tests/ у новому репозиторії ще може не бути — перевіряємо лише наявні.
roots() {
  for dir in src tests; do
    [ -d "$dir" ] && printf '%s\n' "$dir"
  done
}

sources() {
  roots | xargs -I{} find {} -type f -name '*.cs' ! -path '*/bin/*' ! -path '*/obj/*' | LC_ALL=C sort
}

FOUND_A2=$(mktemp)
FOUND_S3=$(mktemp)
trap 'rm -f "$FOUND_A2" "$FOUND_S3"' EXIT

# A2. Загальні теки, у яких зібралося забагато файлів (лише файли безпосередньо в теці).
for name in $GENERIC_FOLDERS; do
  [ -d src ] || break
  find src -type d -name "$name" ! -path '*/bin/*' ! -path '*/obj/*' | LC_ALL=C sort | while IFS= read -r folder; do
    count=$(find "$folder" -maxdepth 1 -type f -name '*.cs' | wc -l | tr -d ' ')
    if [ "$count" -gt "$MAX_FILES_IN_GENERIC_FOLDER" ]; then
      printf '%s [A2] %s файлів у загальній теці — поділити зріз на підкейси\n' "$folder" "$count"
    fi
  done
done > "$FOUND_A2"

# S3. Простір імен файла має відповідати шляху теки: src/AgentCommunication.X/A/B/File.cs → AgentCommunication.X.A.B;
# Один прохід grep по всіх файлах: окремий процес на файл у Windows триває хвилинами.
sources | tr '\n' '\0' | xargs -0 grep -H -m1 -E '^namespace [A-Za-z0-9_.]+;' | tr -d '\r' \
  | awk -F: '{
      file = $1
      declared = $2
      sub(/^namespace /, "", declared)
      sub(/;.*$/, "", declared)
      expected = file
      sub(/\/[^\/]*$/, "", expected)
      sub(/^(src|tests)\//, "", expected)
      gsub(/\//, ".", expected)
      if (declared != expected) {
        printf "%s [S3] простір імен %s, за текою має бути %s\n", file, declared, expected
      }
    }' > "$FOUND_S3"

count_a2=$(wc -l < "$FOUND_A2" | tr -d ' ')
count_s3=$(wc -l < "$FOUND_S3" | tr -d ' ')

if [ "$SUMMARY" != "--summary" ]; then
  cat "$FOUND_A2" "$FOUND_S3"
fi
printf 'Підсумок: A2 (загальні теки) — %s, S3 (простір імен) — %s\n' "$count_a2" "$count_s3"

[ "$count_a2" -eq 0 ] && [ "$count_s3" -eq 0 ]
