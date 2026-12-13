using System;
using System.Text;

namespace Quest.Net;

/// <summary>
/// One message on the wire: its type (see NetMessages) and its payload as JSON text.
/// Transports that carry raw bytes (ENet, Steam) send ToBytes() and rebuild it with FromBytes().
/// </summary>
public sealed record NetPacket(string Type, string Json)
{
    private const char Separator = '\n';

    /// <summary>"type\njson" in UTF-8. Message types never contain a line break, so the first one splits them.</summary>
    public byte[] ToBytes() => Encoding.UTF8.GetBytes(Type + Separator + Json);

    /// <summary>The packet in these bytes, or null when they are not one (garbage from the network).</summary>
    public static NetPacket FromBytes(byte[] bytes)
    {
        string text;
        try { text = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes); }
        catch (ArgumentException) { return null; }
        int split = text.IndexOf(Separator);
        return split > 0 ? new NetPacket(text[..split], text[(split + 1)..]) : null;
    }
}
