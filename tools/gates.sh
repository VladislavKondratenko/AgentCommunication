#!/usr/bin/env sh
# Ворота якості одним викликом (X15): вибіркові — за змінами від гілки `main`, повні — з `--full`.
# Запуск з кореня репозиторію або worktree в Git Bash:
#   sh tools/gates.sh                 — вибіркові: лише ворота частин, яких торкнулися зміни (коміти гілки,
#                                       незакомічене й нові файли відносно merge-base з main)
#   sh tools/gates.sh --full          — повні: усе, що в CLAUDE.md «Ворота якості»; те саме запускає CI
#   sh tools/gates.sh --base <ref>    — інша база порівняння замість main
#   sh tools/gates.sh --dry-run       — лише показати, що запуститься
# Вихід 0 — усе зелене; 1 — є червоні кроки (список наприкінці); 2 — помилка запуску.
set -u

root_dir=$(cd "$(dirname "$0")/.." && pwd)
cd "$root_dir" || exit 2

solution=AgentCommunication.slnx
full=0
dry_run=0
base=main
while [ $# -gt 0 ]; do
  case "$1" in
    --full) full=1 ;;
    --dry-run) dry_run=1 ;;
    --base) shift; base="${1:?--base потребує ref}" ;;
    *) echo "Невідомий аргумент: $1" >&2; exit 2 ;;
  esac
  shift
done

# На Windows `python3` часто є заглушкою Microsoft Store, а на Linux може не бути `python`.
python=python
command -v python >/dev/null 2>&1 || python=python3

failed=""
started=$(date +%s)

# Крок воріт: назва і команда; час кожного кроку друкується, щоб бачити, куди йдуть хвилини.
step() {
  name=$1
  shift
  echo "==> $name: $*"
  if [ "$dry_run" = 1 ]; then
    return 0
  fi
  step_start=$(date +%s)
  "$@"
  code=$?
  echo "<== $name: код $code, $(( $(date +%s) - step_start )) с"
  if [ "$code" != 0 ]; then
    failed="$failed $name"
  fi
}

changed_files() {
  # Коміти гілки й незакомічене — одним diff від merge-base; плюс нові файли поза git.
  git diff --name-only "$merge_base"
  git ls-files --others --exclude-standard
}

dotnet=0
push_warning=0
scripts=""
markdown=""

if [ "$full" = 1 ]; then
  dotnet=1
  push_warning=1
  scripts=$(ls tools/*.sh .githooks/*)
else
  # Поза конвеєром: exit усередині $(... | sort) не зупинив би скрипт, і ворота сказали б «змін немає» з кодом 0.
  merge_base=$(git merge-base "$base" HEAD) || { echo "Немає merge-base з $base" >&2; exit 2; }
  files=$(changed_files | sort -u)
  if [ -z "$files" ]; then
    echo "Змін відносно $base немає — воріт немає що запускати (повні: --full)."
    exit 0
  fi
  for file in $files; do
    case "$file" in
      *.md) markdown="$markdown $file" ;;
      src/* | tests/* | tools/CSharpStyleCheck* | Directory.*.props | global.json | nuget.config | *.slnx | .editorconfig)
        dotnet=1 ;;
      tools/*.sh | .githooks/*) scripts="$scripts $file" ;;
    esac
    case "$file" in
      tools/warn-push-main*) push_warning=1 ;;
    esac
  done
fi

# --- C# -------------------------------------------------------------------------------------------------------------
if [ "$dotnet" = 1 ]; then
  if [ "$full" = 1 ]; then
    step build dotnet build "$solution" --no-incremental -p:TreatWarningsAsErrors=true
  else
    # Інкрементна збірка: попередження — помилки, тож проєкт із попередженням не лишає виходу «актуальним».
    step build dotnet build "$solution" -p:TreatWarningsAsErrors=true
  fi
  step structure sh tools/check-structure.sh --summary
  step csharp-style dotnet run --project tools/CSharpStyleCheck --no-build -- src tests --summary
  # Рішення мале, тож тести завжди всі: вибір за проєктами не окупається.
  step tests dotnet test "$solution" --no-build --logger "console;verbosity=minimal"
fi

# --- Скрипти й документація ------------------------------------------------------------------------------------------
for script in $scripts; do
  if [ -f "$script" ]; then
    step "sh-n:$script" sh -n "$script"
  fi
done
if [ "$push_warning" = 1 ]; then
  step warn-push-main-test sh tools/warn-push-main-test.sh
fi

if [ "$full" = 1 ]; then
  step markdown "$python" tools/check_markdown.py --summary
elif [ -n "$markdown" ]; then
  existing=""
  for file in $markdown; do
    [ -f "$file" ] && existing="$existing $file"
  done
  if [ -n "$existing" ]; then
    # shellcheck disable=SC2086 # список файлів ділиться пробілами навмисно
    step markdown "$python" tools/check_markdown.py --summary $existing
  fi
fi

echo "Разом: $(( $(date +%s) - started )) с."
if [ -n "$failed" ]; then
  echo "Червоні кроки:$failed"
  exit 1
fi
echo "Усі ворота зелені."
