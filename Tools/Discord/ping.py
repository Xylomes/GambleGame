"""Ping Discord quand Claude a besoin de l'utilisateur.

  python Tools/Discord/ping.py "📦 APK 1.19 envoyée"   message à la main
  python Tools/Discord/ping.py --hook                  appelé par .claude/settings.local.json

Pings voulus par l'utilisateur, et rien d'autre : Claude a fini, Claude est bloqué (question, autorisation),
APK ou build envoyée (à la main), et un rappel toutes les 2 minutes jusqu'à la réponse (1 heure au plus).

Chaque ping finit par le lien de la conversation (claude.ai), qui s'ouvre aussi sur le téléphone. Il n'existe
que si Remote Control est allumé dans cette conversation ; sinon le ping part sans lien.

L'adresse du webhook est secrète : elle reste dans ~/.claude/discord_webhook.txt, jamais dans le projet.
"""
import json
import os
import re
import subprocess
import sys
import tempfile
import time
import urllib.request
import uuid
from pathlib import Path

URL_FILE = Path.home() / ".claude" / "discord_webhook.txt"
REMIND_EVERY = 120  # secondes
GRACE = 10  # secondes : une autorisation acceptée tout de suite ne fait pas sonner
REMIND_MAX = 30  # 1 heure : pas de téléphone qui sonne toute la nuit


def why(event):
    """Pourquoi Claude est bloqué, en une phrase. Jamais la commande elle-même : elle peut contenir un secret."""
    tool, given = event.get("tool_name") or "", event.get("tool_input") or {}
    if tool == "AskUserQuestion":
        text = " / ".join(q.get("question", "") for q in given.get("questions") or [])
    elif tool == "ExitPlanMode":
        text = "valider mon plan"
    elif tool.endswith("__request_full_control"):
        text = "prendre le contrôle de l'écran du PC"
    elif given.get("file_path"):
        text = "modifier ou lire le fichier " + re.split(r"[\\/]", given["file_path"])[-1]
    else:
        text = given.get("description") or given.get("action_summary") or given.get("reason") or ""
        if not text:
            text = "utiliser l'outil " + tool.removeprefix("mcp__").replace("__", " : ")
        elif given.get("apps"):
            text = f"accéder à {', '.join(given['apps'])} ({text})"
    return shorten(text)


def shorten(text):
    text = re.sub(r"\[([^\]]+)\]\([^)]*\)", r"\1", text)  # lien markdown : garder le texte
    text = " ".join(re.sub(r"[*`]", "", text).split())
    return text if len(text) <= 300 else text[:299] + "…"


def hook_message(event):
    """Texte du ping, ou None s'il n'y a rien à dire."""
    name, tool = event.get("hook_event_name"), event.get("tool_name")
    if name == "Stop":
        said = (event.get("last_assistant_message") or "").rstrip(" *_\n")
        if said.endswith("?"):
            return "🔴 J'ai une question pour toi : " + shorten(said.splitlines()[-1])
        # Une fabrication ou une recherche tourne encore : Claude reprendra tout seul, il n'a pas fini.
        # shortcut: un serveur laissé allumé en arrière-plan bloque aussi « J'ai fini », trier par type si ça arrive.
        busy = any(t.get("status") in ("running", "pending") for t in event.get("background_tasks") or [])
        return None if busy else "✅ J'ai fini, à toi."
    if tool == "AskUserQuestion":
        # Déjà annoncé par PreToolUse : pas de deuxième ping pour la même question.
        return "🔴 J'ai une question pour toi : " + why(event) if name == "PreToolUse" else None
    return "🔴 Je suis bloqué, j'ai besoin de ton autorisation : " + why(event)


def send(text):
    url = URL_FILE.read_text(encoding="utf-8-sig").strip()
    if not url.startswith("https://discord.com/api/webhooks/"):
        raise ValueError("adresse du webhook incorrecte")
    body = {"content": "@everyone " + text, "allowed_mentions": {"parse": ["everyone"]}}
    # Discord refuse le User-Agent par défaut de Python.
    headers = {"Content-Type": "application/json", "User-Agent": "claude-ping/1.0"}
    urllib.request.urlopen(urllib.request.Request(url, json.dumps(body).encode(), headers), timeout=10).close()


def link(session_id, projects=Path.home() / ".claude" / "projects"):
    """Adresse web de la conversation, à mettre à la fin du ping, ou "" si elle n'en a pas."""
    found = []
    for file in projects.glob(f"*/{session_id}.jsonl") if session_id else []:
        with file.open(encoding="utf-8", errors="replace") as lines:
            found += [m[1] for m in (re.match(r'\{"type":"bridge-session".*"bridgeSessionId":"cse_(\w+)"', l) for l in lines) if m]
    return f"\nhttps://claude.ai/code/session_{found[-1]}" if found else ""


def wait_file(event):
    """Existe tant que Claude attend une réponse dans cette conversation."""
    return URL_FILE.with_name(f"discord_wait_{event['session_id']}.json")


def answered(event, waiting_tool):
    """Un outil qui se termine ne répond qu'à sa propre demande, pas à celle d'un autre lancé en même temps."""
    return not event["hook_event_name"].startswith("PostToolUse") or event.get("tool_name") == waiting_tool


