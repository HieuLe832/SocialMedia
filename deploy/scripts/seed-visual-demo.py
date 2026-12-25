#!/usr/bin/env python3
"""Create a small Vietnamese demo community with original cartoon avatars and illustrated posts."""

import argparse
import base64
import getpass
import json
import secrets
import ssl
import urllib.error
import urllib.request
from pathlib import Path


ASSETS = Path(__file__).resolve().parents[1] / "demo-assets"
PEOPLE = [
    (
        "meocaphe", "Mèo Cà Phê", "Online sau khi có caffeine ☕",
        "avatar-cat.webp",
        "morning-coffee.webp",
        "Nạp mana bằng cà phê trước khi online 😸",
    ),
    (
        "saolangthang", "Sao Lang Thang", "Đi đâu cũng kiếm điểm check-in.",
        "avatar-star.webp",
        "dalat-road.webp",
        "Side quest hôm nay: ngắm bình minh Đà Lạt. 🌄",
    ),
    (
        "macudem", "Ma Cú Đêm", "Thường xuất hiện sau 12 giờ.",
        "avatar-ghost.webp",
        "evening-desk.webp",
        "Setup chill xong rồi, tối nay ai online với mình không? 👻",
    ),
    (
        "dinoanvat", "Dino Ăn Vặt", "Nhiệm vụ chính: tìm đồ ăn ngon.",
        "avatar-dino.webp",
        "spring-rolls.webp",
        "Dino tìm được món ngon mới. Ai ăn thử không? 🦖",
    ),
]


class DemoApi:
    def __init__(self, base_url, ca_file):
        self.base = base_url.rstrip("/") + "/api/v1"
        self.opener = urllib.request.build_opener(
            urllib.request.HTTPSHandler(context=ssl.create_default_context(cafile=ca_file))
        )

    def request(self, path, method="GET", data=None, token=None, content_type=None):
        headers = {}
        if token:
            headers["Authorization"] = "Bearer " + token
        body = None
        if data is not None:
            headers["Content-Type"] = content_type or "application/json"
            body = data if isinstance(data, bytes) else json.dumps(data).encode("utf-8")
        request = urllib.request.Request(
            self.base + path, data=body, headers=headers, method=method
        )
        try:
            with self.opener.open(request, timeout=20) as response:
                payload = response.read()
                return json.loads(payload) if payload else None
        except urllib.error.HTTPError as error:
            raise SystemExit(f"{method} {path}: HTTP {error.code}") from error

    def login(self, username, password):
        return self.request("/auth/login", "POST", {"login": username, "password": password})

    def upload_avatar(self, token, image):
        boundary = secrets.token_hex(16)
        header = (
            f"--{boundary}\r\n"
            'Content-Disposition: form-data; name="image"; filename="avatar.webp"\r\n'
            "Content-Type: image/webp\r\n\r\n"
        ).encode("ascii")
        body = header + image + f"\r\n--{boundary}--\r\n".encode("ascii")
        self.request("/users/me/avatar", "PUT", body, token, f"multipart/form-data; boundary={boundary}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base-url", default="http://localhost:5080")
    parser.add_argument("--ca-file", help="Trusted CA for a local HTTPS demo")
    parser.add_argument("--follow-as", help="Existing account to follow the four demo profiles")
    args = parser.parse_args()

    photos = {
        name: base64.b64encode((ASSETS / name).read_bytes()).decode("ascii")
        for _, _, _, _, name, _ in PEOPLE
    }
    avatars = {name: (ASSETS / name).read_bytes() for _, _, _, name, _, _ in PEOPLE}
    api = DemoApi(args.base_url, args.ca_file)
    viewer = None
    if args.follow_as:
        viewer = api.login(args.follow_as, getpass.getpass("Existing account password: "))

    suffix = secrets.token_hex(3)
    password = "DemoMach1-" + secrets.token_urlsafe(12)
    accounts = []
    for name, display_name, bio, avatar, photo, caption in PEOPLE:
        username = f"demo_{name}_{suffix}"
        api.request("/auth/register", "POST", {
            "username": username,
            "email": f"{username}@example.test",
            "password": password,
            "displayName": display_name,
        })
        account = api.login(username, password)
        accounts.append(account)
        token = account["accessToken"]
        api.request("/users/me", "PATCH", {"bio": bio}, token)
        api.upload_avatar(token, avatars[avatar])
        post = api.request("/posts", "POST", {"content": caption, "image": photos[photo]}, token)
        if not post["hasImage"]:
            raise SystemExit("The API did not store the photo. Update the application and database.")

    for account in [*accounts, *([viewer] if viewer else [])]:
        for other in accounts:
            if account["user"]["id"] != other["user"]["id"]:
                api.request(
                    f"/users/{other['user']['id']}/follow", "PUT", token=account["accessToken"]
                )

    print("Demo created. Sign in as any of these users to see all four posts:")
    for account in accounts:
        print("  " + account["user"]["username"])
    print("Demo account password:", password)
    if viewer:
        print(f"The photos are also in the feed of {args.follow_as}.")


if __name__ == "__main__":
    main()
