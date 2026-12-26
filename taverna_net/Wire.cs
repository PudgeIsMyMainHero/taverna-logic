using XProtocol;

namespace taverna_net;

// TCP - это поток байтов без границ, поэтому перед каждым пакетом пишем его длину (2 байта).
// Сам пакет шифруется целиком твоим XProtocolEncryptor (Rijndael).
// XPacket.Encrypt() не используем: он кладёт шифр в одно поле, а там максимум 255 байт, и состояние игры не влезает.
public static class Wire
{
    public static async Task WriteAsync(Stream stream, XPacket packet)
    {
        var body = XProtocolEncryptor.Encrypt(packet.ToPacket());
        if (body.Length > ushort.MaxValue) throw new IOException("Пакет слишком большой");

        var data = new byte[body.Length + 2];
        data[0] = (byte)(body.Length >> 8);
        data[1] = (byte)body.Length;
        body.CopyTo(data, 2);

        await stream.WriteAsync(data);
        await stream.FlushAsync();
    }

    // ждёт целый пакет; null - другая сторона закрыла соединение
    public static async Task<XPacket?> ReadAsync(Stream stream)
    {
        var head = new byte[2];
        if (!await ReadExactlyAsync(stream, head)) return null;

        var body = new byte[(head[0] << 8) | head[1]];
        if (!await ReadExactlyAsync(stream, body)) return null;

        // мусор или чужой ключ: расшифровать не получится - считаем соединение испорченным
        try
        {
            return XPacket.Parse(XProtocolEncryptor.Decrypt(body))
                   ?? throw new IOException("Испорченный пакет");
        }
        catch (Exception e) when (e is not IOException)
        {
            throw new IOException("Не удалось расшифровать пакет", e);
        }
    }

    private static async Task<bool> ReadExactlyAsync(Stream stream, byte[] buffer)
    {
        int read = 0;
        while (read < buffer.Length)
        {
            int n = await stream.ReadAsync(buffer.AsMemory(read));
            if (n == 0) return false;
            read += n;
        }
        return true;
    }
}