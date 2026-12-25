#!/usr/bin/env sh
# Перенесення файлів C# у теки-підкейси (A2) без агента: `git mv`, простір імен за текою (S3), оновлення `using`
# у всьому рішенні. Вміст файлів, крім рядків `namespace` і `using`, не змінюється.
#
#   sh tools/move-to-subcase.sh <план>             — виконати план
#   sh tools/move-to-subcase.sh <план> --dry-run   — лише перевірити план і показати, що зміниться
#   sh tools/move-to-subcase.sh <план> --no-prune  — не прибирати зайві `using` через `dotnet format`
#
# План — текстовий файл, рядок на файл: «старий шлях», пробіл або табуляція, «новий шлях» (від кореня репозиторію,
# без пробілів у шляхах). Порожні рядки і рядки з `#` пропускаються. Тести переносяться тим самим планом.
#
# Скрипт додає `using` із запасом (усі нові простори імен замість старого), а зайві прибирає `dotnet format`
# (IDE0005). Після нього — збірка і `sh tools/behavior-lock.sh verify` на воротах хвилі.
#
# Код виходу: 0 — виконано, 1 — план хибний, 2 — помилка виклику.

set -eu

ROOT=$(cd "$(dirname "$0")/.." && pwd)
PLAN="${1:-}"
MODE="${2:-}"
SOLUTION="AgentCommunication.slnx"

if [ -z "$PLAN" ] || [ ! -f "$PLAN" ]; then
  echo "Виклик: sh tools/move-to-subcase.sh <план> [--dry-run | --no-prune]" >&2
  exit 2
fi

PLAN=$(cd "$(dirname "$PLAN")" && pwd)/$(basename "$PLAN")
cd "$ROOT"

WORK=$(mktemp -d)
trap 'rm -rf "$WORK"' EXIT
MOVES="$WORK/moves"
RENAMES="$WORK/namespace-renames"
CHANGED="$WORK/changed"
# «Новий шлях → простір імен, з якого файл виїхав»: перенесеному файлу потрібні using на колишніх сусідів.
ORIGINS="$WORK/origins"
: > "$ORIGINS"

tr -d '\r' < "$PLAN" | awk 'NF >= 2 && $1 !~ /^#/ { print $1 "\t" $2 }' > "$MOVES"

# Простір імен за шляхом теки: src/AgentCommunication.X/A/B/File.cs → AgentCommunication.X.A.B.
namespace_of_path() {
  dirname "$1" | sed -E 's#^(src|tests)/##; s#/#.#g'
}

namespace_of_file() {
  grep -m1 -E '^namespace [A-Za-z0-9_.]+;' "$1" | tr -d '\r' | sed -E 's/^namespace ([A-Za-z0-9_.]+);.*/\1/'
}

check_plan() {
  failures=0
  while IFS="$(printf '\t')" read -r old new; do
    if [ ! -f "$old" ]; then echo "[ПЛАН] немає файла: $old"; failures=$((failures + 1)); fi
    if [ -e "$new" ]; then echo "[ПЛАН] ціль уже існує: $new"; failures=$((failures + 1)); fi
  done < "$MOVES"
  duplicates=$(cut -f2 "$MOVES" | LC_ALL=C sort | uniq -d)
  if [ -n "$duplicates" ]; then echo "[ПЛАН] одна ціль для кількох файлів: $duplicates"; failures=$((failures + 1)); fi
  [ "$failures" -eq 0 ]
}

# Пари «старий простір імен → новий» для файлів C#, що переїжджають.
collect_namespace_renames() {
  while IFS="$(printf '\t')" read -r old new; do
    case "$old" in *.cs) ;; *) continue ;; esac
    old_namespace=$(namespace_of_file "$old")
    new_namespace=$(namespace_of_path "$new")
    if [ -n "$old_namespace" ] && [ "$old_namespace" != "$new_namespace" ]; then
      printf '%s\t%s\n' "$old_namespace" "$new_namespace"
      printf '%s\t%s\n' "$new" "$old_namespace" >> "$ORIGINS"
    fi
  done < "$MOVES" | LC_ALL=C sort -u > "$RENAMES"
}

move_files() {
  while IFS="$(printf '\t')" read -r old new; do
    mkdir -p "$(dirname "$new")"
    git mv "$old" "$new"
    case "$new" in *.cs)
      new_namespace=$(namespace_of_path "$new")
      sed -i -E "0,/^namespace [A-Za-z0-9_.]+;/s//namespace $new_namespace;/" "$new"
    esac
  done < "$MOVES"
}

