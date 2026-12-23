"""Run against a development API backed by PostgreSQL. Creates two disposable test accounts."""

import base64
import http.cookiejar
import json
import secrets
import sys
import urllib.error
import urllib.request


BASE = sys.argv[1].rstrip("/") if len(sys.argv) > 1 else "http://localhost:5080"
API = "/api/v1"
CSRF = {"X-CSRF-Protection": "1"}


class Client:
    def __init__(self):
        self.cookies = http.cookiejar.CookieJar()
        self.opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.cookies))

    def request(self, method, path, expected, body=None, token=None, headers=None):
        headers = dict(headers or {})
        if token:
            headers["Authorization"] = f"Bearer {token}"
        if isinstance(body, dict):
            body = json.dumps(body).encode()
            headers["Content-Type"] = "application/json"
        request = urllib.request.Request(BASE + path, data=body, headers=headers, method=method)
        try:
            response = self.opener.open(request, timeout=15)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            data = response.read()
            expected_codes = (expected,) if isinstance(expected, int) else expected
            assert response.status in expected_codes, f"{method} {path}: expected {expected}, got {response.status}"
            return json.loads(data) if "json" in response.headers.get("Content-Type", "") and data else data

    def refresh_cookie(self):
        return next(cookie.value for cookie in self.cookies if cookie.name == "socialmedia_refresh")


def login(client, username, password):
    return client.request("POST", API + "/auth/login", 200, {"login": username, "password": password})["accessToken"]


def avatar_body(image):
    boundary = "SocialMediaSmokeBoundary"
    body = (
        f"--{boundary}\r\nContent-Disposition: form-data; name=\"image\"; filename=\"avatar.png\"\r\n"
        "Content-Type: image/png\r\n\r\n"
    ).encode() + image + f"\r\n--{boundary}--\r\n".encode()
    return body, {"Content-Type": f"multipart/form-data; boundary={boundary}"}


def main():
    alice, bob, other_session = Client(), Client(), Client()
    suffix = secrets.token_hex(5)
    alice_name, bob_name = f"smoke_a_{suffix}", f"smoke_b_{suffix}"
    password = "Aa1" + secrets.token_urlsafe(16)
    new_password = "Bb2" + secrets.token_urlsafe(16)
    alice_data = {"username": alice_name, "email": alice_name + "@example.test", "password": password, "displayName": "Smoke Alice"}
    bob_data = {"username": bob_name, "email": bob_name + "@example.test", "password": password, "displayName": "Smoke Bob"}

    alice.request("POST", API + "/auth/register", 400, {**alice_data, "username": "!"})
    created = alice.request("POST", API + "/auth/register", 201, alice_data)
    alice.request("POST", API + "/auth/register", 409, alice_data)
    bob.request("POST", API + "/auth/register", 201, bob_data)
    alice.request("GET", API + "/users/me", 401)

    access = login(alice, alice_name, password)
    bob_access = login(bob, bob_name, password)
    assert alice.request("GET", API + "/users/me", 200, token=access)["id"] == created["id"]
    updated = alice.request("PATCH", API + "/users/me", 200, {"bio": "Hello from the smoke test"}, access)
    assert updated["bio"] == "Hello from the smoke test"
    alice.request("PATCH", API + "/users/me", 400, {"displayName": " "}, access)
    profile = bob.request("GET", API + "/users/" + created["id"], 200, token=bob_access)
    assert profile["bio"] == updated["bio"] and "email" not in profile
    found = bob.request("GET", API + "/users?query=" + alice_name, 200, token=bob_access)
    assert any(user["id"] == created["id"] for user in found["items"])

    image = base64.b64decode("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aP6sAAAAASUVORK5CYII=")
    body, headers = avatar_body(image)
    uploaded = alice.request("PUT", API + "/users/me/avatar", 200, body, access, headers)
    assert alice.request("GET", uploaded["avatarUrl"], 200) == image
    invalid, headers = avatar_body(b"invalid image data")
    alice.request("PUT", API + "/users/me/avatar", 400, invalid, access, headers)

    sessions = alice.request("GET", API + "/auth/sessions", 200, token=access)
    assert len(sessions) == 1 and sessions[0]["isCurrent"]
    bob.request("DELETE", API + "/auth/sessions/" + sessions[0]["id"], 404, token=bob_access)
    alice.request("POST", API + "/auth/refresh", 403)
    old_refresh = alice.refresh_cookie()
    access = alice.request("POST", API + "/auth/refresh", 200, headers=CSRF)["accessToken"]
    assert alice.refresh_cookie() != old_refresh
    Client().request("POST", API + "/auth/refresh", 401, headers={**CSRF, "Cookie": "socialmedia_refresh=" + old_refresh})

    other_access = login(other_session, alice_name, password)
    sessions = alice.request("GET", API + "/auth/sessions", 200, token=access)
    assert len(sessions) == 2
    other_id = next(session["id"] for session in sessions if not session["isCurrent"])
    alice.request("DELETE", API + "/auth/sessions/" + other_id, 204, token=access)
    other_session.request("GET", API + "/users/me", 401, token=other_access)

    alice.request("POST", API + "/auth/logout", 204, token=access, headers=CSRF)
    alice.request("GET", API + "/users/me", 401, token=access)
    alice.request("POST", API + "/auth/refresh", 401, headers=CSRF)

    access = login(alice, alice_name, password)
    other_access = login(other_session, alice_name, password)
    alice.request("PUT", API + "/auth/password", 400, {"currentPassword": "wrong", "newPassword": new_password}, access)
    alice.request("PUT", API + "/auth/password", 204, {"currentPassword": password, "newPassword": new_password}, access)
    alice.request("GET", API + "/users/me", 401, token=access)
    other_session.request("GET", API + "/users/me", 401, token=other_access)
    alice.request("POST", API + "/auth/login", 401, {"login": alice_name, "password": password})
    access = login(alice, alice_name, new_password)
    alice.request("GET", API + "/users/me", 200, token=access)
    alice.request("POST", API + "/auth/logout", 204, token=access, headers=CSRF)
    bob.request("POST", API + "/auth/logout", 204, token=bob_access, headers=CSRF)

    document = alice.request("GET", "/openapi/v1.json", 200)
    operations = {(path, method) for path, methods in document["paths"].items() for method in methods if method in {"get", "post", "put", "patch", "delete"}}
    expected = {
        (API + "/auth/register", "post"), (API + "/auth/login", "post"),
        (API + "/auth/refresh", "post"), (API + "/auth/logout", "post"),
        (API + "/auth/sessions", "get"), (API + "/auth/sessions/{id}", "delete"),
        (API + "/auth/password", "put"), (API + "/users/me", "get"),
        (API + "/users/me", "patch"), (API + "/users/{id}", "get"),
        (API + "/users", "get"), (API + "/users/me/avatar", "put"),
    }
    assert expected <= operations, f"Missing auth/profile OpenAPI routes: {expected - operations}"
    assert document["components"]["securitySchemes"]["Bearer"]["scheme"] == "bearer"
    assert document["paths"][API + "/users/me"]["get"]["security"] == [{"Bearer": []}]
    print("PASS: all 12 auth/profile routes, authorization, persistence, refresh rotation, revocation, avatar upload, and OpenAPI")


if __name__ == "__main__":
    main()
