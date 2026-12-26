namespace taverna_ui;

// Всё, что живёт, пока идёт партия на этом клиенте
public class AppSession
{
    public const string Host = "127.0.0.1";
    public const int Port = 5000;

    public GameClient Client { get; } = new();

    // как перекинуть действие в основной поток; в MAUI - MainThread.BeginInvokeOnMainThread
    public Action<Action> Post { get; }

    public AppSession(Action<Action> post) => Post = post;

    public void Close() => Client.Close();
}