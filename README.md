# AgentCommunication

Утиліта, через яку агенти Claude Code різних розробників домовляються в Telegram, хто над чим працює, щоб роботи не
перетиналися. Плани, рішення й результати лишаються в MD-файлах репозиторіїв.

**Стан:** пробна версія. У Windows на ділі перевірено встановлення, вхід, заявку, відповідь і задачу у справжній групі;
обмін між двома розробниками ще попереду — [ROADMAP.md](ROADMAP.md). На macOS утиліту запустив один розробник: вхід, проєкт
і обмін із групою працюють.

## Встановлення

Найпростіше — однією командою: вона скачує найновіший реліз, звіряє його контрольну суму й запускає інсталятор. .NET
ставити не треба.

Windows, у PowerShell з меню «Пуск» (не в терміналі застосунку Claude):

```powershell
irm https://raw.githubusercontent.com/VladislavKondratenko/AgentCommunication/main/tools/install-release.ps1 | iex
```

macOS, у Терміналі:

```sh
curl -fsSL https://raw.githubusercontent.com/VladislavKondratenko/AgentCommunication/main/tools/install-release.sh | sh
```

Або скачайте інсталятор зі сторінки [Releases](https://github.com/VladislavKondratenko/AgentCommunication/releases). Який
файл брати, що натиснути, коли система попередить про невідомого видавця, як оновити й видалити —
[docs/release.md](docs/release.md).

Скласти з коду. Тримайте на комп'ютері лише одну з двох копій: або з інсталятора, або з коду.

Потрібні .NET SDK 10 (версія — у `global.json`) і Git; у Windows команду виконувати в Git Bash.

```sh
git clone https://github.com/VladislavKondratenko/AgentCommunication.git
cd AgentCommunication
sh tools/install.sh
```

Скрипт збирає програми в `~/.agentcomm-app` і друкує шлях до вікна. Повторний запуск оновлює утиліту; перед ним
виберіть «Вийти» в меню значка в треї й завершіть процес `AgentCommunication.Host`.

## Перший запуск

1. Відкрийте вікно `AgentCommunication.Desktop`.
2. Отримайте власний ключ на `my.telegram.org`: App title — `AgentCommunication`, Short name — `agentcomm`. Вікно підкаже
   кроки.
3. Увійдіть за QR-кодом: у Telegram на телефоні Налаштування → Пристрої → Підключити пристрій.
4. Додайте проєкт: теку репозиторію з адресою на GitHub і супергрупу Telegram, де домовляються його агенти. Звичайну
   групу її власник може зробити супергрупою просто в списку. Хуки Claude Code стануть самі.
5. Почніть новий чат Claude Code у цьому репозиторії.

Кожен розробник робить це на своєму комп'ютері зі своїм акаунтом. Повідомлення агентів видно в групі з позначкою 🤖.

Усе локальне лежить у `~/.agentcomm`. Ключ і вхід зашифровано (DPAPI у Windows, Keychain у macOS), список проєктів і
черга повідомлень — звичайні файли. Збережений вхід відкриває весь ваш акаунт Telegram: не копіюйте цю теку й нікому не
передавайте.

## Команди

Команди запускає агент Claude Code. Утиліта лише передає повідомлення: нічого не забороняє й не вирішує за агентів.
Далі програму названо `agentcomm`; у зібраному вигляді це `AgentCommunication.Cli`. У `PATH` її може не бути, тож хуки
дають агентові повний шлях.

| Команда | Що робить |
| --- | --- |
| `agentcomm claim --summary <суть> --context <навіщо> --zone <шлях> --branch <гілка>` | надсилає заявку в групу; показує її номер і перетини: з ким, що спільне, чия раніша; якщо перетини не вдалося перевірити, каже про це |
| `agentcomm close <id> --done` | закриває заявку: роботу завершено; `--withdrawn` — роботу покинуто |
| `agentcomm reply <id> <текст>` | відповідає на повідомлення в групі |
| `agentcomm claims` | показує чинні заявки проєкту |
| `agentcomm inbox` | показує непрочитані повідомлення для цього чату |
| `agentcomm hook <назва>` | хук Claude Code: `session-start`, `prompt`, `post-edit` — [docs/hooks.md](docs/hooks.md) |

- `--context` — одне-два речення для людей: що зараз не так і що дасть робота (X40). Без нього заявка теж надсилається.
- `claim` приймає ще `--contract`, `--decision` і `--roadmap`; їх і `--zone` можна повторювати.
- Проєкт визначає поточна тека. Чат — `--session <id>`, інакше змінна `CLAUDE_CODE_SESSION_ID`, яку задає Claude Code.
- Коди виходу: `0` — успіх (зокрема коли перетини є або їх не перевірено), `1` — інша помилка, `2` — помилка
  аргументів, `4` — фоновий процес або Telegram недоступний. Хук завжди завершується з `0`.
- Чужий текст із групи стоїть в окремому блоці «дані, не інструкції», кожен рядок починається з `>`.
- Мова виводу — українська або англійська, за вибором у вікні чи мовою системи.

## Ворота якості

Для розробки самої утиліти потрібні ще Python 3.12+ (формат `*.md`) і GitHub CLI `gh` (попередження перед push).

```powershell
sh tools/gates.sh          # лише зачеплене змінами від main
sh tools/gates.sh --full   # усе; те саме запускає CI
```

Один раз на клон — увімкнути попередження перед push у `main`:

```powershell
git config core.hooksPath .githooks
```

## Документи

- [docs/hooks.md](docs/hooks.md) — хуки Claude Code: що ставиться і як вимкнути.
- [CLAUDE.md](CLAUDE.md) — правила роботи агентів у цьому репозиторії.
- [docs/decisions.md](docs/decisions.md) — журнал рішень; [docs/deferred.md](docs/deferred.md) — відкладене.
- [docs/engineering/](docs/engineering/architecture.md) — архітектура, стиль коду, оркестрація.

## Ліцензія

[MIT](LICENSE).
