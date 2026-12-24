#!/usr/bin/env python3
"""Verify the restored data from the smoke fixture without bypassing TLS."""
import hashlib
import json
import pathlib
import ssl
import sys
import urllib.request

if len(sys.argv) != 4:
    raise SystemExit("Usage: verify-restore.py SMOKE_STATE HTTPS_BASE CA_CERTIFICATE")

state = json.loads(pathlib.Path(sys.argv[1]).read_text())
base = sys.argv[2].rstrip("/")
context = ssl.create_default_context(cafile=sys.argv[3])


def request(path, token=None, body=None):
    headers = {"Content-Type": "application/json"}
    if token:
        headers["Authorization"] = "Bearer " + token
    req = urllib.request.Request(base + path, data=json.dumps(body).encode() if body else None, headers=headers)
    with urllib.request.urlopen(req, context=context, timeout=10) as result:
        return result.read()


auth = json.loads(request("/api/v1/auth/login", body=state["credentials"]))
post = json.loads(request("/api/v1/posts/" + state["postId"], auth["accessToken"]))
profile = json.loads(request("/api/v1/users/me", auth["accessToken"]))
assert post["content"] == state["content"]
assert profile["avatarUrl"] == state["avatarUrl"]
image = request(state["avatarUrl"])
assert image.startswith(b"\x89PNG\r\n\x1a\n")
print("Restored login, post and avatar: OK; SHA256=" + hashlib.sha256(image).hexdigest())
