"""Verify the final 18 routes using the local PostgreSQL API and operator CLI.

Run from the repository root with the development .env exported.
"""

import concurrent.futures
import secrets
import subprocess
import uuid

from smoke_auth import API, CSRF, Client, login
from smoke_engagement import user_path
from smoke_posts import create_post, db_sql, post_path, register, sql_uuid


def conversation_path(conversation_id):
    return API + "/conversations/" + conversation_id


def main():
    alice, bob, carol, moderator = Client(), Client(), Client(), Client()
    suffix = secrets.token_hex(5)
    password = "Aa1" + secrets.token_urlsafe(16)
    alice_id, alice_token = register(alice, "final_a_" + suffix, password)
    bob_id, bob_token = register(bob, "final_b_" + suffix, password)
    carol_id, carol_token = register(carol, "final_c_" + suffix, password)
    moderator_name = "final_mod_" + suffix
    moderator_id, _ = register(moderator, moderator_name, password)
    subprocess.run(["dotnet", "run", "--no-build", "--project", "backend/SocialMedia.Api/SocialMedia.Api.csproj", "--", "grant-moderator", moderator_name],
                   stdout=subprocess.PIPE, check=True, text=True)
    moderator_token = login(moderator, moderator_name, password)

    alice.request("PUT", user_path(bob_id) + "/follow", 204, token=alice_token)
    bob.request("PUT", user_path(alice_id) + "/follow", 204, token=bob_token)
    bob.request("PUT", user_path(carol_id) + "/follow", 204, token=bob_token)
    suggestions = alice.request("GET", API + "/users/suggestions?pageSize=100", 200, token=alice_token)["items"]
    assert suggestions[0]["user"]["id"] == carol_id and suggestions[0]["mutualFollowCount"] == 1
    assert all(item["user"]["id"] not in {alice_id, bob_id} for item in suggestions)

    alice_post = create_post(alice, alice_token, "Pin me " + suffix)
    another = create_post(alice, alice_token, "Another pin " + suffix)
    bob_post = create_post(bob, bob_token, "Search marker " + suffix)
    carol_post = create_post(carol, carol_token, "Search marker " + suffix)
    a_id, a2_id, b_id, c_id = alice_post["id"], another["id"], bob_post["id"], carol_post["id"]
    alice.request("PUT", API + "/users/me/pinned-post", 204, {"postId": a_id}, alice_token)
    assert bob.request("GET", user_path(alice_id), 200, token=bob_token)["pinnedPostId"] == a_id
    alice.request("PUT", API + "/users/me/pinned-post", 403, {"postId": b_id}, alice_token)
    assert alice.request("GET", post_path(a_id), 200, token=alice_token)["isPinned"]
    alice.request("PUT", API + "/users/me/pinned-post", 204, {"postId": a2_id}, alice_token)
    assert not alice.request("GET", post_path(a_id), 200, token=alice_token)["isPinned"]
    assert alice.request("GET", post_path(a2_id), 200, token=alice_token)["isPinned"]
    alice.request("PUT", API + "/users/me/pinned-post", 204, {"postId": None}, alice_token)
    assert alice.request("GET", user_path(alice_id), 200, token=alice_token)["pinnedPostId"] is None

    first_page = alice.request("GET", API + "/posts/search?query=Search%20marker%20" + suffix + "&limit=1", 200, token=alice_token)
    second_page = alice.request("GET", API + "/posts/search?query=Search%20marker%20" + suffix + "&limit=1&cursor=" + first_page["nextCursor"], 200, token=alice_token)
    assert {first_page["items"][0]["id"], second_page["items"][0]["id"]} == {b_id, c_id}
    assert second_page["nextCursor"] is None
    alice.request("GET", API + "/posts/search?query=%20", 400, token=alice_token)

    alice.request("PUT", post_path(b_id) + "/like", 204, token=alice_token)
    root = alice.request("POST", post_path(b_id) + "/comments", 201, {"content": "A comment"}, alice_token)
    bob_reply = bob.request("POST", post_path(b_id) + "/comments", 201, {"content": "Reply", "parentCommentId": root["id"]}, bob_token)
    inbox = bob.request("GET", API + "/notifications?limit=1", 200, token=bob_token)
    assert inbox["unreadCount"] == 3 and inbox["nextCursor"]
    notifications = bob.request("GET", API + "/notifications", 200, token=bob_token)["items"]
    assert {notice["type"] for notice in notifications} == {"Follow", "PostLike", "Comment"}
    notice_id = inbox["items"][0]["id"]
    alice.request("PATCH", API + "/notifications/" + notice_id + "/read", 404, token=alice_token)
    alice.request("DELETE", API + "/notifications/" + notice_id, 404, token=alice_token)
    bob.request("PATCH", API + "/notifications/" + notice_id + "/read", 204, token=bob_token)
    read_at = next(item["readAt"] for item in bob.request("GET", API + "/notifications", 200, token=bob_token)["items"] if item["id"] == notice_id)
    bob.request("PATCH", API + "/notifications/" + notice_id + "/read", 204, token=bob_token)
    assert next(item["readAt"] for item in bob.request("GET", API + "/notifications", 200, token=bob_token)["items"] if item["id"] == notice_id) == read_at
    assert bob.request("GET", API + "/notifications?unreadOnly=true", 200, token=bob_token)["unreadCount"] == 2
    bob.request("POST", API + "/notifications/read-all", 204, token=bob_token)
    assert bob.request("GET", API + "/notifications?unreadOnly=true", 200, token=bob_token)["items"] == []
    bob.request("DELETE", API + "/notifications/" + notice_id, 204, token=bob_token)
    bob.request("DELETE", API + "/notifications/" + notice_id, 404, token=bob_token)

    alice.request("POST", API + "/conversations", 400, {"userId": alice_id}, alice_token)
    ab = alice.request("POST", API + "/conversations", 201, {"userId": bob_id}, alice_token)
    ab_id = ab["id"]
    assert ab["lastMessage"] is None and ab["otherUser"]["id"] == bob_id and ab["unreadCount"] == 0
    assert bob.request("POST", API + "/conversations", 200, {"userId": alice_id}, bob_token)["id"] == ab_id
    def open_conversation(index):
        if index % 2 == 0:
            return Client().request("POST", API + "/conversations", (200, 201), {"userId": carol_id}, alice_token)
        return Client().request("POST", API + "/conversations", (200, 201), {"userId": alice_id}, carol_token)

    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:
        opened = list(pool.map(open_conversation, range(6)))
    assert len({conversation["id"] for conversation in opened}) == 1
    ac_id = opened[0]["id"]
    assert db_sql(f'''SELECT count(*) FROM "Conversations" WHERE ("FirstUserId"={sql_uuid(alice_id)} AND "SecondUserId"={sql_uuid(carol_id)})
        OR ("FirstUserId"={sql_uuid(carol_id)} AND "SecondUserId"={sql_uuid(alice_id)});''') == "1"
    ac_message = carol.request("POST", conversation_path(ac_id) + "/messages", 201, {"content": "Separate conversation"}, carol_token)
    first = alice.request("POST", conversation_path(ab_id) + "/messages", 201, {"content": "First"}, alice_token)
    second = bob.request("POST", conversation_path(ab_id) + "/messages", 201, {"content": "Second"}, bob_token)
    third = alice.request("POST", conversation_path(ab_id) + "/messages", 201, {"content": "Third"}, alice_token)
    assert first["sequence"] < second["sequence"] < third["sequence"]
    alice.request("POST", conversation_path(ab_id) + "/messages", 400, {"content": "  "}, alice_token)
    carol.request("GET", conversation_path(ab_id) + "/messages", 404, token=carol_token)
    carol.request("POST", conversation_path(ab_id) + "/messages", 404, {"content": "Unauthorized"}, carol_token)
    carol.request("PATCH", conversation_path(ab_id) + "/read", 404, {"messageId": first["id"]}, carol_token)
    history1 = bob.request("GET", conversation_path(ab_id) + "/messages?limit=2", 200, token=bob_token)
    history2 = bob.request("GET", conversation_path(ab_id) + "/messages?limit=2&before=" + str(history1["nextBefore"]), 200, token=bob_token)
    assert [message["id"] for message in history1["items"] + history2["items"]] == [third["id"], second["id"], first["id"]]
    assert history2["nextBefore"] is None
    bob_list = bob.request("GET", API + "/conversations", 200, token=bob_token)["items"]
    assert bob_list[0]["lastMessage"]["id"] == third["id"] and bob_list[0]["unreadCount"] == 2
    bob.request("PATCH", conversation_path(ab_id) + "/read", 404, {"messageId": ac_message["id"]}, bob_token)
    bob.request("PATCH", conversation_path(ab_id) + "/read", 204, {"messageId": first["id"]}, bob_token)
    assert bob.request("GET", API + "/conversations", 200, token=bob_token)["items"][0]["unreadCount"] == 1
    bob.request("PATCH", conversation_path(ab_id) + "/read", 204, {"messageId": third["id"]}, bob_token)
    bob.request("PATCH", conversation_path(ab_id) + "/read", 204, {"messageId": first["id"]}, bob_token)
    assert bob.request("GET", API + "/conversations", 200, token=bob_token)["items"][0]["unreadCount"] == 0
    conv1 = alice.request("GET", API + "/conversations?limit=1", 200, token=alice_token)
    conv2 = alice.request("GET", API + "/conversations?limit=1&cursor=" + conv1["nextCursor"], 200, token=alice_token)
    assert {conv1["items"][0]["id"], conv2["items"][0]["id"]} == {ab_id, ac_id}

    alice.request("PUT", user_path(alice_id) + "/block", 400, token=alice_token)
    alice.request("PUT", user_path(str(uuid.uuid4())) + "/block", 404, token=alice_token)
    alice.request("PUT", user_path(bob_id) + "/block", 204, token=alice_token)
    alice.request("PUT", user_path(bob_id) + "/block", 204, token=alice_token)
    assert [user["id"] for user in alice.request("GET", API + "/users/me/blocks", 200, token=alice_token)["items"]] == [bob_id]
    assert bob.request("GET", API + "/users/me/blocks", 200, token=bob_token)["items"] == []
    assert db_sql(f'''SELECT count(*) FROM "Follows" WHERE ("FollowerId"={sql_uuid(alice_id)} AND "FolloweeId"={sql_uuid(bob_id)})
        OR ("FollowerId"={sql_uuid(bob_id)} AND "FolloweeId"={sql_uuid(alice_id)});''') == "0"
    assert all(item["actor"]["id"] != bob_id for item in alice.request("GET", API + "/notifications", 200, token=alice_token)["items"])
    alice.request("GET", post_path(b_id), 404, token=alice_token)
    alice.request("POST", API + "/conversations", 404, {"userId": bob_id}, alice_token)
    bob.request("POST", conversation_path(ab_id) + "/messages", 404, {"content": "Blocked"}, bob_token)
    alice.request("GET", conversation_path(ab_id) + "/messages", 404, token=alice_token)
    assert ab_id not in {item["id"] for item in alice.request("GET", API + "/conversations", 200, token=alice_token)["items"]}
    bob.request("PUT", user_path(alice_id) + "/block", 204, token=bob_token)
    alice.request("DELETE", user_path(bob_id) + "/block", 204, token=alice_token)
    alice.request("GET", user_path(bob_id), 404, token=alice_token)
    bob.request("DELETE", user_path(alice_id) + "/block", 204, token=bob_token)
    assert not alice.request("GET", user_path(bob_id), 200, token=alice_token)["isFollowedByMe"]
    assert len(alice.request("GET", conversation_path(ab_id) + "/messages", 200, token=alice_token)["items"]) == 3

    def report(client, token, target_type, target_id, reason="Test report"):
        return client.request("POST", API + "/reports", 201, {"targetType": target_type, "targetId": target_id, "reason": reason}, token)

    def resolve(report_id, decision):
        return moderator.request("PATCH", API + "/moderation/reports/" + report_id, 200,
                                 {"decision": decision, "notes": "Reviewed test fixture"}, moderator_token)

    bob.request("POST", API + "/reports", 400, {"targetType": "Post", "targetId": b_id, "reason": "Own post"}, bob_token)
    alice.request("POST", API + "/reports", 400, {"targetType": "invalid", "targetId": b_id, "reason": "Invalid"}, alice_token)
    post_report = report(alice, alice_token, "Post", b_id)
    alice.request("POST", API + "/reports", 409, {"targetType": "Post", "targetId": b_id, "reason": "Duplicate"}, alice_token)
    comment_report = report(alice, alice_token, "Comment", bob_reply["id"])
    user_report = report(alice, alice_token, "User", carol_id)
    dismissed = report(bob, bob_token, "Post", a_id)
    alice.request("GET", API + "/moderation/reports", 403, token=alice_token)
    alice.request("PATCH", API + "/moderation/reports/" + post_report["id"], 403, {"decision": "hide", "notes": "Not allowed"}, alice_token)
    queue = moderator.request("GET", API + "/moderation/reports?pageSize=100", 200, token=moderator_token)["items"]
    assert {post_report["id"], comment_report["id"], user_report["id"], dismissed["id"]} <= {item["id"] for item in queue}
    moderator.request("PATCH", API + "/moderation/reports/" + user_report["id"], 400, {"decision": "hide", "notes": "Wrong action"}, moderator_token)
    assert resolve(comment_report["id"], "hide")["status"] == "Resolved"
    assert alice.request("GET", post_path(b_id) + "/comments?parentCommentId=" + root["id"], 200, token=alice_token)["items"] == []
    bob.request("PUT", API + "/users/me/pinned-post", 204, {"postId": b_id}, bob_token)
    alice.request("PUT", post_path(b_id) + "/bookmark", 204, token=alice_token)
    resolution = resolve(post_report["id"], "hide")
    assert resolution["resolvedById"] == moderator_id and resolution["status"] == "Resolved"
    alice.request("GET", post_path(b_id), 404, token=alice_token)
    assert alice.request("GET", API + "/users/me/bookmarks", 200, token=alice_token)["items"] == []
    assert alice.request("GET", user_path(bob_id), 200, token=alice_token)["pinnedPostId"] is None
    previous_stamps = db_sql(f'SELECT "ConcurrencyStamp" || \':\' || "SecurityStamp" FROM "Users" WHERE "Id" = {sql_uuid(carol_id)};')
    assert resolve(user_report["id"], "deactivate")["status"] == "Resolved"
    changed_stamps = db_sql(f'SELECT "ConcurrencyStamp" || \':\' || "SecurityStamp" FROM "Users" WHERE "Id" = {sql_uuid(carol_id)};')
    assert previous_stamps != changed_stamps
    carol.request("GET", API + "/users/me", 401, token=carol_token)
    alice.request("GET", user_path(carol_id), 404, token=alice_token)
    assert resolve(dismissed["id"], "dismiss")["status"] == "Dismissed"
    assert bob.request("GET", post_path(a_id), 200, token=bob_token)["id"] == a_id
    moderator.request("PATCH", API + "/moderation/reports/" + post_report["id"], 409,
                      {"decision": "hide", "notes": "Already handled"}, moderator_token)
    assert alice.request("GET", API + "/posts/search?query=Search%20marker%20" + suffix, 200, token=alice_token)["items"] == []

    document = alice.request("GET", "/openapi/v1.json", 200)
    expected = {
        ("/users/{id}/block", "put"), ("/users/{id}/block", "delete"), ("/notifications", "get"),
        ("/notifications/{id}/read", "patch"), ("/notifications/read-all", "post"), ("/reports", "post"),
        ("/moderation/reports", "get"), ("/moderation/reports/{id}", "patch"), ("/users/me/pinned-post", "put"),
        ("/posts/search", "get"), ("/users/me/blocks", "get"), ("/notifications/{id}", "delete"), ("/users/suggestions", "get"),
        ("/conversations", "post"), ("/conversations", "get"), ("/conversations/{id}/messages", "get"),
        ("/conversations/{id}/messages", "post"), ("/conversations/{id}/read", "patch"),
    }
    for path, method in expected:
        assert document["paths"][API + path][method]["security"] == [{"Bearer": []}]
    count = sum(method in {"get", "post", "put", "patch", "delete"} for methods in document["paths"].values() for method in methods)
    assert count == 51, f"Expected 51 OpenAPI routes, got {count}"
    for client, token in [(alice, alice_token), (bob, bob_token), (moderator, moderator_token)]:
        client.request("POST", API + "/auth/logout", 204, token=token, headers=CSRF)
    print("PASS: final 18 routes, block/unblock, private notification inbox, role-based moderation, pin/search/suggestions, chats and read state; 51 OpenAPI operations")


if __name__ == "__main__":
    main()
