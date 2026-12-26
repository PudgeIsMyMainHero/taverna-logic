using taverna_logic;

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
    private string status = "";
    private string lobbyText = "";
    private bool busy;

    public LoginViewModel(AppSession session)
    {
        this.session = session;
        ConnectCommand = new RelayCommand(() => _ = ConnectAsync(), () => !Busy);

        session.Client.LobbyChanged += () => session.Post(OnLobby);
        session.Client.ErrorReceived += (_, text) => session.Post(() =>
        {
            Status = text;
            Busy = false;   // имя или персонаж заняты - можно поправить и нажать ещё раз
        });
        session.Client.Disconnected += () => session.Post(() => { if (!session.Client.GameStarted) Status = "Соединение потеряно"; });
    }

    public CharacterOption[] Characters => AllCharacters;

    public string Name { get => name; set => Set(ref name, value); }
    public CharacterOption SelectedCharacter { get => selectedCharacter; set => Set(ref selectedCharacter, value); }
    public string Status { get => status; private set => Set(ref status, value); }
    public string LobbyText { get => lobbyText; private set => Set(ref lobbyText, value); }

    public bool Busy
    {
        get => busy;
        private set
        {
            if (Set(ref busy, value)) ConnectCommand.Refresh();
        }
    }

    public RelayCommand ConnectCommand { get; }

    public event Action? GameStarted;

    private async Task ConnectAsync()
    {
        if (string.IsNullOrWhiteSpace(Name)) { Status = "Введите имя"; return; }

        Busy = true;
        Status = "Подключаемся...";
        try
        {
            if (!session.Client.IsConnected)
                await session.Client.ConnectAsync(AppSession.Host, AppSession.Port);

            await session.Client.JoinAsync(Name.Trim(), SelectedCharacter.Type);
            Status = "Ждём остальных игроков...";
        }
        catch (Exception)
        {
            Status = "Сервер не найден. Сначала запустите серверный проект (taverna_server).";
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