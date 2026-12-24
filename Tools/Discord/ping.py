"""Ping Discord quand Claude a besoin de l'utilisateur.

  python Tools/Discord/ping.py "📦 APK 1.19 envoyée"   message à la main
  python Tools/Discord/ping.py --hook                  appelé par .claude/settings.local.json

Quand Claude attend une réponse, un rappel part toutes les 2 minutes jusqu'à la réponse (1 heure au plus).

L'adresse du webhook est secrète : elle reste dans ~/.claude/discord_webhook.txt, jamais dans le projet.
"""
import json
import subprocess
import sys
import tempfile
import time
import urllib.request
import uuid
from pathlib import Path

URL_FILE = Path.home() / ".claude" / "discord_webhook.txt"
REMIND_EVERY = 120  # secondes
REMIND_MAX = 30  # 1 heure : pas de téléphone qui sonne toute la nuit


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


def wait_file(event):
    """Existe tant que Claude attend une réponse dans cette conversation."""
    return URL_FILE.with_name(f"discord_wait_{event['session_id']}.json")


def answered(event, waiting_tool):
    """Un outil qui se termine ne répond qu'à sa propre demande, pas à celle d'un autre lancé en même temps."""
    return not event["hook_event_name"].startswith("PostToolUse") or event.get("tool_name") == waiting_tool


def remind(file, token, every=REMIND_EVERY):
    for _ in range(REMIND_MAX):
        time.sleep(every)
        try:
            if json.loads(file.read_text())["token"] != token:
                return  # une demande plus récente a son propre rappel
        except FileNotFoundError:
            return  # l'utilisateur a répondu
        try:
            send("⏰ Rappel : j'attends ta réponse sur Claude.")
        except OSError:
            pass  # réseau coupé : on réessaie au prochain tour
    file.unlink(missing_ok=True)


def on_hook(event):
    file, message = wait_file(event), None
    if event["hook_event_name"] in ("Stop", "PreToolUse", "PermissionRequest"):
        message = hook_message(event)
        if message and message.startswith("🔴"):
            token = uuid.uuid4().hex
            file.write_text(json.dumps({"token": token, "tool": event.get("tool_name")}))
            subprocess.Popen([sys.executable, __file__, "--remind", str(file), token],
                             stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
                             creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
        elif message:
            file.unlink(missing_ok=True)
    elif file.exists() and answered(event, json.loads(file.read_text())["tool"]):
        file.unlink(missing_ok=True)
    return message


def self_test():
    stop = {"hook_event_name": "Stop"}
    assert "question" in hook_message({**stop, "last_assistant_message": "Fait.\n\n**On continue ?**\n"})
    assert "fini" in hook_message({**stop, "last_assistant_message": "Pourquoi ? Voilà."})
    assert "fini" in hook_message(stop)
    assert "question" in hook_message({"hook_event_name": "PreToolUse", "tool_name": "AskUserQuestion"})
    assert hook_message({"hook_event_name": "PermissionRequest", "tool_name": "AskUserQuestion"}) is None
    assert "autorisation" in hook_message({"hook_event_name": "PermissionRequest", "tool_name": "Bash"})

    # Rappels : ils continuent sans réponse, et s'arrêtent dès la réponse ou une demande plus récente.
    global send
    real_send, sent = send, []
    with tempfile.TemporaryDirectory() as d:
        file = Path(d) / "wait.json"
        def fake_send(text):
            sent.append(text)
            if len(sent) == 3:
                file.unlink()
        send = fake_send
        file.write_text('{"token": "a"}')
        remind(file, "vieux", 0)
        assert not sent
        remind(file, "a", 0)
        assert len(sent) == 3
        send = sent.append
        file.write_text('{"token": "a"}')
        remind(file, "a", 0)
        assert len(sent) == 3 + REMIND_MAX and not file.exists()
    send = real_send
    assert answered({"hook_event_name": "UserPromptSubmit"}, "Bash")
    assert answered({"hook_event_name": "PostToolUse", "tool_name": "Bash"}, "Bash")
    assert not answered({"hook_event_name": "PostToolUse", "tool_name": "Read"}, "Bash")


if __name__ == "__main__":
    if sys.argv[1:2] == ["--remind"]:
        remind(Path(sys.argv[2]), sys.argv[3])
        sys.exit()
    arg = sys.argv[1] if len(sys.argv) == 2 else sys.exit(__doc__)
    if arg == "--test":
        self_test()
        print("ok")
        sys.exit()
    message = on_hook(json.loads(sys.stdin.buffer.read())) if arg == "--hook" else arg
    try:
        if message:
            send(message)
    except Exception as e:
        # Le type seulement : le texte de l'erreur pourrait contenir l'adresse secrète.
        sys.exit(f"Ping Discord raté : {type(e).__name__} {getattr(e, 'code', '')}")
