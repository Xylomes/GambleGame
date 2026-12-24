"""Ping Discord quand Claude a besoin de l'utilisateur.

  python Tools/Discord/ping.py "📦 APK 1.19 envoyée"   message à la main
  python Tools/Discord/ping.py --hook                  appelé par .claude/settings.local.json

L'adresse du webhook est secrète : elle reste dans ~/.claude/discord_webhook.txt, jamais dans le projet.
"""
import json
import sys
import urllib.request
from pathlib import Path

URL_FILE = Path.home() / ".claude" / "discord_webhook.txt"


def hook_message(event):
    """Texte du ping, ou None s'il n'y a rien à dire. Jamais de contenu de la conversation."""
    name, tool = event.get("hook_event_name"), event.get("tool_name")
    if name == "Stop":
        asks = (event.get("last_assistant_message") or "").rstrip(" *_\n").endswith("?")
        return "🔴 J'ai une question pour toi." if asks else "✅ J'ai fini, à toi."
    if tool == "AskUserQuestion":
        # Déjà annoncé par PreToolUse : pas de deuxième ping pour la même question.
        return "🔴 J'ai une question pour toi." if name == "PreToolUse" else None
    return "🔴 J'ai besoin de ton autorisation pour continuer."


def send(text):
    url = URL_FILE.read_text(encoding="utf-8-sig").strip()
    if not url.startswith("https://discord.com/api/webhooks/"):
        raise ValueError("adresse du webhook incorrecte")
    body = {"content": "@everyone " + text, "allowed_mentions": {"parse": ["everyone"]}}
    # Discord refuse le User-Agent par défaut de Python.
    headers = {"Content-Type": "application/json", "User-Agent": "claude-ping/1.0"}
    urllib.request.urlopen(urllib.request.Request(url, json.dumps(body).encode(), headers), timeout=10).close()


def self_test():
    stop = {"hook_event_name": "Stop"}
    assert "question" in hook_message({**stop, "last_assistant_message": "Fait.\n\n**On continue ?**\n"})
    assert "fini" in hook_message({**stop, "last_assistant_message": "Pourquoi ? Voilà."})
    assert "fini" in hook_message(stop)
    assert "question" in hook_message({"hook_event_name": "PreToolUse", "tool_name": "AskUserQuestion"})
    assert hook_message({"hook_event_name": "PermissionRequest", "tool_name": "AskUserQuestion"}) is None
    assert "autorisation" in hook_message({"hook_event_name": "PermissionRequest", "tool_name": "Bash"})


if __name__ == "__main__":
    arg = sys.argv[1] if len(sys.argv) == 2 else sys.exit(__doc__)
    if arg == "--test":
        self_test()
        sys.exit("ok")
    message = hook_message(json.loads(sys.stdin.buffer.read())) if arg == "--hook" else arg
    try:
        if message:
            send(message)
    except Exception as e:
        # Le type seulement : le texte de l'erreur pourrait contenir l'adresse secrète.
        sys.exit(f"Ping Discord raté : {type(e).__name__} {getattr(e, 'code', '')}")
