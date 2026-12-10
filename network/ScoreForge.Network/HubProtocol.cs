using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ScoreForge.Network;

/// <summary>Message types exchanged by the ScoreForge Live Hub (client ⇄ server).</summary>
public static class HubTypes
{
    // Client → Server
    public const string Hello = "hello";             // first frame: display name + role
    public const string Chat = "chat";               // a call-out to every connected player (also relayed back)
    public const string Score = "score";             // a finished Reflex Rush round / shared best score
    public const string LeaderboardRequest = "leaderboard?";
    public const string Ping = "ping";
    public const string Bye = "bye";                 // graceful client disconnect
    // Server → Client
    public const string Welcome = "welcome";
    public const string Ack = "ack";                 // confirmation of a request
    public const string Announce = "announce";       // broadcast typed by the server operator
    public const string ScoreFeed = "score-feed";    // broadcast: somebody posted a score
    public const string Leaderboard = "leaderboard"; // live tournament table
    public const string Clients = "clients";         // who is online now
    public const string Pong = "pong";
    public const string Error = "error";
    public const string Shutdown = "shutdown";       // server is stopping
}

/// <summary>One protocol message. Serialized as UTF-8 JSON.</summary>
public sealed record HubMessage(string Type, string? Text = null, JsonObject? Data = null, string? From = null)
{
    public DateTime SentAt { get; init; } = DateTime.Now;

    public byte[] ToBytes()
    {
        var json = new JsonObject
        {
            ["type"] = Type,
            ["text"] = Text,
            ["from"] = From,
            ["at"] = SentAt.ToString("O"),
            ["data"] = Data?.DeepClone()
        };
        return Encoding.UTF8.GetBytes(json.ToJsonString());
    }

    public static HubMessage FromBytes(byte[] payload)
    {
        string text = Encoding.UTF8.GetString(payload);
        var json = JsonNode.Parse(text) as JsonObject ?? throw new InvalidDataException("Frame is not a JSON object.");
        string type = json["type"]?.GetValue<string>() ?? throw new InvalidDataException("Frame has no type.");
        DateTime at = DateTime.TryParse(json["at"]?.GetValue<string>(), out var t) ? t : DateTime.Now;
        return new HubMessage(type, json["text"]?.GetValue<string>(), json["data"]?.DeepClone() as JsonObject, json["from"]?.GetValue<string>()) { SentAt = at };
    }

    public string Describe() => Type + (From is null ? "" : " from " + From) + (Text is null ? "" : ": " + Text);
}

/// <summary>
/// Message framing over the TCP byte stream.
/// TCP has no message boundaries, so every message is written as
/// [4-byte big-endian length][UTF-8 JSON payload]. The reader always reads the
/// exact number of bytes, so split or merged TCP segments never break a message.
/// </summary>
public static class HubFraming
{
    public const int MaxFrameBytes = 64 * 1024;

    public static async Task WriteAsync(NetworkStream stream, HubMessage message, CancellationToken token)
    {
        byte[] payload = message.ToBytes();
        if (payload.Length > MaxFrameBytes) throw new InvalidDataException("Message is too large.");
        byte[] frame = new byte[4 + payload.Length];
        BinaryPrimitives.WriteInt32BigEndian(frame, payload.Length);
        payload.CopyTo(frame, 4);
        await stream.WriteAsync(frame, token);       // one write call per frame
        await stream.FlushAsync(token);
    }

    /// <summary>Returns null when the remote side closed the connection cleanly.</summary>
    public static async Task<HubMessage?> ReadAsync(NetworkStream stream, CancellationToken token)
    {
        byte[] header = new byte[4];
        if (!await ReadExactAsync(stream, header, token)) return null;
        int length = BinaryPrimitives.ReadInt32BigEndian(header);
        if (length <= 0 || length > MaxFrameBytes) throw new InvalidDataException($"Invalid frame length {length}.");
        byte[] payload = new byte[length];
        if (!await ReadExactAsync(stream, payload, token)) throw new IOException("Connection closed in the middle of a message.");
        return HubMessage.FromBytes(payload);
    }

    private static async Task<bool> ReadExactAsync(NetworkStream stream, byte[] buffer, CancellationToken token)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(offset), token);
            if (read == 0)
            {
                if (offset == 0) return false;   // clean close between messages
                throw new IOException("Connection closed in the middle of a message.");
            }
            offset += read;
        }
        return true;
    }

    /// <summary>Validates user-entered connection settings before any socket is created.</summary>
    public static int ParsePort(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Enter a port number.");
        if (!int.TryParse(text.Trim(), out int port) || port < 1024 || port > 65535)
            throw new ArgumentException("Port must be a whole number between 1024 and 65535.");
        return port;
    }
}

/// <summary>A row of the live tournament table maintained by the server.</summary>
public sealed record LiveScore(string Player, string Game, int Best, int Rounds, DateTime LastUpdate)
{
    public JsonObject ToJson() => new()
    {
        ["player"] = Player, ["game"] = Game, ["best"] = Best, ["rounds"] = Rounds, ["last"] = LastUpdate.ToString("HH:mm:ss")
    };
}
