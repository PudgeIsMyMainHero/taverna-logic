using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using XProtocol;

namespace taverna_net;

// Пакет по TCP: 2 байта длины (big-endian), затем сам XPacket (зашифрованный).
// В зашифрованное поле помещается максимум 255 байт: 48 байт соль+IV и выравнивание до 16 байт,
// значит сам пакет до шифрования не может быть длиннее 191 байта.
public static class Wire
{
    public const int MaxPlainSize = 191;

    public static byte[] Pack(XPacket packet, bool encrypt = true)
    {
        var plain = packet.ToPacket();
        if (encrypt && plain.Length > MaxPlainSize)
            throw new InvalidOperationException($"Пакет {plain.Length} байт не влезает в шифрование (максимум {MaxPlainSize})");

        var body = encrypt ? packet.Encrypt()!.ToPacket() : plain;
        var result = new byte[body.Length + 2];
        result[0] = (byte)(body.Length >> 8);
        result[1] = (byte)body.Length;
        body.CopyTo(result, 2);
        return result;
    }

    public static async Task WriteAsync(Stream stream, XPacket packet, bool encrypt = true)
    {
        var bytes = Pack(packet, encrypt);
        await stream.WriteAsync(bytes);
        await stream.FlushAsync();
    }

    // null - соединение закрыто
    public static async Task<XPacket?> ReadAsync(Stream stream, CancellationToken ct = default)
    {
        var head = new byte[2];
        if (!await ReadExactAsync(stream, head, ct)) return null;

        var body = new byte[(head[0] << 8) | head[1]];
        if (!await ReadExactAsync(stream, body, ct)) return null;

        return XPacket.Parse(body);   // зашифрованный пакет Parse расшифрует сам
    }

    private static async Task<bool> ReadExactAsync(Stream stream, byte[] buffer, CancellationToken ct)
    {
        int read = 0;
        while (read < buffer.Length)
        {
            var n = await stream.ReadAsync(buffer.AsMemory(read), ct);
            if (n == 0) return false;
            read += n;
        }
        return true;
    }
}