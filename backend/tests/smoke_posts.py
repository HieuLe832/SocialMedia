"""Run against the local API and its Compose PostgreSQL database.

Creates three disposable accounts and posts. Seeds follow and moderation states
directly in the database while their dedicated routes are being developed.
"""

import concurrent.futures
import secrets
import subprocess
import uuid

from smoke_auth import API, CSRF, Client, login


def register(client, name, password):
    account = client.request("POST", API + "/auth/register", 201, {
        "username": name, "email": name + "@example.test", "password": password, "displayName": name,
    })
    return account["id"], login(client, name, password)


def create_post(client, token, content):
    return client.request("POST", API + "/posts", 201, {"content": content}, token)


def post_path(post_id):
    return API + "/posts/" + post_id


def sql_uuid(value):
    return f"'{uuid.UUID(value)}'::uuid"


def db_sql(statement):
    return subprocess.run(
        ["docker", "compose", "exec", "-T", "db", "sh", "-c", 'psql -v ON_ERROR_STOP=1 -Atq -U "$POSTGRES_USER" -d "$POSTGRES_DB"'],
        input=statement, text=True, stdout=subprocess.PIPE, check=True,
    ).stdout.strip()


def main():
    alice, bob, carol = Client(), Client(), Client()
    suffix = secrets.token_hex(5)
    password = "Aa1" + secrets.token_urlsafe(16)
    alice_id, alice_token = register(alice, f"post_a_{suffix}", password)
    bob_id, bob_token = register(bob, f"post_b_{suffix}", password)
    carol_id, carol_token = register(carol, f"post_c_{suffix}", password)

    alice.request("POST", API + "/posts", 401, {"content": "Unauthenticated"})
    alice.request("GET", API + "/feed", 401)
    alice.request("POST", API + "/posts", 400, {"content": "  "}, alice_token)
    alice.request("POST", API + "/posts", 400, {"content": "x" * 3001}, alice_token)
    alice.request("POST", API + "/posts", 400, {"content": "hello\u0000world"}, alice_token)

    first = create_post(alice, alice_token, "  Alice's first post  ")
    second = create_post(alice, alice_token, "Alice's second post")
    bob_post = create_post(bob, bob_token, "Bob's post")
    hidden = create_post(bob, bob_token, "Hidden post")
    unrelated = create_post(carol, carol_token, "Carol's post")
    assert first["content"] == "Alice's first post" and first["author"]["id"] == alice_id
    assert first["likeCount"] == 0 and not first["isLikedByMe"] and first["updatedAt"] is None
    first_id, second_id, bob_post_id = first["id"], second["id"], bob_post["id"]
    hidden_id, unrelated_id = hidden["id"], unrelated["id"]

    initial_feed = alice.request("GET", API + "/feed?limit=20", 200, token=alice_token)
    assert [post["id"] for post in initial_feed["items"]] == [second_id, first_id]
    assert initial_feed["nextCursor"] is None
    profile_posts = alice.request("GET", API + f"/users/{bob_id}/posts", 200, token=alice_token)
    assert {post["id"] for post in profile_posts["items"]} == {bob_post_id, hidden_id}

    # These fixtures represent existing follows and moderation data. Giving three
    # posts the same timestamp also exercises the UUID tie-break in pagination.
    post_ids = ", ".join(sql_uuid(post_id) for post_id in (first_id, second_id, bob_post_id))
    db_sql(f"""
        INSERT INTO "Follows" ("FollowerId", "FolloweeId", "CreatedAt")
        VALUES ({sql_uuid(alice_id)}, {sql_uuid(bob_id)}, now());
        UPDATE "Posts" SET "CreatedAt" = TIMESTAMPTZ '2026-01-01 00:00:00+00' WHERE "Id" IN ({post_ids});
        UPDATE "Posts" SET "IsHidden" = TRUE WHERE "Id" = {sql_uuid(hidden_id)};
    """)

    expected_order = sorted([first_id, second_id, bob_post_id], reverse=True)
    actual = []
    continuation = ""
    for index in range(3):
        page = alice.request("GET", API + "/feed?limit=1" + continuation, 200, token=alice_token)
        assert len(page["items"]) == 1
        actual.append(page["items"][0]["id"])
        if index < 2:
            assert page["nextCursor"]
            continuation = "&cursor=" + page["nextCursor"]
        else:
            assert page["nextCursor"] is None
    assert actual == expected_order, f"Cursor order mismatch: {actual}"
    assert unrelated_id not in actual and hidden_id not in actual
    alice.request("GET", API + "/feed?cursor=invalid", 400, token=alice_token)
    alice.request("GET", API + "/feed?cursor=" + "_" * 32, 400, token=alice_token)
    alice.request("GET", API + "/feed?limit=0", 400, token=alice_token)

    profile_page = bob.request("GET", API + f"/users/{alice_id}/posts?limit=1", 200, token=bob_token)
    profile_next = bob.request("GET", API + f"/users/{alice_id}/posts?limit=1&cursor=" + profile_page["nextCursor"], 200, token=bob_token)
    assert [profile_page["items"][0]["id"], profile_next["items"][0]["id"]] == sorted([first_id, second_id], reverse=True)
    assert profile_next["nextCursor"] is None
    visible_bob_posts = alice.request("GET", API + f"/users/{bob_id}/posts", 200, token=alice_token)
    assert [post["id"] for post in visible_bob_posts["items"]] == [bob_post_id]
    alice.request("GET", API + f"/users/{uuid.uuid4()}/posts", 404, token=alice_token)

    bob.request("PATCH", post_path(first_id), 403, {"content": "Forbidden edit"}, bob_token)
    bob.request("DELETE", post_path(first_id), 403, token=bob_token)
    alice.request("PATCH", post_path(first_id), 400, {"content": ""}, alice_token)
    old = alice.request("GET", post_path(first_id), 200, token=alice_token)
    updated = alice.request("PATCH", post_path(first_id), 200, {"content": "Edited post"}, alice_token)
    assert updated["content"] == "Edited post" and updated["updatedAt"] and updated["createdAt"] == old["createdAt"]
    assert bob.request("GET", post_path(first_id), 200, token=bob_token)["content"] == "Edited post"

    # Concurrent likes must still persist one row for Bob's account.
    def like_concurrently(_):
        Client().request("PUT", post_path(first_id) + "/like", 204, token=bob_token)

    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:
        list(pool.map(like_concurrently, range(6)))
    bob_view = bob.request("GET", post_path(first_id), 200, token=bob_token)
    alice_view = alice.request("GET", post_path(first_id), 200, token=alice_token)
    assert bob_view["likeCount"] == 1 and bob_view["isLikedByMe"]
    assert alice_view["likeCount"] == 1 and not alice_view["isLikedByMe"]

    alice.request("PUT", post_path(first_id) + "/like", 204, token=alice_token)
    alice.request("PUT", post_path(first_id) + "/like", 204, token=alice_token)
    assert alice.request("GET", post_path(first_id), 200, token=alice_token)["likeCount"] == 2
    alice.request("DELETE", post_path(first_id) + "/like", 204, token=alice_token)
    alice.request("DELETE", post_path(first_id) + "/like", 204, token=alice_token)
    remaining = bob.request("GET", post_path(first_id), 200, token=bob_token)
    assert remaining["likeCount"] == 1 and remaining["isLikedByMe"]
    bob.request("DELETE", post_path(first_id) + "/like", 204, token=bob_token)
    assert alice.request("GET", post_path(first_id), 200, token=alice_token)["likeCount"] == 0

    alice.request("GET", post_path(hidden_id), 404, token=alice_token)
    alice.request("PUT", post_path(hidden_id) + "/like", 404, token=alice_token)
    bob.request("PATCH", post_path(hidden_id), 404, {"content": "Hidden edit"}, bob_token)
    db_sql(f'UPDATE "Users" SET "IsActive" = FALSE WHERE "Id" = {sql_uuid(carol_id)};')
    alice.request("GET", post_path(unrelated_id), 404, token=alice_token)
    carol.request("GET", API + "/feed", 401, token=carol_token)

    bob.request("PUT", post_path(first_id) + "/like", 204, token=bob_token)
    alice.request("DELETE", post_path(first_id), 204, token=alice_token)
    assert db_sql(f'SELECT count(*) FROM "PostLikes" WHERE "PostId" = {sql_uuid(first_id)};') == "0"
    alice.request("GET", post_path(first_id), 404, token=alice_token)
    alice.request("DELETE", post_path(first_id), 404, token=alice_token)
    bob.request("PUT", post_path(first_id) + "/like", 404, token=bob_token)
    bob.request("DELETE", post_path(first_id) + "/like", 404, token=bob_token)

    document = alice.request("GET", "/openapi/v1.json", 200)
    expected = {
        (API + "/posts", "post"), (API + "/posts/{id}", "get"), (API + "/posts/{id}", "patch"),
        (API + "/posts/{id}", "delete"), (API + "/feed", "get"), (API + "/users/{id}/posts", "get"),
        (API + "/posts/{id}/like", "put"), (API + "/posts/{id}/like", "delete"),
    }
    for path, method in expected:
        assert document["paths"][path][method]["security"] == [{"Bearer": []}]
    operation_count = sum(method in {"get", "post", "put", "patch", "delete"} for methods in document["paths"].values() for method in methods)
    alice.request("POST", API + "/auth/logout", 204, token=alice_token, headers=CSRF)
    bob.request("POST", API + "/auth/logout", 204, token=bob_token, headers=CSRF)
    print(f"PASS: 8 Posts/Feed/Like routes, follow visibility, cursor ties, ownership, concurrent likes, cascade delete; {operation_count} OpenAPI operations")


if __name__ == "__main__":
    main()
