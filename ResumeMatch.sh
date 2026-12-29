#!/usr/bin/env bash
set -euo pipefail

if (( $# != 2 && $# != 4 )); then
    printf 'Usage: %s <socket-path> list\n' "$0" >&2
    printf '   or: %s <socket-path> <match-id> <player1-executable> <player2-executable>\n' "$0" >&2
    exit 2
fi

python3 - "$@" <<'PY'
import json
import os
import socket
import sys

socket_path = sys.argv[1]

if len(sys.argv) == 3:
    if sys.argv[2] != "list":
        raise SystemExit("Expected 'list'.")
    request = {"type": "paused"}
else:
    request = {
        "type": "resume",
        "matchId": sys.argv[2],
        "playerOneExecutablePath": os.path.abspath(sys.argv[3]),
        "playerTwoExecutablePath": os.path.abspath(sys.argv[4]),
    }

with socket.socket(socket.AF_UNIX, socket.SOCK_STREAM) as client:
    client.connect(socket_path)
    client.sendall((json.dumps(request) + "\n").encode("utf-8"))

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
