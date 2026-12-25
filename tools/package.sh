#!/usr/bin/env sh
# Збирає інсталятор для поточної ОС через Velopack (X31): .NET усередині, підпису немає. Нічого не встановлює.
# Запуск із кореня репозиторію (Windows — Git Bash, macOS — термінал), потрібен .NET SDK 10:
#   sh tools/package.sh <версія> <тека>         — під процесор цього комп'ютера
#   sh tools/package.sh <версія> <тека> <RID>   — win-x64, osx-arm64 або osx-x64
# Версія — без «v»: 0.1.0 або пробна 0.1.0-beta.1. Те саме запускає .github/workflows/release.yml.
set -eu

# Назва пакунка — це й тека встановлення (%LocalAppData%\AgentCommunication, AgentCommunication.app). Повний шлях до Cli
# записано в хуках Claude Code, тож зміна назви зламала б їх у всіх, хто вже встановив.
pack_id=AgentCommunication
main_program=AgentCommunication.Desktop
icon_dir=src/AgentCommunication.Desktop/Assets

if [ $# -lt 2 ] || [ $# -gt 3 ]; then
  echo "Використання: sh tools/package.sh <версія> <тека> [win-x64|osx-arm64|osx-x64]" >&2
  exit 2
fi
version=$1
output_dir=$2

if ! printf '%s\n' "$version" | grep -Eq '^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z]+(\.[0-9A-Za-z]+)*)?$'; then
  echo "Версія має бути на кшталт 0.1.0 або 0.1.0-beta.1, а не: $version" >&2
  exit 2
fi

case "$(uname -s)" in
  MINGW* | MSYS* | CYGWIN*)
    system=win
    default_rid=win-x64
    ;;
  Darwin)
    system=osx
    case "$(uname -m)" in
      arm64) default_rid=osx-arm64 ;;
      *) default_rid=osx-x64 ;;
    esac
    ;;
  *)
    echo "Інсталятори збираються лише у Windows і macOS (X19)." >&2
    exit 2
    ;;
esac
rid=${3:-$default_rid}
case "$system:$rid" in
  win:win-x64 | osx:osx-arm64 | osx:osx-x64) ;;
  *)
    echo "На цій системі не можна зібрати $rid." >&2
    exit 2
    ;;
esac

mkdir -p "$output_dir"
output_dir=$(cd "$output_dir" && pwd)
# Windows-програмам і людині потрібен шлях C:/..., а не внутрішній шлях Git Bash.
[ "$system" = osx ] || output_dir=$(cygpath -m "$output_dir")
cd "$(dirname "$0")/.."

# Окрема тимчасова тека: складання не чіпає bin/obj репозиторію, і в пакунок не потрапить нічого від старих збірок.
work_dir=$(mktemp -d)
trap 'rm -rf "$work_dir"' EXIT
publish_dir="$work_dir/publish"

# --- Програми -------------------------------------------------------------------------------------------------------
# Усі три — в одну теку: вікно й команди шукають Host поруч із собою, а Host пише в хуки шлях до Cli поруч із собою.
for project in Host Cli Desktop; do
  echo "==> AgentCommunication.$project $version ($rid)"
  dotnet publish "src/AgentCommunication.$project" -c Release -r "$rid" --self-contained true -p:Version="$version" \
    --artifacts-path "$work_dir/artifacts" -o "$publish_dir" --nologo -v quiet
done

# --- Пакунок --------------------------------------------------------------------------------------------------------
# Без portable-архіву: у ньому шлях до програм залежить від того, куди його розпакували, а macOS узагалі запускає таку
# копію з випадкової теки, — шлях у хуках перестав би діяти.
set -- --packId "$pack_id" --packTitle "$pack_id" --packAuthors "$pack_id" --packVersion "$version" \
  --packDir "$publish_dir" --runtime "$rid" --outputDir "$output_dir" --noPortable --delta None

