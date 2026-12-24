#!/usr/bin/env python3
"""Smoke the isolated demo over verified TLS, including a real DB interruption."""
import base64
import http.cookiejar
import json
import os
import pathlib
import ssl
import subprocess
import time
import urllib.error
import urllib.request
import uuid

ROOT = pathlib.Path(__file__).resolve().parents[2]
PORT = os.environ.get("MACH_HTTPS_PORT", "8443")
BASE = f"https://localhost:{PORT}"
CA = pathlib.Path(os.environ.get("MACH_CA_FILE", str(ROOT / ".demo/root.crt")))
COMPOSE = [str(ROOT / "deploy/scripts/demo.sh")]
if os.environ.get("MACH_MONITORING") == "true":
    COMPOSE.append("--monitoring")
if os.environ.get("COMPOSE_PROJECT_NAME") in ("mach-demo", "", None):
    raise SystemExit("Set COMPOSE_PROJECT_NAME to an isolated demo test project.")


def compose(*args):
    return subprocess.run([*COMPOSE, *args], cwd=ROOT, check=True, capture_output=True, text=True)


def wait_for(check, description, timeout=75):
    start = time.monotonic()
    while time.monotonic() - start < timeout:
        try:
            if check():
                print(f"{description}: {time.monotonic() - start:.2f}s", flush=True)
                return
        except (OSError, subprocess.CalledProcessError):
            pass
        time.sleep(1)
    raise AssertionError(f"Timed out: {description}")


CA.parent.mkdir(parents=True, exist_ok=True)
subprocess.run([str(ROOT / "deploy/scripts/ca.sh"), str(CA)], cwd=ROOT, check=True)
context = ssl.create_default_context(cafile=str(CA))
jar = http.cookiejar.CookieJar()
opener = urllib.request.build_opener(urllib.request.HTTPSHandler(context=context), urllib.request.HTTPCookieProcessor(jar))
token = None


def request(path, method="GET", data=None, headers=None, expected=None):
    body = json.dumps(data).encode() if isinstance(data, dict) else data
    fields = {"Content-Type": "application/json"} if isinstance(data, dict) else {}
    if token:
        fields["Authorization"] = "Bearer " + token
    fields.update(headers or {})
    req = urllib.request.Request(BASE + path, data=body, method=method, headers=fields)
    try:
        result = opener.open(req, timeout=6)
    except urllib.error.HTTPError as error:
        result = error
    with result:
        status, result_headers, payload = result.code, result.headers, result.read()
    if expected is not None:
        assert status == expected, (method, path, status, expected, payload[:300])
    return status, result_headers, payload


def api(path, method="GET", data=None, expected=200, headers=None):
    status, fields, payload = request("/api/v1" + path, method, data, headers, expected)
    assert fields.get("Cache-Control") == "no-store"
    assert fields.get("X-Trace-Id")
    return fields, json.loads(payload) if payload else None


assert b"M" in request("/deep/link", expected=200)[2]
request("/health/live", expected=404)
request("/openapi/v1.json", expected=404)
suffix = uuid.uuid4().hex[:8]
credentials = {"login": "smoke_" + suffix, "password": "ValidPassword123"}
api("/auth/register", "POST", {"username": credentials["login"], "email": credentials["login"] + "@example.test",
                              "displayName": "Demo Smoke", "password": credentials["password"]}, 201)
fields, auth = api("/auth/login", "POST", credentials)
assert "secure" in fields.get("Set-Cookie").lower()
token = auth["accessToken"]
api("/auth/refresh", "POST", expected=403)
_, auth = api("/auth/refresh", "POST", headers={"X-CSRF-Protection": "1"})
token = auth["accessToken"]
_, post = api("/posts", "POST", {"content": "production smoke " + suffix}, 201)

image = base64.b64decode("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+X2WQAAAAASUVORK5CYII=")
boundary = "mach-smoke-boundary"
multipart = (f"--{boundary}\r\nContent-Disposition: form-data; name=\"image\"; filename=\"avatar.png\"\r\n"
             "Content-Type: image/png\r\n\r\n").encode() + image + f"\r\n--{boundary}--\r\n".encode()
_, profile = api("/users/me/avatar", "PUT", data=multipart, headers={"Content-Type": f"multipart/form-data; boundary={boundary}"})
avatar = profile["avatarUrl"]
_, fields, payload = request(avatar, expected=200)
assert payload == image
assert fields.get("X-Content-Type-Options") == "nosniff"
etag = fields.get("ETag")
assert etag
assert request(avatar, headers={"If-None-Match": etag}, expected=304)[2] == b""
print("TLS, Secure cookie, CSRF, post, avatar and HTTP 304: OK", flush=True)

if os.environ.get("MACH_SMOKE_SKIP_FAULT") != "true":
    compose("stop", "db")
    try:
        wait_for(lambda: request("/api/v1/users/me")[0] == 503, "Proxy refused unavailable API")
        # The web process and cached static assets remain available.
        request("/", expected=200)
        compose("exec", "-T", "api", "dotnet", "SocialMedia.Api.dll", "probe-live")
        print("API liveness and SPA stayed available", flush=True)
        hold = int(os.environ.get("MACH_FAULT_HOLD_SECONDS", "0"))
        if hold:
            time.sleep(hold)
    finally:
        compose("start", "db")
    wait_for(lambda: request("/api/v1/users/me")[0] == 200, "Proxy resumed API")
assert api("/posts/" + post["id"])[1]["content"] == "production smoke " + suffix
assert request(avatar, expected=200)[2] == image
print("Post and avatar survived; demo smoke passed", flush=True)
state_path = os.environ.get("MACH_SMOKE_STATE")
if state_path:
    pathlib.Path(state_path).write_text(json.dumps({"credentials": credentials, "postId": post["id"], "avatarUrl": avatar, "content": "production smoke " + suffix}))
