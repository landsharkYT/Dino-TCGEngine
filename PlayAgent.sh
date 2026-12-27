#!/usr/bin/env bash
set -euo pipefail

if (( $# != 4 )); then
    printf 'Usage: %s <socket-path> <agent-id> <deck.json> <agent-executable>\n' "$0" >&2
    exit 2
fi

python3 - "$@" <<'PY'
import json
import os
import socket
import sys

socket_path, agent_id, deck_path, executable_path = sys.argv[1:]

registration = {
    "agentId": agent_id,
    "deckPath": os.path.abspath(deck_path),
    "executablePath": os.path.abspath(executable_path),
}

with socket.socket(socket.AF_UNIX, socket.SOCK_STREAM) as client:
    client.connect(socket_path)
    client.sendall((json.dumps(registration) + "\n").encode("utf-8"))

    response = b""
    while not response.endswith(b"\n"):
        chunk = client.recv(4096)
        if not chunk:
            raise RuntimeError("Coordinator closed without replying.")
        response += chunk

reply = json.loads(response)
print(json.dumps(reply))

if reply["status"] == "error":
    sys.exit(1)
PY
