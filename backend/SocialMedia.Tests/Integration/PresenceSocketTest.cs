using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace SocialMedia.Tests.Integration;

public abstract class PresenceSocketTest : ApiTest
{
    protected async Task<WebSocket> Connect(string token, CancellationToken cancellationToken)
    {
        var uri = new Uri("ws://localhost/api/presence?access_token=" + Uri.EscapeDataString(token));
        var socket = await Server.CreateWebSocketClient().ConnectAsync(uri, cancellationToken);
        await Write(socket, "{\"protocol\":\"json\",\"version\":1}", cancellationToken);
        await Read(socket, cancellationToken);
        return socket;
    }

    protected static Task Write(WebSocket socket, string message, CancellationToken cancellationToken) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(message + "\u001e"), WebSocketMessageType.Text, true, cancellationToken);

    // Reads one record at a time so that records sharing a frame are not lost.
    private static async Task<JsonElement> Read(WebSocket socket, CancellationToken cancellationToken)
    {
        var bytes = new List<byte>();
        var next = new byte[1];
        while (true)
        {
            var result = await socket.ReceiveAsync(new ArraySegment<byte>(next), cancellationToken);
            Assert.Equal(WebSocketMessageType.Text, result.MessageType);
            if (result.Count == 0)
                continue;
            if (next[0] == 0x1e)
                return JsonSerializer.Deserialize<JsonElement>(bytes.ToArray());
            bytes.Add(next[0]);
        }
    }

    protected static async Task<JsonElement> ReadType(WebSocket socket, int type, CancellationToken cancellationToken)
    {
        while (true)
        {
            var message = await Read(socket, cancellationToken);
            if (message.TryGetProperty("type", out var value) && value.GetInt32() == type)
                return message;
        }
    }
}
