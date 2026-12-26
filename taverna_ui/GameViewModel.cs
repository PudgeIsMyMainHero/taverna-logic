using System.Collections.ObjectModel;
using taverna_logic;
using taverna_logic.Models;
using taverna_logic.Services;
using taverna_net;
using XProtocol;

namespace taverna_ui;

public class PlayerVM : Observable
{
    public int Index { get; init; }
    public string Title { get; init; } = "";
    public string Stats { get; init; } = "";
    public string Cards { get; init; } = "";
    public string Marker { get; init; } = "";
    public string Portrait { get; init; } = "";
    public bool IsOut { get; init; }
    public bool IsMe { get; init; }
    public bool IsCurrent { get; init; }
    public RelayCommand Click { get; init; } = null!;
}

public class HandCardVM : Observable
{
    public int Index { get; init; }
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string ImagePath { get; init; } = "";
    public bool Playable { get; init; }
    public bool Marked { get; init; }          // отмечена на сброс
    public RelayCommand Click { get; init; } = null!;
    public RelayCommand Hover { get; init; } = null!;     // курсор над картой - показать её крупно
    public RelayCommand Unhover { get; init; } = null!;
}

public class DrinkVM
{
    public string Name { get; init; } = "";
    public string ImagePath { get; init; } = "";
    public RelayCommand Hover { get; init; } = null!;
    public RelayCommand Unhover { get; init; } = null!;
}

public class GameViewModel : Observable
{
    private readonly AppSession session;
    private ClientState? s;

    // карта, для которой выбираем цель
    private (int Hand, CommandKind Kind, CharacterCard Card)? pending;
    private readonly HashSet<int> marked = new();

    private string status = "Ждём начала...";
    private string lastError = "";
    private string stackText = "";
    private string tableText = "";
    private string hint = "";
    private bool gameOver;

    // крупный просмотр карты по наведению
    private string previewPath = "";
    private string previewName = "";
    private string potText = "";
    private bool isRound;

    public GameViewModel(AppSession session)
    {
        this.session = session;
        var c = session.Client;

        DiscardCommand = new RelayCommand(Discard, () => CanDiscard);
        SkipCommand = new RelayCommand(() => Send(Packets.Command(CommandKind.Skip)), () => CanSkip);
        CarouseCommand = new RelayCommand(() => Send(Packets.Command(CommandKind.Carouse)), () => CanCarouse);
        PassCommand = new RelayCommand(() => Send(Packets.Command(CommandKind.Pass)), () => CanPass);
        PassGambleCommand = new RelayCommand(() => Send(Packets.Command(CommandKind.PassGamble)), () => CanPassGamble);
        CancelCommand = new RelayCommand(() => { pending = null; Rebuild(); }, () => pending != null);

        c.StateChanged += snap => session.Post(() => Refresh(snap));
        c.ErrorReceived += (_, text) => session.Post(() => LastError = text);
        c.Disconnected += () => session.Post(() => { if (!gameOver) Status = "Соединение с сервером потеряно"; });

        // клиент мог получить первый снимок до создания этого экрана
        var first = c.State.Ready ? c.State : null;
        if (first != null) Refresh(first);
    }

    public ObservableCollection<PlayerVM> Players { get; } = new();
    public ObservableCollection<HandCardVM> Hand { get; } = new();

    public string Status { get => status; private set => Set(ref status, value); }
    public string LastError { get => lastError; private set => Set(ref lastError, value); }
    public string StackText { get => stackText; private set => Set(ref stackText, value); }
    public string TableText { get => tableText; private set => Set(ref tableText, value); }
    public string Hint { get => hint; private set => Set(ref hint, value); }
    public bool GameOver { get => gameOver; private set => Set(ref gameOver, value); }

    // последняя сыгранная карта приходит с сервера и остаётся на столе, пока не сыграют новую
    public string LastCardImagePath => s?.LastPlayed?.ImagePath ?? "";
    public string LastCardName => s?.LastPlayed?.Name ?? "";
    public string LastCardBy { get; private set; } = "";
    public bool HasLastCard => s?.LastPlayed != null;

