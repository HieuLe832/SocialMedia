"""Verify milestone 21–32 against the local API and Compose PostgreSQL."""

import concurrent.futures
import secrets
import uuid

from smoke_auth import API, CSRF, Client
from smoke_posts import create_post, db_sql, post_path, register, sql_uuid


def user_path(user_id):
    return API + "/users/" + user_id


def comment_path(comment_id):
    return API + "/comments/" + comment_id


def main():
    alice, bob, carol = Client(), Client(), Client()
    suffix = secrets.token_hex(5)
    password = "Aa1" + secrets.token_urlsafe(16)
    alice_id, alice_token = register(alice, f"eng_a_{suffix}", password)
    bob_id, bob_token = register(bob, f"eng_b_{suffix}", password)
    carol_id, carol_token = register(carol, f"eng_c_{suffix}", password)
    first = create_post(bob, bob_token, "First post")
    second = create_post(bob, bob_token, "Second post")
    carol_post = create_post(carol, carol_token, "Carol's post")
    first_id, second_id, carol_post_id = first["id"], second["id"], carol_post["id"]

    def concurrent_request(method, path, token):
        with concurrent.futures.ThreadPoolExecutor(max_workers=5) as pool:
            list(pool.map(lambda _: Client().request(method, path, 204, token=token), range(5)))

    alice.request("PUT", user_path(alice_id) + "/follow", 400, token=alice_token)
    alice.request("PUT", user_path(str(uuid.uuid4())) + "/follow", 404, token=alice_token)
    concurrent_request("PUT", user_path(bob_id) + "/follow", alice_token)
    profile = alice.request("GET", user_path(bob_id), 200, token=alice_token)
    assert profile["isFollowedByMe"] and profile["followerCount"] == 1
    assert alice.request("GET", user_path(alice_id), 200, token=alice_token)["followingCount"] == 1
    follow_count = db_sql(f'''SELECT count(*) FROM "Notifications" WHERE "RecipientId" = {sql_uuid(bob_id)}
        AND "ActorId" = {sql_uuid(alice_id)} AND "Type" = 'Follow';''')
    assert follow_count == "1"
    carol.request("PUT", user_path(bob_id) + "/follow", 204, token=carol_token)
    followers1 = bob.request("GET", user_path(bob_id) + "/followers?pageSize=1", 200, token=bob_token)
    followers2 = bob.request("GET", user_path(bob_id) + "/followers?page=2&pageSize=1", 200, token=bob_token)
    assert followers1["hasMore"] and not followers2["hasMore"]
    assert {followers1["items"][0]["id"], followers2["items"][0]["id"]} == {alice_id, carol_id}
    following = alice.request("GET", user_path(alice_id) + "/following", 200, token=alice_token)
    assert [user["id"] for user in following["items"]] == [bob_id]
    assert {post["id"] for post in alice.request("GET", API + "/feed", 200, token=alice_token)["items"]} == {first_id, second_id}
    alice.request("DELETE", user_path(bob_id) + "/follow", 204, token=alice_token)
    alice.request("DELETE", user_path(bob_id) + "/follow", 204, token=alice_token)
    assert not alice.request("GET", user_path(bob_id), 200, token=alice_token)["isFollowedByMe"]
    assert alice.request("GET", API + "/feed", 200, token=alice_token)["items"] == []
    alice.request("PUT", user_path(bob_id) + "/follow", 204, token=alice_token)
    alice.request("PUT", user_path(carol_id) + "/follow", 204, token=alice_token)

    concurrent_request("PUT", post_path(first_id) + "/like", alice_token)
    bob.request("PUT", post_path(first_id) + "/like", 204, token=bob_token)
    carol.request("PUT", post_path(first_id) + "/like", 204, token=carol_token)
    likers = alice.request("GET", post_path(first_id) + "/likes?pageSize=2", 200, token=alice_token)
    remaining = alice.request("GET", post_path(first_id) + "/likes?page=2&pageSize=2", 200, token=alice_token)
    assert likers["hasMore"] and not remaining["hasMore"]
    assert {user["id"] for user in likers["items"] + remaining["items"]} == {alice_id, bob_id, carol_id}
    assert all("email" not in user for user in likers["items"])
    assert db_sql(f'''SELECT count(*) FROM "Notifications" WHERE "PostId" = {sql_uuid(first_id)}
        AND "ActorId" = {sql_uuid(alice_id)} AND "Type" = 'PostLike';''') == "1"
    assert db_sql(f'''SELECT count(*) FROM "Notifications" WHERE "RecipientId" = "ActorId";''') == "0"

    alice.request("POST", post_path(first_id) + "/comments", 400, {"content": " "}, alice_token)
    alice.request("POST", post_path(first_id) + "/comments", 400, {"content": "x" * 1001}, alice_token)
    root = alice.request("POST", post_path(first_id) + "/comments", 201, {"content": "Root comment"}, alice_token)
    root_id = root["id"]
    reply = bob.request("POST", post_path(first_id) + "/comments", 201, {"content": "Reply", "parentCommentId": root_id}, bob_token)
    reply_id = reply["id"]
    carol_reply = carol.request("POST", post_path(first_id) + "/comments", 201, {"content": "Another reply", "parentCommentId": root_id}, carol_token)
    own_root = bob.request("POST", post_path(first_id) + "/comments", 201, {"content": "My own root"}, bob_token)
    alice.request("POST", post_path(second_id) + "/comments", 400, {"content": "Cross-post", "parentCommentId": root_id}, alice_token)
    alice.request("POST", post_path(first_id) + "/comments", 400, {"content": "Nested", "parentCommentId": reply_id}, alice_token)
    alice.request("GET", post_path(first_id) + "/comments?parentCommentId=" + reply_id, 404, token=alice_token)
    roots = alice.request("GET", post_path(first_id) + "/comments?limit=1", 200, token=alice_token)
    roots2 = alice.request("GET", post_path(first_id) + "/comments?limit=1&cursor=" + roots["nextCursor"], 200, token=alice_token)
    assert roots2["nextCursor"] is None
    assert {item["id"] for item in roots["items"] + roots2["items"]} == {root_id, own_root["id"]}
    assert next(item for item in roots["items"] + roots2["items"] if item["id"] == root_id)["replyCount"] == 2
    replies = alice.request("GET", post_path(first_id) + "/comments?parentCommentId=" + root_id + "&limit=1", 200, token=alice_token)
    replies2 = alice.request("GET", post_path(first_id) + "/comments?parentCommentId=" + root_id + "&limit=1&cursor=" + replies["nextCursor"], 200, token=alice_token)
    assert {item["id"] for item in replies["items"] + replies2["items"]} == {reply_id, carol_reply["id"]}
    assert alice.request("GET", post_path(first_id), 200, token=alice_token)["commentCount"] == 4
    assert db_sql(f'''SELECT count(*) FROM "Notifications" WHERE "CommentId" = {sql_uuid(root_id)}
        AND "RecipientId" = {sql_uuid(bob_id)} AND "Type" = 'Comment';''') == "1"
    assert db_sql(f'''SELECT count(*) FROM "Notifications" WHERE "CommentId" = {sql_uuid(reply_id)}
        AND "RecipientId" = {sql_uuid(alice_id)} AND "Type" = 'Reply';''') == "1"
    assert db_sql(f'SELECT count(*) FROM "Notifications" WHERE "CommentId" = {sql_uuid(own_root["id"])};') == "0"

    bob.request("PATCH", comment_path(root_id), 403, {"content": "No"}, bob_token)
    bob.request("DELETE", comment_path(root_id), 403, token=bob_token)
    changed = alice.request("PATCH", comment_path(root_id), 200, {"content": "Edited root"}, alice_token)
    assert changed["content"] == "Edited root" and changed["updatedAt"] and changed["replyCount"] == 2
    alice.request("DELETE", comment_path(root_id), 204, token=alice_token)
    alice.request("PATCH", comment_path(root_id), 404, {"content": "Deleted"}, alice_token)
    alice.request("POST", post_path(first_id) + "/comments", 400, {"content": "Too late", "parentCommentId": root_id}, alice_token)
    all_roots = bob.request("GET", post_path(first_id) + "/comments", 200, token=bob_token)
    tombstone = next(item for item in all_roots["items"] if item["id"] == root_id)
    assert tombstone["isDeleted"] and tombstone["content"] is None and tombstone["replyCount"] == 2
    bob.request("DELETE", comment_path(reply_id), 204, token=bob_token)
    surviving = alice.request("GET", post_path(first_id) + "/comments?parentCommentId=" + root_id, 200, token=alice_token)
    assert [item["id"] for item in surviving["items"]] == [carol_reply["id"]]
    assert alice.request("GET", post_path(first_id), 200, token=alice_token)["commentCount"] == 2
    assert db_sql(f'SELECT count(*) FROM "Notifications" WHERE "CommentId" = {sql_uuid(root_id)};') == "0"

    concurrent_request("PUT", post_path(first_id) + "/bookmark", alice_token)
    alice.request("PUT", post_path(second_id) + "/bookmark", 204, token=alice_token)
    bookmark1 = alice.request("GET", API + "/users/me/bookmarks?limit=1", 200, token=alice_token)
    bookmark2 = alice.request("GET", API + "/users/me/bookmarks?limit=1&cursor=" + bookmark1["nextCursor"], 200, token=alice_token)
    assert [bookmark1["items"][0]["post"]["id"], bookmark2["items"][0]["post"]["id"]] == [second_id, first_id]
    assert bookmark2["nextCursor"] is None
    assert alice.request("GET", post_path(first_id), 200, token=alice_token)["isBookmarkedByMe"]
    assert not bob.request("GET", post_path(first_id), 200, token=bob_token)["isBookmarkedByMe"]
    assert bob.request("GET", API + "/users/me/bookmarks", 200, token=bob_token)["items"] == []
    bob.request("DELETE", post_path(first_id) + "/bookmark", 204, token=bob_token)
    assert alice.request("GET", post_path(first_id), 200, token=alice_token)["isBookmarkedByMe"]
    alice.request("DELETE", post_path(second_id) + "/bookmark", 204, token=alice_token)
    alice.request("DELETE", post_path(second_id) + "/bookmark", 204, token=alice_token)
    assert len(alice.request("GET", API + "/users/me/bookmarks", 200, token=alice_token)["items"]) == 1
    alice.request("PUT", post_path(carol_post_id) + "/bookmark", 204, token=alice_token)
    assert len(alice.request("GET", API + "/users/me/bookmarks", 200, token=alice_token)["items"]) == 2

    # Seed an existing block until the block API is introduced next milestone.
    db_sql(f'''INSERT INTO "Blocks" ("BlockerId", "BlockedId", "CreatedAt")
        VALUES ({sql_uuid(carol_id)}, {sql_uuid(alice_id)}, now());''')
    alice.request("GET", user_path(carol_id), 404, token=alice_token)
    carol.request("GET", user_path(alice_id), 404, token=carol_token)
    alice.request("PUT", user_path(carol_id) + "/follow", 404, token=alice_token)
    alice.request("GET", post_path(carol_post_id), 404, token=alice_token)
    alice.request("PUT", post_path(carol_post_id) + "/bookmark", 404, token=alice_token)
    alice.request("PUT", post_path(carol_post_id) + "/like", 404, token=alice_token)
    alice.request("POST", post_path(carol_post_id) + "/comments", 404, {"content": "Blocked"}, alice_token)
    assert [item["post"]["id"] for item in alice.request("GET", API + "/users/me/bookmarks", 200, token=alice_token)["items"]] == [first_id]
    alice.request("DELETE", post_path(carol_post_id) + "/bookmark", 204, token=alice_token)
    assert db_sql(f'SELECT count(*) FROM "Bookmarks" WHERE "PostId" = {sql_uuid(carol_post_id)} AND "UserId" = {sql_uuid(alice_id)};') == "0"
    assert carol_post_id not in {post["id"] for post in alice.request("GET", API + "/feed", 200, token=alice_token)["items"]}
    blocked_search = alice.request("GET", API + "/users?query=eng_c_" + suffix, 200, token=alice_token)
    assert blocked_search["items"] == []
    assert carol_id not in {user["id"] for user in alice.request("GET", user_path(bob_id) + "/followers", 200, token=alice_token)["items"]}
    assert carol_id not in {user["id"] for user in alice.request("GET", post_path(first_id) + "/likes", 200, token=alice_token)["items"]}
    assert alice.request("GET", post_path(first_id), 200, token=alice_token)["commentCount"] == 1
    assert alice.request("GET", post_path(first_id) + "/comments?parentCommentId=" + root_id, 200, token=alice_token)["items"] == []

    bob.request("DELETE", post_path(first_id), 204, token=bob_token)
    assert db_sql(f'SELECT count(*) FROM "Comments" WHERE "PostId" = {sql_uuid(first_id)};') == "0"
    assert db_sql(f'SELECT count(*) FROM "Bookmarks" WHERE "PostId" = {sql_uuid(first_id)};') == "0"
    assert db_sql(f'SELECT count(*) FROM "Notifications" WHERE "PostId" = {sql_uuid(first_id)};') == "0"
    assert alice.request("GET", API + "/users/me/bookmarks", 200, token=alice_token)["items"] == []

    document = alice.request("GET", "/openapi/v1.json", 200)
    expected = {
        (API + "/posts/{id}/likes", "get"), (API + "/posts/{id}/comments", "post"),
        (API + "/posts/{id}/comments", "get"), (API + "/comments/{id}", "patch"),
        (API + "/comments/{id}", "delete"), (API + "/posts/{id}/bookmark", "put"),
        (API + "/posts/{id}/bookmark", "delete"), (API + "/users/me/bookmarks", "get"),
        (API + "/users/{id}/follow", "put"), (API + "/users/{id}/follow", "delete"),
        (API + "/users/{id}/followers", "get"), (API + "/users/{id}/following", "get"),
    }
    for path, method in expected:
        assert document["paths"][path][method]["security"] == [{"Bearer": []}]
    count = sum(method in {"get", "post", "put", "patch", "delete"} for methods in document["paths"].values() for method in methods)
    for client, token in [(alice, alice_token), (bob, bob_token), (carol, carol_token)]:
        client.request("POST", API + "/auth/logout", 204, token=token, headers=CSRF)
    print(f"PASS: 12 engagement/social routes, nested reply guards, tombstones, private bookmarks, follow feed, block visibility, transactional notifications; {count} OpenAPI operations")


if __name__ == "__main__":
    main()
