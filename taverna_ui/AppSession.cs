using taverna_net;

namespace taverna_ui;

// Всё, что живёт, пока идёт партия: клиент и (если мы хозяин) сервер в этом же процессе
public class AppSession
{
    public const string Host = "127.0.0.1";
    public const int Port = 5000;

    public GameClient Client { get; } = new();
    public GameServer? Server { get; set; }
    public CancellationTokenSource Cts { get; } = new();

    // как перекинуть действие в основной поток; в MAUI - MainThread.BeginInvokeOnMainThread
    public Action<Action> Post { get; }

    public AppSession(Action<Action> post) => Post = post;

    public async Task CloseAsync()
    {
        await Client.DisposeAsync();
        Cts.Cancel();
    }
}