#!/bin/sh
# Встановлює на macOS найновіший реліз утиліти, зокрема пробний (X31, X37). Запуск у Терміналі:
#   curl -fsSL https://raw.githubusercontent.com/VladislavKondratenko/AgentCommunication/main/tools/install-release.sh | sh
# Інсталятор відкривається, лише якщо його SHA-256 збігається із сумою, яку для файлу показує GitHub.
# Скласти утиліту з коду — tools/install.sh.
set -eu

repository=VladislavKondratenko/AgentCommunication

fail() {
  echo "$1" >&2
  exit 1
}

# Значення поля в найновішому релізі, де є цей файл. GitHub віддає JSON по одному полю в рядку, а jq на macOS може не
# бути. Якщо формат зміниться, поле не знайдеться і нічого не встановиться.
read_asset_field() {
  awk -F'"' -v asset="$asset_name" -v field="$1" '
    $2 == "name" { is_asset = ($4 == asset) }
    is_asset && $2 == field { print $4; exit }
  ' "$work_dir/releases.json"
}

# Усе у функції: якщо скачування скрипта обірветься, не виконається жодна його частина.
main() {
  [ "$(uname -s)" = Darwin ] || fail "This script is for macOS. On Windows, use tools/install-release.ps1."

  # Не uname -m: у терміналі під Rosetta він каже x86_64 і на Mac з процесором Apple.
  if [ "$(sysctl -n hw.optional.arm64 2>/dev/null || echo 0)" = 1 ]; then
    asset_name=AgentCommunication-osx-arm64-Setup.pkg
  else
    asset_name=AgentCommunication-osx-x64-Setup.pkg
  fi

  # Інсталятор macOS запущеної програми не зупиняє, і далі працювала б стара версія.
  if pgrep -f 'AgentCommunication\.app/Contents' >/dev/null; then
    fail "AgentCommunication is running. Quit it from the menu bar icon, then end AgentCommunication.Host in Activity Monitor, and run the command again."
  fi

  work_dir=$(mktemp -d)
  trap 'rm -rf "$work_dir"' EXIT

  # Не /releases/latest: пробних релізів він не показує.
  curl -fsSL "https://api.github.com/repos/$repository/releases?per_page=20" -o "$work_dir/releases.json"
  digest=$(read_asset_field digest)
  url=$(read_asset_field browser_download_url)
  case "$digest" in
    sha256:?*) ;;
    *) fail "No release with $asset_name and its SHA-256 was found. Nothing was installed." ;;
  esac
  case "$url" in
    "https://github.com/$repository/releases/download/"*) ;;
    *) fail "The download address is unexpected. Nothing was installed." ;;
  esac

  echo "Downloading $url"
  curl -fL --progress-bar "$url" -o "$work_dir/$asset_name"
  actual=$(shasum -a 256 "$work_dir/$asset_name" | cut -d' ' -f1)
  [ "sha256:$actual" = "$digest" ] || fail "The SHA-256 of the downloaded file does not match GitHub. Nothing was installed."

  echo "The checksum matches. Follow the steps of the installer, then close it."
  # Не `sudo installer`: він запускає програму після встановлення від root, і дані лягли б у чужий профіль.
  open -W "$work_dir/$asset_name"
}

main "$@"
