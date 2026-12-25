#!/usr/bin/env sh
# Перевірка tools/warn-push-main.sh (X14) з підставним gh, без термінала й мережі: попереджає лише про push у main не
# від власника і ніколи не зупиняє push. Запуск: sh tools/warn-push-main-test.sh (AGENTCOMM_TEST_SH=dash — іншим shell).
set -eu

ROOT=$(cd "$(dirname "$0")/.." && pwd)
SCRIPT="$ROOT/tools/warn-push-main.sh"
RUN_SH=${AGENTCOMM_TEST_SH:-sh}

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT INT TERM
failures=0

cat > "$work/gh" <<'GH'
#!/usr/bin/env sh
[ -n "${FAKE_LOGIN:-}" ] || exit 1
echo "$FAKE_LOGIN"
GH
chmod +x "$work/gh"

# $1 — назва, $2 — очікування (warn|quiet), $3 — акаунт, $4 — адреса remote, $5 — віддалений ref
check() {
  code=0
  output=$(printf 'refs/heads/x 111 %s 222\n' "$5" |
    FAKE_LOGIN="$3" PATH="$work:$PATH" "$RUN_SH" "$SCRIPT" origin "$4" 2>&1) || code=$?
  case $output in *УВАГА*) actual=warn ;; *) actual=quiet ;; esac
  if [ "$actual" = "$2" ] && [ "$code" -eq 0 ]; then
    echo "ok   $1"
  else
    echo "FAIL $1: очікувалось $2 і код 0, отримано $actual і код $code"
    failures=$((failures + 1))
  fi
}

HTTPS=https://github.com/Owner/Sample.git
check "власник, main" quiet owner "$HTTPS" refs/heads/main
check "власник, main, ssh" quiet Owner git@github.com:Owner/Sample.git refs/heads/main
check "інший акаунт, main" warn someone "$HTTPS" refs/heads/main
check "інший акаунт, main, ssh" warn someone git@github.com:Owner/Sample.git refs/heads/main
check "невідомий акаунт, main" warn "" "$HTTPS" refs/heads/main
check "інший акаунт, своя гілка" quiet someone "$HTTPS" refs/heads/feature
check "гілка з main у назві" quiet someone "$HTTPS" refs/heads/feature/main

[ "$failures" -eq 0 ] || exit 1
