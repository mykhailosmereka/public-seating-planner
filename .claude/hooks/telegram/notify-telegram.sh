#!/usr/bin/env bash
# Event: Notification, matcher: permission_prompt|idle_prompt
# Sends to Telegram when TELEGRAM_BOT_TOKEN/TELEGRAM_CHAT_ID are set; otherwise falls back to a
# desktop notification for the platform the hook runs on:
#   WSL                         -> notify-send (WSLg), else a Windows toast via powershell.exe
#   Windows (Git Bash/MSYS/Cygwin) -> Windows toast via powershell.exe
#   Linux                       -> notify-send
#   macOS                       -> osascript
# The variables come from the environment or from ~/.claude/.env (KEY=value lines, chmod 600).
# Keeping them in that file, not in settings.json "env", hides them from Claude's own commands:
# the sandbox denies reading ~/.claude/.env, while hooks run outside the sandbox.
set -euo pipefail

if [ -f "$HOME/.claude/.env" ]; then
  set -a
  # shellcheck disable=SC1091
  . "$HOME/.claude/.env"
  set +a
fi

INPUT="$(cat)"

read -r KIND MESSAGE <<<"$(printf '%s' "$INPUT" | python3 -c '
import json, sys
try:
    d = json.load(sys.stdin)
except Exception:
    d = {}
kind = d.get("notification_type") or d.get("type") or "notification"
msg  = d.get("message") or d.get("title") or "Claude Code is waiting for input"
print(kind, " ".join(str(msg).split()))
')"

KIND="${KIND:-notification}"
MESSAGE="${MESSAGE:-Claude Code event}"
TITLE="Claude · ${KIND}"

detect_platform() {
  case "$(uname -s)" in
    MINGW* | MSYS* | CYGWIN*) echo windows; return ;;
    Darwin) echo macos; return ;;
  esac
  if [ -n "${WSL_DISTRO_NAME:-}" ] || grep -qi microsoft /proc/version 2>/dev/null; then
    echo wsl
  else
    echo linux
  fi
}

# Windows toast through Windows PowerShell 5.1 (WinRT APIs). Title and message are passed inside
# a UTF-16LE base64 -EncodedCommand, so no quoting reaches the shell and it works from WSL too.
windows_toast() {
  local ps
  ps="$(command -v powershell.exe 2>/dev/null || true)"
  if [ -z "$ps" ] && [ -x /mnt/c/Windows/System32/WindowsPowerShell/v1.0/powershell.exe ]; then
    ps=/mnt/c/Windows/System32/WindowsPowerShell/v1.0/powershell.exe
  fi
  [ -n "$ps" ] || return 1

  local encoded
  encoded="$(TITLE="$TITLE" MESSAGE="$MESSAGE" python3 -c '
import base64, os
q = lambda s: "'"'"'" + s.replace("'"'"'", "'"'"''"'"'") + "'"'"'"
script = f"""
$ErrorActionPreference = "Stop"
[Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime] > $null
$xml = [Windows.UI.Notifications.ToastNotificationManager]::GetTemplateContent([Windows.UI.Notifications.ToastTemplateType]::ToastText02)
$text = $xml.GetElementsByTagName("text")
$text.Item(0).AppendChild($xml.CreateTextNode({q(os.environ["TITLE"])})) > $null
$text.Item(1).AppendChild($xml.CreateTextNode({q(os.environ["MESSAGE"])})) > $null
$appId = "{{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}}\\WindowsPowerShell\\v1.0\\powershell.exe"
[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($appId).Show([Windows.UI.Notifications.ToastNotification]::new($xml))
"""
print(base64.b64encode(script.encode("utf-16-le")).decode())
')"
  "$ps" -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand "$encoded" >/dev/null 2>&1
}

linux_notify() {
  command -v notify-send >/dev/null 2>&1 || return 1
  notify-send "$TITLE" "$MESSAGE" >/dev/null 2>&1
}

macos_notify() {
  command -v osascript >/dev/null 2>&1 || return 1
  TITLE="$TITLE" MESSAGE="$MESSAGE" osascript \
    -e 'display notification (system attribute "MESSAGE") with title (system attribute "TITLE")' \
    >/dev/null 2>&1
}

if [ -n "${TELEGRAM_BOT_TOKEN:-}" ] && [ -n "${TELEGRAM_CHAT_ID:-}" ]; then
  TEXT="🤖 ${TITLE}: ${MESSAGE}"
  curl -fsS -m 2 \
    "https://api.telegram.org/bot${TELEGRAM_BOT_TOKEN}/sendMessage" \
    --data-urlencode "chat_id=${TELEGRAM_CHAT_ID}" \
    --data-urlencode "text=${TEXT}" \
    >/dev/null 2>&1 || true
else
  case "$(detect_platform)" in
    wsl) linux_notify || windows_toast || true ;;
    windows) windows_toast || true ;;
    macos) macos_notify || true ;;
    *) linux_notify || true ;;
  esac
fi

exit 0