def remind(file, token, message, grace=GRACE, every=REMIND_EVERY):
    """Premier ping (gardé quelques secondes au cas où la réponse arrive tout de suite), puis les rappels."""
    for text in [message] + [message.replace("🔴", "⏰ Rappel :")] * REMIND_MAX:
        time.sleep(float(grace) if text == message else every)
        try:
            if json.loads(file.read_text())["token"] != token:
                return  # une demande plus récente a son propre rappel
        except FileNotFoundError:
            return  # l'utilisateur a répondu
        try:
            send(text)
        except OSError:
            pass  # réseau coupé : on réessaie au prochain tour
    file.unlink(missing_ok=True)


def on_hook(event):
    file, message = wait_file(event), None
    if event["hook_event_name"] in ("Stop", "PreToolUse", "PermissionRequest"):
        message = hook_message(event)
        if message:
            message += link(event["session_id"])
        if message and message.startswith("🔴"):
            token = uuid.uuid4().hex
            file.write_text(json.dumps({"token": token, "tool": event.get("tool_name")}))
            grace = 0 if event["hook_event_name"] == "Stop" else GRACE
            subprocess.Popen([sys.executable, __file__, "--remind", str(file), token, message, str(grace)],
                             stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL,
                             creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
            message = None  # envoyé par le rappel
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
    busy = {**stop, "background_tasks": [{"status": "running"}]}
    assert hook_message(busy) is None
    assert "question" in hook_message({**busy, "last_assistant_message": "Quelle couleur ?"})
    assert "fini" in hook_message({**stop, "background_tasks": [{"status": "completed"}]})
    assert "question" in hook_message({"hook_event_name": "PreToolUse", "tool_name": "AskUserQuestion"})
    assert hook_message({"hook_event_name": "PermissionRequest", "tool_name": "AskUserQuestion"}) is None
    ask = lambda tool, **given: hook_message({"hook_event_name": "PermissionRequest", "tool_name": tool, "tool_input": given})
    bash = ask("Bash", command="curl -H 'secret'", description="Envoyer sur GitHub")
    assert bash.endswith("autorisation : Envoyer sur GitHub") and "secret" not in ask("Bash", command="secret")
    assert ask("Edit", file_path="C:\\\\a\\\\Sfx.cs").endswith("fichier Sfx.cs")
    assert "WhatsApp (envoyer l'APK)" in ask("mcp__computer-use__request_access", apps=["WhatsApp"], reason="envoyer l'APK")
    assert ask("mcp__UnityMCP__execute_code", code="secret").endswith("UnityMCP : execute_code")
    asked = hook_message({**stop, "last_assistant_message": "Fait ?\n\n**Je mets [ça](x.md) ?**"})
    assert asked == "🔴 J'ai une question pour toi : Je mets ça ?"
    assert len(shorten("a" * 999)) == 300

    with tempfile.TemporaryDirectory() as d:
        (Path(d) / "p").mkdir()
        (Path(d) / "p" / "a.jsonl").write_text('{"type":"user"}\n{"type":"bridge-session","sessionId":"a","bridgeSessionId":"cse_01Ab"}\n')
        (Path(d) / "p" / "b.jsonl").write_text('{"type":"user"}\n')
        assert link("a", Path(d)) == "\nhttps://claude.ai/code/session_01Ab"
        assert link("b", Path(d)) == link("c", Path(d)) == link(None, Path(d)) == ""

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
        remind(file, "vieux", "🔴 x", 0, 0)
        assert not sent
        remind(file, "a", "🔴 x", 0, 0)
        assert sent == ["🔴 x", "⏰ Rappel : x", "⏰ Rappel : x"]
        send = sent.append
        file.write_text('{"token": "a"}')
        remind(file, "a", "🔴 x", 0, 0)
        assert len(sent) == 4 + REMIND_MAX and not file.exists()
        remind(file, "a", "🔴 x", 0, 0)  # réponse arrivée pendant l'attente : aucun ping
        assert len(sent) == 4 + REMIND_MAX
    send = real_send
    assert answered({"hook_event_name": "UserPromptSubmit"}, "Bash")
    assert answered({"hook_event_name": "PostToolUse", "tool_name": "Bash"}, "Bash")
    assert not answered({"hook_event_name": "PostToolUse", "tool_name": "Read"}, "Bash")


if __name__ == "__main__":
    if sys.argv[1:2] == ["--remind"]:
        remind(Path(sys.argv[2]), *sys.argv[3:])
        sys.exit()
    arg = sys.argv[1] if len(sys.argv) == 2 else sys.exit(__doc__)
    if arg == "--test":
        self_test()
        print("ok")
        sys.exit()
    message = on_hook(json.loads(sys.stdin.buffer.read())) if arg == "--hook" else arg + link(os.environ.get("CLAUDE_CODE_SESSION_ID"))
    try:
        if message:
            send(message)
    except Exception as e:
        # Le type seulement : le texte de l'erreur pourrait contenir l'adresse secrète.
        sys.exit(f"Ping Discord raté : {type(e).__name__} {getattr(e, 'code', '')}")
