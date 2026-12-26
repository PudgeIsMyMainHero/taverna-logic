using System.Net.Sockets;
using taverna_logic;
using taverna_net;

namespace taverna_server;

// Одно подключение: читает пакеты своего игрока и передаёт их серверу (как ClientObject в примере с Metanit)
public class ClientObject
{
    private readonly TcpClient client;
    private readonly ServerObject server;

    public NetworkStream Stream { get; }
    public string Id { get; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "";
    public CharacterType Character { get; set; }
    public int Index { get; set; } = -1;     // номер игрока в партии; -1 - ещё не вошёл

    public ClientObject(TcpClient client, ServerObject server)
    {
        this.client = client;
        this.server = server;
        Stream = client.GetStream();
    }

    public async Task ProcessAsync()
    {
        try
        {
            while (true)
            {
                var packet = await Wire.ReadAsync(Stream);
                if (packet == null) break;       // клиент закрыл соединение
                await server.HandleAsync(this, packet);
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException) { }
        finally
        {
            server.Disconnect(this);
        }
    }

    public void Close() => client.Close();
}