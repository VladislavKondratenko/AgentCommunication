"""Перевірник формату markdown-документів проєкту (`docs/`, `.claude/` і `*.md` кореня).

Ловить те, що ламає рендер у GitHub, VS Code і застосунку Claude, хоча текст «на око» правильний:
- MD1 — рядок таблиці має іншу кількість клітинок, ніж заголовок (найчастіше: неекранований `|` у тексті,
  як-от `|Δ|`; у GFM `|` ділить клітинку навіть усередині `` `коду` `` — пиши `\\|`);
- MD2 — рядок-роздільник таблиці не з `---` / `:--` / `--:` / `:-:`;
- MD3 — таблиця одразу після абзацу без порожнього рядка (рендериться як текст);
- MD4 — незакритий блок коду ```;
- MD5 — пропуск рівня заголовка (`#` → `###`).

Запуск з кореня репозиторію: `python tools/check_markdown.py [шляхи...] [--summary]`.
Без шляхів перевіряє `docs/`, `.claude/` і `*.md` кореня. Лише стандартна бібліотека Python 3.12+. Код виходу: 0 — чисто, 1 — є знахідки,
2 — помилка аргументів.
"""

import argparse
import re
import sys
from collections.abc import Iterable, Iterator
from dataclasses import dataclass
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parent.parent
DEFAULT_ROOTS = ("docs", ".claude")
SKIPPED_DIRECTORY_NAMES = frozenset({".venv", "__pycache__", "node_modules", "bin", "obj", ".git"})
FENCE_PATTERN = re.compile(r"^\s{0,3}(```|~~~)")
DELIMITER_CELL_PATTERN = re.compile(r"^:?-{3,}:?$")
HEADING_PATTERN = re.compile(r"^(#{1,6})\s")
MAX_SNIPPET_LENGTH = 90


@dataclass(frozen=True, slots=True)
class Finding:
    """Одна знахідка: файл, рядок, правило й повідомлення українською."""

    path: Path
    line: int
    rule: str
    message: str


def split_cells(row: str) -> list[str]:
    """Ділить рядок таблиці за правилами GFM: `\\|` не ділить, крайні `|` необов'язкові."""
    cells: list[str] = []
    current: list[str] = []
    escaped = False
    for char in row.strip():
        if escaped:
            current.append(char)
            escaped = False
        elif char == "\\":
            current.append(char)
            escaped = True
        elif char == "|":
            cells.append("".join(current))
            current = []
        else:
            current.append(char)
    cells.append("".join(current))
    if cells and not cells[0].strip():
        cells = cells[1:]
    if cells and not cells[-1].strip():
        cells = cells[:-1]
    return [cell.strip() for cell in cells]


def is_table_row(line: str) -> bool:
    """Рядок, схожий на рядок таблиці: починається з `|`."""
    return line.lstrip().startswith("|")


def is_delimiter_row(line: str) -> bool:
    """Рядок-роздільник під заголовком таблиці (`|---|:--:|`)."""
    cells = split_cells(line)
    return bool(cells) and all(set(cell) <= set(":- ") and "-" in cell for cell in cells)


def shorten(text: str) -> str:
    """Обрізає рядок для повідомлення."""
    text = text.strip()
    return text if len(text) <= MAX_SNIPPET_LENGTH else text[: MAX_SNIPPET_LENGTH - 1] + "…"


def check_table(path: Path, lines: list[str], start: int) -> tuple[list[Finding], int]:
    """Перевіряє таблицю з заголовком у рядку `start`; повертає знахідки й індекс рядка після таблиці."""
    findings: list[Finding] = []
    header_cells = split_cells(lines[start])
    delimiter_cells = split_cells(lines[start + 1])
    if start > 0 and lines[start - 1].strip() and not is_table_row(lines[start - 1]):
        findings.append(Finding(path, start + 1, "MD3", "перед таблицею потрібен порожній рядок"))
    if any(not DELIMITER_CELL_PATTERN.match(cell.replace(" ", "")) for cell in delimiter_cells):
        findings.append(Finding(path, start + 2, "MD2", f"роздільник має бути з `---`: {shorten(lines[start + 1])}"))
    expected = len(header_cells)
    for index, line in enumerate([lines[start], lines[start + 1]]):
        actual = len(split_cells(line))
        if actual != expected and index == 1:
            findings.append(Finding(path, start + 2, "MD1", f"роздільник: {actual} клітинок, заголовок: {expected}"))
    end = start + 2
    while end < len(lines) and is_table_row(lines[end]):
        actual = len(split_cells(lines[end]))
        if actual != expected:
            message = f"{actual} клітинок замість {expected} (неекранований `|`?): {shorten(lines[end])}"
            findings.append(Finding(path, end + 1, "MD1", message))
        end += 1
    return findings, end


