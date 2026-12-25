---
name: agentcomm-review
description: Review AgentCommunication code against the project's rules by running the agentcomm-reviewer agent — architecture (A*), code-style (S*) and testing (T*) — then report or fix the violations. Use when asked to review, check style, or audit a folder/file set in this repository.
argument-hint: "Files or folders to review; add --fix to apply fixes"
user-invocable: true
---

# Рев'ю за правилами проєкту

## Вхід

```text
$ARGUMENTS
```

## 1. Обсяг

- Задано файли/папки — беремо їх.
- Не задано і є git — змінені файли: `git status --porcelain` + `git diff --name-only`.
- Не задано і git немає — запитай, що рев'ювити (або весь `src/`, якщо людина так скаже).

Для великого обсягу (> 25 файлів) розбий на частини за проєктами чи зрізами і запусти кількох `agentcomm-reviewer`
паралельно (до 4) в одному повідомленні.

Рівень: `agentcomm-reviewer` за замовчуванням на Sonnet (правила за чеклістом). Порядок заявок, межа з Telegram, сесія й
секрети — окремому рев'юеру з `model: opus`.

## 2. Запуск

Агенту `agentcomm-reviewer` передай:

```text
Файли: <шляхи>
Режим: changed-code | full-audit
Контекст: <що це за зміна, 1–2 речення; "рефакторинг" — якщо зміна не мала міняти поведінку; або "аудит існуючого коду">
```

Не передавай свої припущення про порушення — рев'юер має читати код сам.

## 3. Результат

- Згрупуй знахідки за принципом і файлом, найважливіші — архітектурні (`A*`), потім `S*`, потім `T*`.
- Без `--fix` — покажи звіт і запитай, чи виправляти.
- З `--fix` — виправ (сам для дрібного, `agentcomm-implementer` для великого), потім ворота
  `sh tools/gates.sh` і повторне рев'ю зачеплених файлів.
  Фіксеру давай список знахідок `file:line — Fix` і не більше ~15 знахідок на агента (розмір — O9 в
  `docs/engineering/orchestration.md`); модуль цілком він не перечитує.
