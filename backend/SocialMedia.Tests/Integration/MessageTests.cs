using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SocialMedia.Api.Features.Messages;

namespace SocialMedia.Tests.Integration;

public sealed class MessageTests : ApiTest
{
    [Fact]
    public async Task Simultaneous_conversation_open_creates_single_pair_and_two_read_states()
    {
        var (a, alice, _) = await Register("alice");
        var (b, bob, _) = await Register("bob");
        await Expect(alice, "POST", "/conversations", 400, new OpenConversationRequest(a.Id));
        await Expect(alice, "POST", "/conversations", 400, new OpenConversationRequest(Guid.Empty));
        await Expect(alice, "POST", "/conversations", 404, new OpenConversationRequest(Guid.NewGuid()));
        var results = await Task.WhenAll(alice.PostAsJsonAsync(Api + "/conversations", new OpenConversationRequest(b.Id)),
            bob.PostAsJsonAsync(Api + "/conversations", new OpenConversationRequest(a.Id)));
        try
        {
            Assert.Equal(new[] { 200, 201 }, results.Select(response => (int)response.StatusCode).Order());
            var first = (await results[0].Content.ReadFromJsonAsync<ConversationResponse>())!;
            var second = (await results[1].Content.ReadFromJsonAsync<ConversationResponse>())!;
            Assert.Equal(first.Id, second.Id);
            Assert.EndsWith($"/api/v1/conversations/{first.Id}/messages", results.Single(result => (int)result.StatusCode == 201).Headers.Location!.ToString());
            Assert.Equal(b.Id, first.OtherUser.Id);
            Assert.Equal(a.Id, second.OtherUser.Id);
            Assert.Equal(1, await InDb(db => db.Conversations.CountAsync()));
            Assert.Equal(2, await InDb(db => db.ConversationReadStates.CountAsync()));
        }
        finally
        {
            foreach (var result in results) result.Dispose();
        }
    }

    [Fact]
    public async Task Message_history_and_read_watermark_are_private_ordered_and_monotonic()
    {
        var (_, alice, _) = await Register("alice");
        var (b, bob, _) = await Register("bob");
        var (c, carol, _) = await Register("carol");
        var ab = await Json<ConversationResponse>(alice, "POST", "/conversations", 201, new OpenConversationRequest(b.Id));
        var ac = await Json<ConversationResponse>(alice, "POST", "/conversations", 201, new OpenConversationRequest(c.Id));
        var path = $"/conversations/{ab.Id}";
        await Expect(carol, "GET", path + "/messages", 404);
        await Expect(carol, "POST", path + "/messages", 404, new SendMessageRequest("intruder"));
        await Expect(carol, "PATCH", path + "/read", 404, new ReadConversationRequest(Guid.NewGuid()));
        foreach (var invalid in new[] { "", " ", "bad\0text", new string('x', 2001) })
            await Expect(alice, "POST", path + "/messages", 400, new SendMessageRequest(invalid));
        var first = await Json<MessageResponse>(bob, "POST", path + "/messages", 201, new SendMessageRequest(" hello "));
        var own = await Json<MessageResponse>(alice, "POST", path + "/messages", 201, new SendMessageRequest("reply"));
        var last = await Json<MessageResponse>(bob, "POST", path + "/messages", 201, new SendMessageRequest(new string('x', 2000)));
        var foreign = await Json<MessageResponse>(carol, "POST", $"/conversations/{ac.Id}/messages", 201, new SendMessageRequest("other"));
        Assert.Equal("hello", first.Content);
        Assert.True(first.Sequence < own.Sequence && own.Sequence < last.Sequence);
        var page1 = await Json<MessagePageResponse>(alice, "GET", path + "/messages?limit=2", 200);
        var page2 = await Json<MessagePageResponse>(alice, "GET", path + $"/messages?limit=2&before={page1.NextBefore}", 200);
        Assert.Equal(new[] { last.Id, own.Id, first.Id }, page1.Items.Concat(page2.Items).Select(message => message.Id));
        Assert.Null(page2.NextBefore);
        var raw = await Json<JsonElement>(alice, "GET", path + "/messages?limit=1", 200);
        Assert.Equal(JsonValueKind.Number, raw.GetProperty("nextBefore").ValueKind);
        Assert.Equal(last.Sequence, raw.GetProperty("nextBefore").GetInt64());
        Assert.Equal(last.Id, raw.GetProperty("items")[0].GetProperty("id").GetGuid());
        var conversations = await Json<ConversationPageResponse>(alice, "GET", "/conversations?limit=1", 200);
        Assert.Equal(ac.Id, Assert.Single(conversations.Items).Id);
        var next = await Json<ConversationPageResponse>(alice, "GET", $"/conversations?limit=1&cursor={conversations.NextCursor}", 200);
        var current = Assert.Single(next.Items);
        Assert.Equal(ab.Id, current.Id);
        Assert.Equal(last.Id, current.LastMessage!.Id);
        Assert.Equal(2, current.UnreadCount);
        await Expect(alice, "PATCH", path + "/read", 404, new ReadConversationRequest(foreign.Id));
        await Expect(alice, "PATCH", path + "/read", 400, new ReadConversationRequest(Guid.Empty));
        await Expect(alice, "PATCH", path + "/read", 204, new ReadConversationRequest(last.Id));
        await Expect(alice, "PATCH", path + "/read", 204, new ReadConversationRequest(first.Id));
        var loaded = await Json<ConversationPageResponse>(alice, "GET", "/conversations", 200);
        Assert.Equal(0, loaded.Items.Single(item => item.Id == ab.Id).UnreadCount);
        Assert.Equal(1, loaded.Items.Single(item => item.Id == ac.Id).UnreadCount);
        Assert.Equal(1, Assert.Single((await Json<ConversationPageResponse>(bob, "GET", "/conversations", 200)).Items).UnreadCount);
        await Expect(alice, "GET", path + "/messages?before=0", 400);
        await Expect(alice, "GET", "/conversations?cursor=invalid", 400);
        Assert.Equal(4, await InDb(db => db.Messages.CountAsync()));
    }
}
