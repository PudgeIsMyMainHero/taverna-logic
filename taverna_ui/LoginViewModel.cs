using taverna_logic;
using taverna_net;

namespace taverna_ui;

public record CharacterOption(CharacterType Type, string Title);

public class LoginViewModel : Observable
{
    public static readonly CharacterOption[] AllCharacters =
    {
        new(CharacterType.Fiona, "Фиона Вспыльчивая"),
        new(CharacterType.Zot, "Волшебник Зот"),
        new(CharacterType.Gerki, "Герки Ловкач"),
        new(CharacterType.Deirdre, "Жрица Дейрдре"),
    };

    public static string TitleOf(CharacterType c) => AllCharacters.First(x => x.Type == c).Title;

    private readonly AppSession session;
    private string name = "Игрок";
    private CharacterOption selectedCharacter = AllCharacters[0];
    private int playersCount = 2;
    private string status = "";
    private string lobbyText = "";
    private bool busy;

    public LoginViewModel(AppSession session)
    {
        this.session = session;
        HostCommand = new RelayCommand(() => _ = ConnectAsync(host: true), () => !Busy);
        JoinCommand = new RelayCommand(() => _ = ConnectAsync(host: false), () => !Busy);

        session.Client.LobbyChanged += () => session.Post(OnLobby);
        session.Client.ErrorReceived += (_, text) => session.Post(() => Status = text);
        session.Client.Disconnected += () => session.Post(() => { if (!session.Client.GameStarted) Status = "Соединение потеряно"; });
    }

    public CharacterOption[] Characters => AllCharacters;
    public int[] PlayerCounts { get; } = { 2, 3, 4 };

    public string Name { get => name; set => Set(ref name, value); }
    public CharacterOption SelectedCharacter { get => selectedCharacter; set => Set(ref selectedCharacter, value); }
    public int PlayersCount { get => playersCount; set => Set(ref playersCount, value); }
    public string Status { get => status; private set => Set(ref status, value); }
    public string LobbyText { get => lobbyText; private set => Set(ref lobbyText, value); }

    public bool Busy
    {
        get => busy;
        private set
        {
            if (!Set(ref busy, value)) return;
            HostCommand.Refresh();
            JoinCommand.Refresh();
        }
    }

    public RelayCommand HostCommand { get; }   // создать игру: сервер запускается в этом приложении
    public RelayCommand JoinCommand { get; }   // присоединиться к игре, которую создали в другом окне

    public event Action? GameStarted;

    private async Task ConnectAsync(bool host)
    {
        if (string.IsNullOrWhiteSpace(Name)) { Status = "Введите имя"; return; }

        Busy = true;
        Status = host ? "Запускаем игру..." : "Подключаемся...";
        try
        {
            if (host)
            {
                var server = new GameServer(PlayersCount);
                var run = server.RunAsync(AppSession.Port, session.Cts.Token);
                if (run.IsFaulted) throw run.Exception!.InnerException!;   // например, порт уже занят
                session.Server = server;
            }

            await session.Client.ConnectAsync(AppSession.Host, AppSession.Port, Name.Trim(), SelectedCharacter.Type);
            Status = "Ждём остальных игроков...";
        }
        catch (Exception e)
        {
            Status = host ? $"Не удалось создать игру: {e.Message}" : "Игра не найдена. Сначала создайте её в другом окне.";
            Busy = false;
        }
    }

    private void OnLobby()
    {
        var c = session.Client;
        LobbyText = "В лобби: " + string.Join(", ", c.Lobby.Select(p => $"{p.Name} ({TitleOf(p.Character)})"));
        if (c.GameStarted) GameStarted?.Invoke();
    }
}