    // выпивка, раскрытая последней (с прицепами)
    public ObservableCollection<DrinkVM> RevealedDrinks { get; } = new();
    public bool HasRevealedDrinks => RevealedDrinks.Count > 0;

    public bool IsRound { get => isRound; private set => Set(ref isRound, value); }
    public string PotText { get => potText; private set => Set(ref potText, value); }

    public string PreviewImagePath { get => previewPath; private set => Set(ref previewPath, value); }
    public string PreviewName { get => previewName; private set => Set(ref previewName, value); }
    public bool HasPreview => previewPath != "";

    public RelayCommand ShowLastCommand => new(() => ShowPreview(LastCardImagePath, LastCardName));
    public RelayCommand HidePreviewCommand => new(HidePreview);

    public void ShowPreview(string path, string name)
    {
        PreviewImagePath = path;
        PreviewName = name;
        Raise(nameof(HasPreview));
    }

    public void HidePreview()
    {
        PreviewImagePath = "";
        PreviewName = "";
        Raise(nameof(HasPreview));
    }

    public RelayCommand DiscardCommand { get; }
    public RelayCommand SkipCommand { get; }
    public RelayCommand CarouseCommand { get; }
    public RelayCommand PassCommand { get; }
    public RelayCommand PassGambleCommand { get; }
    public RelayCommand CancelCommand { get; }

    // ---------- что сейчас можно ----------

    private int Me => session.Client.State.MyIndex;
    private bool Round => s is { Table.RoundActive: true };
    private bool Window => s is { Stack.Count: > 0 };

    private bool MyTurnPhase(Phase phase) =>
        s is { IsOver: false } && !Window && !Round && s.Table.Current == Me && s.Phase == phase;

    public bool CanDiscard => MyTurnPhase(Phase.DiscardAndDraw);
    public bool CanSkip => MyTurnPhase(Phase.Action);
    public bool CanCarouse => MyTurnPhase(Phase.Drink);
    public bool CanOrder => MyTurnPhase(Phase.OrderDrink);
    public bool CanPass => s is { IsOver: false } && Window && s.Waiting == Me;
    public bool CanPassGamble => s is { IsOver: false } && !Window && Round && s.Table.Turn == Me;

    // ---------- обновление экрана ----------

    public void Refresh(ClientState snapshot)
    {
        if (s != null && s.Hand.Count != snapshot.Hand.Count) HidePreview();   // карта ушла - курсор над ней уже не держим
        s = snapshot;
        if (pending != null && (s.Hand.Count <= pending.Value.Hand || s.Hand[pending.Value.Hand].Card != pending.Value.Card))
            pending = null;   // рука изменилась, выбор цели устарел
        marked.RemoveWhere(i => i >= s.Hand.Count);
        Rebuild();
    }