if [ "$system" = osx ]; then
  channel=$rid
  # Номери в Info.plist — лише цифри; повна версія лежить у файлі самого Velopack.
  plain_version=${version%%-*}
  plist="$work_dir/Info.plist"
  # Власний файл, бо створений Velopack не має CFBundleLocalizations. Файл із --icon Velopack кладе в
  # Contents/Resources під його власною назвою, і CFBundleIconFile має її повторювати.
  cat > "$plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key>
  <string>$pack_id</string>
  <key>CFBundleIdentifier</key>
  <string>com.agentcommunication.desktop</string>
  <key>CFBundleVersion</key>
  <string>$plain_version</string>
  <key>CFBundleShortVersionString</key>
  <string>$plain_version</string>
  <key>CFBundlePackageType</key>
  <string>APPL</string>
  <key>CFBundleExecutable</key>
  <string>$main_program</string>
  <key>CFBundleIconFile</key>
  <string>icon.icns</string>
  <key>CFBundleDevelopmentRegion</key>
  <string>en</string>
  <key>CFBundleLocalizations</key>
  <array>
    <string>uk</string>
    <string>en</string>
  </array>
  <key>NSPrincipalClass</key>
  <string>NSApplication</string>
  <key>NSHighResolutionCapable</key>
  <true/>
</dict>
</plist>
PLIST
  # «-» — тимчасовий (ad-hoc) підпис без сертифіката. Без цього параметра Velopack не підписує .app зовсім, а підписати
  # заздалегідь не можна: він додає в .app свої файли, і підпис став би недійсним.
  set -- "$@" --mainExe "$main_program" --plist "$plist" --icon "$icon_dir/icon.icns" --signAppIdentity -
else
  channel=win
  set -- "$@" --mainExe "$main_program.exe" --icon "$icon_dir/icon.ico"
fi

echo "==> Velopack"
dotnet tool restore
dotnet vpk --yes --skip-updates pack "$@" --channel "$channel"

# --- Файли для оновлення з вікна (X42) ------------------------------------------------------------------------------
# Програма шукає в релізі releases.<канал>.json і пакунок, названий у ньому. Реліз спільний для всіх систем, тож однакові
# назви пакунків затерли б один одного: назва не для Windows має містити канал.
feed="$output_dir/releases.$channel.json"
set -- "$output_dir/$pack_id-$version"*-full.nupkg
package=$1
if [ $# -ne 1 ] || [ ! -f "$package" ] || ! grep -q "$(basename "$package")" "$feed"; then
  echo "Файли оновлення не складено: $feed" >&2
  exit 1
fi
case "$channel:$(basename "$package")" in
  win:* | *"-$channel-full.nupkg") ;;
  *)
    echo "У назві пакунка немає каналу $channel: $package" >&2
    exit 1
    ;;
esac

# --- Перевірка вмісту -----------------------------------------------------------------------------------------------
if [ "$system" = osx ]; then
  installer="$output_dir/$pack_id-$channel-Setup.pkg"
  pkgutil --expand-full "$installer" "$work_dir/expanded"
  app=$(find "$work_dir/expanded" -type d -name "$pack_id.app" | head -n 1)
  programs="$app/Contents/MacOS"
  suffix=""
  codesign --verify --deep --strict "$app"
  plutil -lint "$app/Contents/Info.plist"
  icon_name=$(plutil -extract CFBundleIconFile raw "$app/Contents/Info.plist")
  if ! cmp -s "$icon_dir/icon.icns" "$app/Contents/Resources/$icon_name"; then
    echo "У пакунку немає значка $icon_name" >&2
    exit 1
  fi
else
  installer="$output_dir/$pack_id-$channel-Setup.exe"
  # tar із самої Windows читає zip; unzip у Git Bash є не скрізь (на GitHub Actions немає).
  mkdir "$work_dir/expanded"
  "$(cygpath -u "$SYSTEMROOT")/System32/tar.exe" -xf "$package" \
    -C "$(cygpath -w "$work_dir/expanded")"
  programs="$work_dir/expanded/lib/app"
  suffix=.exe
fi

for name in Desktop Host Cli; do
  for file in "AgentCommunication.$name$suffix" "uk/AgentCommunication.$name.resources.dll"; do
    if [ ! -f "$programs/$file" ]; then
      echo "У пакунку немає $file" >&2
      exit 1
    fi
  done
done
# Скіл Claude Code (X32): без нього утиліта відмовиться підключати агентів.
if [ ! -f "$programs/skill/SKILL.md" ]; then
  echo "У пакунку немає skill/SKILL.md" >&2
  exit 1
fi
# Запуск саме з пакунка: ловить зіпсований підпис і нестачу файлів .NET. --help не звертається до фонового процесу.
"$programs/AgentCommunication.Cli$suffix" --help > /dev/null

echo "Готово: $installer"