# Старий простір імен «живий», якщо в його теці лишилися файли: тоді старий `using` зберігається поруч із новими.
append_alive_namespaces() {
  cut -f1 "$RENAMES" | LC_ALL=C sort -u | while IFS= read -r old_namespace; do
    # Тека проєкту має крапки в назві (`src/AgentCommunication.Domain`), тому шлях будується від теки проєкту, а не `tr '.' '/'`.
    for project in src/*/ tests/*/; do
      project_name=$(basename "$project")
      case "$old_namespace" in
        "$project_name") rest="" ;;
        "$project_name".*) rest=$(printf '%s' "${old_namespace#"$project_name".}" | tr '.' '/') ;;
        *) continue ;;
      esac
      folder="${project%/}/$rest"
      if [ -d "$folder" ] && [ -n "$(find "$folder" -maxdepth 1 -type f -name '*.cs' | head -1)" ]; then
        printf '%s\t%s\n' "$old_namespace" "$old_namespace"
      fi
    done
  done >> "$RENAMES"
}

# Один прохід awk на файл: замінити `using Старий;` на нові, файлам зі старого простору імен (і тим, що з нього
# виїхали) додати нові простори імен сусідів, блок `using` відсортувати. Файл переписується лише за зміни.
rewrite_usings() {
  # Кандидати — лише файли, де згадано старий простір імен, і перенесені: окремий процес на кожен файл рішення
  # у Windows триває хвилинами.
  cut -f1 "$RENAMES" | LC_ALL=C sort -u > "$WORK/old-namespaces"
  {
    find src tests -type f \( -name '*.cs' -o -name '*.razor' \) ! -path '*/bin/*' ! -path '*/obj/*' \
      ! -path '*/Migrations/*' | tr '\n' '\0' | xargs -0 grep -l -F -f "$WORK/old-namespaces" || true
    cut -f1 "$ORIGINS"
  } | LC_ALL=C sort -u > "$WORK/candidates"

  while IFS= read -r file; do
    # Порожній чи відсутній результат (перерваний запуск, зниклий тимчасовий каталог) не має затерти файл.
    if ! awk -v renames="$RENAMES" -v origins="$ORIGINS" -f "$WORK/rewrite.awk" "$file" > "$WORK/rewritten" \
      || [ ! -s "$WORK/rewritten" ]; then
      echo "[ПОМИЛКА] не вдалося переписати using у $file — зупинка" >&2
      exit 1
    fi
    if cmp -s "$file" "$WORK/rewritten"; then continue; fi
    # Щойно перенесений файл може коротко тримати вотчер індексу чи антивірус (Windows) — кілька спроб.
    attempt=1
    until cat "$WORK/rewritten" 2>/dev/null > "$file"; do
      if [ "$attempt" -ge 10 ]; then
        echo "[ПОМИЛКА] файл $file заблоковано — зупинка" >&2
        exit 1
      fi
      attempt=$((attempt + 1))
      sleep 1
    done
    printf '%s\n' "$file" >> "$CHANGED"
  done < "$WORK/candidates"
}

write_rewrite_program() {
  cat > "$WORK/rewrite.awk" <<'AWK'
BEGIN {
  while ((getline line < renames) > 0) {
    split(line, pair, "\t")
    targets[pair[1]] = targets[pair[1]] " " pair[2]
  }
  while ((getline line < origins) > 0) {
    split(line, pair, "\t")
    if (pair[1] == ARGV[1]) origin = pair[2]
  }
}
function add_using(name) {
  if (name == own || name in wanted) return
  wanted[name] = 1
  order[++count] = name
}
function add_targets(old,    parts, total, index_) {
  total = split(targets[old], parts, " ")
  for (index_ = 1; index_ <= total; index_++) add_using(parts[index_])
}
function sort_key(name) { return (name ~ /^System(\.|$)/ ? "0" : "1") name }
function print_usings(    i, j, held) {
  for (i = 2; i <= count; i++) {
    held = order[i]
    for (j = i - 1; j >= 1 && sort_key(order[j]) > sort_key(held); j--) order[j + 1] = order[j]
    order[j + 1] = held
  }
  for (i = 1; i <= count; i++) print "using " order[i] ";" ending
  if (count > 0 && had_usings == 0) print ending
}
{ lines[NR] = $0 }
END {
  is_razor = (FILENAME ~ /\.razor$/)
  for (row = 1; row <= NR; row++) {
    text = lines[row]; sub(/\r$/, "", text)
    if (text ~ /^namespace [A-Za-z0-9_.]+;/) { own = text; sub(/^namespace /, "", own); sub(/;.*/, "", own) }
  }
  ending = (lines[1] ~ /\r$/) ? "\r" : ""
  if (is_razor) {
    for (row = 1; row <= NR; row++) {
      text = lines[row]; sub(/\r$/, "", text)
      name = text; sub(/^@using /, "", name)
      if (text ~ /^@using [A-Za-z0-9_.]+$/ && name in targets) {
        total = split(targets[name], parts, " ")
        for (item = 1; item <= total; item++) print "@using " parts[item] ending
      } else print lines[row]
    }
    exit
  }
  first = 0; last = 0; touched = 0
  for (row = 1; row <= NR; row++) {
    text = lines[row]; sub(/\r$/, "", text)
    if (text ~ /^using [A-Za-z0-9_.]+;$/) {
      if (first == 0) first = row
      last = row
      name = text; sub(/^using /, "", name); sub(/;$/, "", name)
      if (name in targets) { add_targets(name); touched = 1 } else add_using(name)
    } else if (first > 0 && text != "") break
    else if (first == 0 && text ~ /^namespace /) break
  }
  had_usings = (first > 0)
  before = count
  for (old in targets) {
    is_inside = (own == old || index(own, old ".") == 1 || origin == old)
    if (is_inside) add_targets(old)
  }
  if (count > before) touched = 1
  if (touched == 0) { for (row = 1; row <= NR; row++) print lines[row]; exit }
  start = had_usings ? first : 1
  for (row = 1; row < start; row++) print lines[row]
  print_usings()
  for (row = (had_usings ? last + 1 : 1); row <= NR; row++) print lines[row]
}
AWK
}

