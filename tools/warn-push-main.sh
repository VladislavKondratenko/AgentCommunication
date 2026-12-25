#!/usr/bin/env sh
# Попередження перед push у main (X14): push у main запускає GitHub Actions і витрачає хвилини.
# Викликає git-хук .githooks/pre-push: аргументи — назва й адреса remote, stdin — рядки
# «локальний-ref локальний-sha віддалений-ref віддалений-sha».
#
# Власник репозиторію (акаунт gh = власник в адресі remote) пушить без попередження. Інший чи невідомий акаунт бачить
# попередження: у терміналі — з питанням, без термінала (IDE, агент) — лише текст, push іде далі. Це не заборона:
# захист гілок у приватному репозиторії потребує платної підписки GitHub.
set -eu

URL=${2:-}

pushes_main=false
while read -r _ _ remote_ref _; do
  if [ "$remote_ref" = refs/heads/main ]; then pushes_main=true; fi
done
if [ "$pushes_main" = false ]; then exit 0; fi

# https://github.com/ВЛАСНИК/репозиторій.git чи git@github.com:ВЛАСНИК/репозиторій.git
owner=$(printf '%s\n' "$URL" | sed -nE 's#^.*github\.com[:/]+([^/]+)/.*$#\1#p')
account=$(gh api user --jq .login 2>/dev/null) || account=""

lower() { printf '%s' "$1" | tr '[:upper:]' '[:lower:]'; }
if [ -n "$account" ] && [ "$(lower "$account")" = "$(lower "$owner")" ]; then exit 0; fi

cat >&2 <<TEXT

УВАГА: push у main від акаунта «${account:-невідомий}», а не власника репозиторію (${owner:-невідомий}).
  - Спрацює GitHub Actions: ворота якості, хвилини з місячного ліміту.
  Рішення про push у main ухвалює людина в чаті-оркестраторі (CLAUDE.md, X14). Для роботи — своя гілка.

TEXT

if [ -t 2 ] && (: </dev/tty) 2>/dev/null; then
  printf 'Продовжити push у main? [y/N] ' >&2
  read -r answer </dev/tty || answer=""
  case $answer in
    y | Y | yes | т | Т | так | Так) ;;
    *)
      echo "Push скасовано." >&2
      exit 1
      ;;
  esac
fi