    private void Rebuild()
    {
        if (s is null) return;
        var names = session.Client.Lobby;
        string NameOf(int i) => i is >= 0 and < 4 && i < names.Count ? names[i].Name : "?";

        // планшеты игроков
        Players.Clear();
        for (int i = 0; i < 4; i++)
        {
            if (s.Players[i] is not { } p) continue;
            int idx = i;
            Players.Add(new PlayerVM
            {
                Index = i,
                Portrait = (CharacterType)p.Character switch
                {
                    CharacterType.Fiona => "fiona.png",
                    CharacterType.Gerki => "gerki.png",
                    CharacterType.Deirdre => "deirdre.png",
                    CharacterType.Zot => "zot.png",
                    _ => ""
                },
                Title = $"{NameOf(i)} — {LoginViewModel.TitleOf((CharacterType)p.Character)}" + (i == Me ? " (вы)" : ""),
                Stats = $"Золото {p.Gold} · Стойкость {p.Fortitude} · Опьянение {p.Alcohol}",
                Cards = $"рука {p.HandCount} · колода {p.DeckCount} · сброс {p.DiscardCount} · выпивка {p.DrinkCount}",
                Marker = p.IsOut ? "выбыл" : s.Waiting == i ? "ответ…" : (!Window && !Round && s.Table.Current == i) ? "ходит" : "",
                IsOut = p.IsOut,
                IsMe = i == Me,
                IsCurrent = s.Table.Current == i,
                Click = new RelayCommand(() => ClickPlayer(idx))
            });
        }

        // моя рука
        Hand.Clear();
        for (int i = 0; i < s.Hand.Count; i++)
        {
            int idx = i;
            var h = s.Hand[i];
            Hand.Add(new HandCardVM
            {
                Index = i,
                Name = h.Card.Name,
                Description = h.Card.Description,
                ImagePath = h.Card.ImagePath,
                Playable = h.Playable,
                Marked = marked.Contains(i),
                Click = new RelayCommand(() => ClickCard(idx)),
                Hover = new RelayCommand(() => ShowPreview(h.Card.ImagePath, h.Card.Name)),
                Unhover = new RelayCommand(HidePreview)
            });
        }

        // последняя сыгранная карта и раскрытая выпивка
        LastCardBy = s.LastPlayed != null && s.LastPlayedBy >= 0 ? "Сыграл: " + NameOf(s.LastPlayedBy) : "";
        Raise(nameof(LastCardBy));
        Raise(nameof(LastCardImagePath)); Raise(nameof(LastCardName)); Raise(nameof(HasLastCard));

        RevealedDrinks.Clear();
        foreach (var d in s.RevealedDrinks)
        {
            var name = d.Name;
            var path = "Drinks/" + d.ImagePath;   // в DataSeed путь без папки, а файлы лежат в Resources/Raw/Drinks
            RevealedDrinks.Add(new DrinkVM
            {
                Name = name,
                ImagePath = path,
                Hover = new RelayCommand(() => ShowPreview(path, name)),
                Unhover = new RelayCommand(HidePreview)
            });
        }
        Raise(nameof(HasRevealedDrinks));

        IsRound = Round;
        PotText = Round
            ? $"Банк: {s.Table.Pot}\nПеревес: {(s.Table.Leader == -1 ? "ни у кого" : NameOf(s.Table.Leader))}"
            : "";

        // стек, раунд азарта, стол
        StackText = s.Stack.Count == 0
            ? ""
            : string.Join("\n↳ ", s.Stack.Select(e => Describe(e, NameOf)));
        TableText = $"Колода выпивки: {s.Table.DrinkDeck}\nСброс выпивки: {s.Table.DrinkDiscard}";

        GameOver = s.IsOver;
        Status = StatusLine(NameOf);
        Hint = pending is { } pd ? $"Выберите цель для «{pd.Card.Name}» (клик по планшету игрока)" : PhaseHint();

        foreach (var c in new[] { DiscardCommand, SkipCommand, CarouseCommand, PassCommand, PassGambleCommand, CancelCommand })
            c.Refresh();
        Raise(nameof(CanDiscard)); Raise(nameof(CanSkip)); Raise(nameof(CanCarouse));
        Raise(nameof(CanOrder)); Raise(nameof(CanPass)); Raise(nameof(CanPassGamble));
        Raise(nameof(IsChoosingTarget));
    }

    public bool IsChoosingTarget => pending != null;

    private static string Describe(StackItem e, Func<int, string> nameOf)
    {
        var who = e.Source is >= 0 and < 4 ? nameOf(e.Source) : "";
        var what = e.Card?.Name ?? ((PendingKind)e.Kind) switch
        {
            PendingKind.Drink => "выпивка",
            PendingKind.Bet => "ставки",
            PendingKind.Result => "итог",
            _ => "событие"
        };
        return $"{(who == "" ? "" : who + ": ")}{what}{(e.Cancelled ? " (отменена)" : "")}";
    }