# Зайві using називає компілятор (IDE0005): `dotnet format` їх у цьому рішенні не прибирає. Діагностика вимкнена,
# тому на час збірки її піднято до попередження в `.editorconfig`; звітує вона лише з увімкненою XML-документацією
# і лише про перший рядок блоку сусідніх зайвих using — звідси цикл «збірка → видалити → збірка».
# Рядки видаляються тільки у файлах, які змінив цей скрипт.
MAX_PRUNE_ROUNDS=12

prune_unused_usings() {
  if [ ! -s "$CHANGED" ]; then return; fi
  root_windows=$(pwd -W 2>/dev/null || pwd)
  cp .editorconfig "$WORK/editorconfig-backup"
  trap 'cat "$WORK/editorconfig-backup" > .editorconfig; rm -rf "$WORK"' EXIT
  printf '\n[*.cs]\ndotnet_diagnostic.IDE0005.severity = warning\n' >> .editorconfig

  round=0
  while [ "$round" -lt "$MAX_PRUNE_ROUNDS" ]; do
    round=$((round + 1))
    dotnet build "$SOLUTION" --no-incremental -p:GenerateDocumentationFile=true \
      --artifacts-path "$WORK/artifacts" > "$WORK/build.log" 2>&1 || true
    if grep -q ' error ' "$WORK/build.log"; then
      grep ' error ' "$WORK/build.log" | sed -E 's/ \[.*//' | LC_ALL=C sort -u | head -20
      echo "[УВАГА] збірка після перенесення має помилки — зайві using прибрано не всі"
      break
    fi
    grep 'warning IDE0005' "$WORK/build.log" | sed -E 's/\(([0-9]+),[0-9]+\): warning.*/\t\1/' | tr '\\' '/' \
      | awk -F '\t' -v root="$root_windows/" '{ sub(root, "", $1); print $1 "\t" $2 }' | LC_ALL=C sort -u \
      | awk -F '\t' 'NR == FNR { changed[$1] = 1; next } $1 in changed' "$CHANGED" - > "$WORK/unused"
    if [ ! -s "$WORK/unused" ]; then break; fi
    cut -f1 "$WORK/unused" | LC_ALL=C sort -u | while IFS= read -r file; do
      lines=$(awk -F '\t' -v target="$file" '$1 == target { printf "%sd;", $2 }' "$WORK/unused")
      sed -i "$lines" "$file"
    done
  done

  cat "$WORK/editorconfig-backup" > .editorconfig
  trap 'rm -rf "$WORK"' EXIT
  echo "Раундів прибирання зайвих using: $round"
  strip_leading_blank_lines
}

# Файл без власних using отримує блок «using + порожній рядок»; коли прибирання видаляє всі ці using, порожній
# рядок лишається першим у файлі. Прибираємо його лише у файлах, які змінив цей скрипт.
strip_leading_blank_lines() {
  while IFS= read -r file; do
    if [ -f "$file" ]; then
      sed -i '1{/^\r\{0,1\}$/d}' "$file"
    fi
  done < "$CHANGED"
}

remove_empty_folders() {
  cut -f1 "$MOVES" | xargs -n1 dirname | LC_ALL=C sort -ur | while IFS= read -r folder; do
    while [ -d "$folder" ] && [ -z "$(ls -A "$folder")" ]; do
      rmdir "$folder"
      folder=$(dirname "$folder")
    done
  done
}

if ! check_plan; then
  exit 1
fi
collect_namespace_renames

if [ "$MODE" = "--dry-run" ]; then
  echo "Файлів до перенесення: $(wc -l < "$MOVES" | tr -d ' ')"
  echo "Зміни просторів імен:"
  sed 's/\t/ → /' "$RENAMES"
  exit 0
fi

: > "$CHANGED"
write_rewrite_program
move_files
append_alive_namespaces
rewrite_usings
remove_empty_folders
if [ "$MODE" != "--no-prune" ]; then
  prune_unused_usings
fi

echo "Перенесено файлів: $(wc -l < "$MOVES" | tr -d ' ')"
echo "Просторів імен змінено: $(cut -f1 "$RENAMES" | LC_ALL=C sort -u | wc -l | tr -d ' ')"
echo "Файлів з оновленими using: $(wc -l < "$CHANGED" | tr -d ' ')"
echo "Далі: збірка, sh tools/check-structure.sh --summary, sh tools/behavior-lock.sh verify"
