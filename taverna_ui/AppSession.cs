namespace taverna_ui;

public class AppSession
{
    public const string Host = "127.0.0.1";
    public const int Port = 5000;

    public GameClient Client { get; } = new();
    public Action<Action> Post { get; }

    public AppSession(Action<Action> post) => Post = post;

}