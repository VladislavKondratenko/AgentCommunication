#!/usr/bin/env sh
# Збирає утиліту й кладе всі програми в одну теку: Host має лежати поруч із Cli і Desktop, інакше хуки не стануть (X28).
# Запуск із кореня репозиторію (Windows — Git Bash, macOS — термінал), потрібен .NET SDK 10:
#   sh tools/install.sh           — у ~/.agentcomm-app
#   sh tools/install.sh <тека>    — в іншу теку
# Повторний запуск оновлює. Проєкти, ліміти й вхід у Telegram лежать окремо, в ~/.agentcomm, їх скрипт не чіпає.
set -eu

root_dir=$(cd "$(dirname "$0")/.." && pwd)
cd "$root_dir"
target=${1:-"$HOME/.agentcomm-app"}

for project in Host Cli Desktop; do
  echo "==> AgentCommunication.$project"
  if ! dotnet publish "src/AgentCommunication.$project" -c Release -o "$target" --nologo -v quiet; then
    echo "Не вдалося. Якщо утиліта зараз працює, виберіть «Вийти» в меню значка в треї й завершіть AgentCommunication.Host, тоді повторіть." >&2
    exit 1
  fi
done

suffix=""
case "$(uname -s)" in
  MINGW* | MSYS* | CYGWIN*) suffix=.exe ;;
esac
echo "Готово. Вікно: $target/AgentCommunication.Desktop$suffix"