    private string StatusLine(Func<int, string> nameOf)
    {
        if (s!.IsOver)
            return s.Table.Winner == -1 ? "Игра окончена: ничья" : $"Игра окончена. Победил {nameOf(s.Table.Winner)}!";
        if (Window)
            return s.Waiting == Me ? "Вы можете ответить на карту или пасовать" : $"Ждём ответа: {nameOf(s.Waiting)}";
        if (Round)
            return s.Table.Turn == Me ? "Раунд азарта: ваш ход" : $"Раунд азарта: ходит {nameOf(s.Table.Turn)}";
        return s.Table.Current == Me ? "Ваш ход" : $"Ходит {nameOf(s.Table.Current)}";
    }

    private string PhaseHint()
    {
        if (s!.IsOver) return "";
        if (CanPass) return "Сыграйте подходящую карту из руки или нажмите «Пас»";
        if (CanPassGamble) return "Сыграйте карту «азарта» или «обмана», либо спасуйте";
        if (CanDiscard) return "Отметьте ненужные карты кликом и нажмите «Сбросить и добрать»";
        if (CanSkip) return "Сыграйте карту действия или нажмите «Пропустить действие»";
        if (CanOrder) return "Кликните по игроку, которому закажете выпивку";
        if (CanCarouse) return "Нажмите «Кутить»";
        return "";
    }

    // ---------- действия ----------

    public void ClickCard(int index)
    {
        if (s is null || index >= s.Hand.Count || s.IsOver) return;
        LastError = "";
        var card = s.Hand[index];

        // сброс: клик отмечает карту
        if (CanDiscard)
        {
            if (!marked.Remove(index)) marked.Add(index);
            Rebuild();
            return;
        }

        if (!card.Playable) { LastError = "Эту карту сейчас сыграть нельзя"; return; }

        var type = card.Card.CardType;
        bool reaction = type.HasFlag(CardType.Sometimes) || type.HasFlag(CardType.Always);
        bool gamble = type.HasFlag(CardType.Gambling) || type.HasFlag(CardType.Cheating);

        CommandKind kind;
        if (Window) kind = CommandKind.Play;
        else if (Round && gamble && s.Table.Turn == Me) kind = CommandKind.Gamble;
        else if (!Round && type.HasFlag(CardType.Action) && CanSkip) kind = CommandKind.Action;
        else if (reaction) kind = CommandKind.Play;
        else { LastError = "Сейчас эту карту сыграть нельзя"; return; }

        if (card.Card.RequiresTarget)
        {
            pending = (index, kind, card.Card);
            Rebuild();
            return;
        }

        Send(Packets.Command(kind, index));
    }

    public void ClickPlayer(int index)
    {
        if (s is null || s.IsOver) return;
        LastError = "";

        if (pending is { } p)
        {
            if (s.Players[index] is not { IsOut: false }) { LastError = "Этот игрок выбыл"; return; }
            if (index == Me && !p.Card.CanTargetSelf) { LastError = "Нужно выбрать другого игрока"; return; }
            if (p.Kind == CommandKind.Gamble && (s.Table.LeftMask & (1 << index)) != 0)
            {
                LastError = "Этот игрок уже вышел из раунда";
                return;
            }

            pending = null;
            Rebuild();
            Send(Packets.Command(p.Kind, p.Hand, index));
            return;
        }

        if (CanOrder)
        {
            if (index == Me) { LastError = "Выпивку нужно заказать другому игроку"; return; }
            Send(Packets.Command(CommandKind.Order, target: index));
        }
    }

    private void Discard()
    {
        var indexes = marked.OrderBy(i => i).ToList();
        marked.Clear();
        Send(Packets.Command(CommandKind.Discard, discardIndexes: indexes));
    }

    private async void Send(XPacket command)
    {
        try { await session.Client.SendAsync(command); }
        catch (Exception e) { LastError = $"Не удалось отправить: {e.Message}"; }
    }
}