def check_lines(path: Path, lines: list[str]) -> Iterator[Finding]:
    """Усі знахідки одного документа."""
    in_fence = False
    fence_start = 0
    previous_level = 0
    index = 0
    while index < len(lines):
        line = lines[index]
        if FENCE_PATTERN.match(line):
            in_fence = not in_fence
            fence_start = index
            index += 1
            continue
        if in_fence:
            index += 1
            continue
        heading = HEADING_PATTERN.match(line)
        if heading:
            level = len(heading.group(1))
            if previous_level and level > previous_level + 1:
                yield Finding(path, index + 1, "MD5", f"заголовок рівня {level} після рівня {previous_level}")
            previous_level = level
        has_next = index + 1 < len(lines)
        if is_table_row(line) and has_next and is_delimiter_row(lines[index + 1]):
            findings, index = check_table(path, lines, index)
            yield from findings
            continue
        index += 1
    if in_fence:
        yield Finding(path, fence_start + 1, "MD4", "блок коду не закрито")


def check_file(path: Path) -> list[Finding]:
    """Знахідки одного файлу."""
    text = path.read_text(encoding="utf-8")
    return list(check_lines(path, text.splitlines()))


def iterate_markdown_files(paths: Iterable[Path]) -> Iterator[Path]:
    """Усі `*.md` у переданих файлах і каталогах, без службових каталогів."""
    for path in paths:
        if path.is_file():
            yield path
            continue
        for candidate in sorted(path.rglob("*.md")):
            if not SKIPPED_DIRECTORY_NAMES.intersection(candidate.parts):
                yield candidate


def resolve_default_paths() -> list[Path]:
    """Каталоги за замовчуванням і `*.md` кореня репозиторію."""
    roots = [REPO_ROOT / name for name in DEFAULT_ROOTS if (REPO_ROOT / name).exists()]
    return [*sorted(REPO_ROOT.glob("*.md")), *roots]


def format_finding(finding: Finding) -> str:
    """`шлях:рядок: [правило] повідомлення` відносно кореня репозиторію."""
    try:
        shown = finding.path.resolve().relative_to(REPO_ROOT)
    except ValueError:
        shown = finding.path
    return f"{shown.as_posix()}:{finding.line}: [{finding.rule}] {finding.message}"


def main(argv: list[str] | None = None) -> int:
    """Точка входу CLI."""
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description="Перевірка формату markdown (таблиці, блоки коду, заголовки).")
    parser.add_argument("paths", nargs="*", type=Path, help="файли або каталоги; без них — типові каталоги")
    parser.add_argument("--summary", action="store_true", help="лише кількість знахідок за файлами")
    arguments = parser.parse_args(argv)
    missing = [path for path in arguments.paths if not path.exists()]
    if missing:
        print(f"Немає шляхів: {', '.join(map(str, missing))}", file=sys.stderr)
        return 2
    paths = arguments.paths or resolve_default_paths()
    findings = [finding for path in iterate_markdown_files(paths) for finding in check_file(path)]
    if arguments.summary:
        counts: dict[Path, int] = {}
        for finding in findings:
            counts[finding.path] = counts.get(finding.path, 0) + 1
        for path, count in sorted(counts.items(), key=lambda item: -item[1]):
            print(f"{count:5d}  {format_finding(Finding(path, 0, '', '')).split(':')[0]}")
    else:
        for finding in findings:
            print(format_finding(finding))
    print(f"Знахідок: {len(findings)}", file=sys.stderr)
    return 1 if findings else 0


if __name__ == "__main__":
    sys.exit(main())
