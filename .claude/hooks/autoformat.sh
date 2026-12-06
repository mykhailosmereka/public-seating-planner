# Event: PostToolUse, matcher: Edit|Write
# Formats the edited file with the repo's own tooling:
#   *.cs                                  -> dotnet format whitespace (.editorconfig, CRLF)
#   src/frontend/**/*.{ts,tsx,js,jsx,...} -> ESLint --fix of the file's workspace package
#                                            (apps/web, packages/ui: eslint.config.js), then Prettier
#   src/frontend/**/*.{css,html,json,md}  -> Prettier (src/frontend/.prettierrc, .prettierignore)
# Full style/analyzer formatting needs a project load and is too slow per edit; it stays in
# `dotnet cake --target=lint`. Never blocks the tool call: failures are reported on stderr only.
set -uo pipefail

INPUT="$(cat)"
FILE_PATH="$(printf '%s' "$INPUT" | python3 -c '
import json, sys
try:
    print(json.load(sys.stdin).get("tool_input", {}).get("file_path", ""))
except Exception:
    print("")
' 2>/dev/null)"

[ -n "$FILE_PATH" ] && [ -f "$FILE_PATH" ] || exit 0

ROOT="${CLAUDE_PROJECT_DIR:-$(git -C "$(dirname "$FILE_PATH")" rev-parse --show-toplevel 2>/dev/null)}"
[ -n "$ROOT" ] || exit 0
ROOT="$(cd "$ROOT" && pwd -P)"
ABS="$(cd "$(dirname "$FILE_PATH")" && pwd -P)/$(basename "$FILE_PATH")"
case "$ABS" in "$ROOT"/*) REL="${ABS#"$ROOT"/}" ;; *) exit 0 ;; esac

case "$REL" in
  */bin/*|*/obj/*|*/node_modules/*|*/dist/*|*/Migrations/*) exit 0 ;;
esac

case "$REL" in
  *.cs)
    command -v dotnet >/dev/null 2>&1 || exit 0
    (cd "$ROOT" && dotnet format whitespace . --folder --include "$REL" >&2) \
      || echo "autoformat: dotnet format failed for $REL" >&2
    ;;
  src/frontend/*.ts|src/frontend/*.tsx|src/frontend/*.js|src/frontend/*.jsx|src/frontend/*.mjs|src/frontend/*.cjs|\
  src/frontend/*.css|src/frontend/*.html|src/frontend/*.json|src/frontend/*.md)
    FRONTEND="$ROOT/src/frontend"
    FILE="${REL#src/frontend/}"
    [ -d "$FRONTEND/node_modules" ] || exit 0
    # Prefer the Linux Node from nvm on WSL; the Windows node on PATH can't run Linux bindings.
    # shellcheck disable=SC1091
    [ -s "$HOME/.nvm/nvm.sh" ] && . "$HOME/.nvm/nvm.sh" >/dev/null 2>&1
    command -v node >/dev/null 2>&1 || exit 0
    cd "$FRONTEND" || exit 0
    # ESLint --fix first (code fixes), then Prettier has the last word on layout.
    # ESLint lives in each workspace package (apps/*, packages/*), not in the workspace root.
    case "$FILE" in
      *.css|*.html|*.json|*.md) ;;
      apps/*/*|packages/*/*)
        PKG="$(printf '%s' "$FILE" | cut -d/ -f1-2)"
        [ -f "$PKG/node_modules/eslint/bin/eslint.js" ] \
          && { (cd "$PKG" && node node_modules/eslint/bin/eslint.js --fix --no-warn-ignored "${FILE#"$PKG"/}" >&2) \
            || true; } # remaining lint errors are reported by `pnpm lint`; don't fail the edit
        ;;
    esac
    [ -f node_modules/prettier/bin/prettier.cjs ] \
      && { node node_modules/prettier/bin/prettier.cjs --write --log-level warn "$FILE" >&2 \
        || echo "autoformat: prettier failed for $REL" >&2; }
    ;;
esac

exit 0
