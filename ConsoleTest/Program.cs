using taverna_logic;
using taverna_logic.Services;

var ctx = new GameService().StartGame(new[]
{
    ("Арсений", CharacterType.Fiona),
    ("Бот", CharacterType.Zot),
    ("Алёша", CharacterType.Gerki)
});

foreach (var p in ctx.Players)
{
    Console.WriteLine($"{p.Name}: золото {p.Gold}, в колоде {p.Deck.Count}");
    foreach (var card in p.Hand)
        Console.WriteLine($"  {card.Name}");
}

var service = new GameService();   // тот же, которым вызывал StartGame
var player = ctx.CurrentPlayer;

Console.WriteLine($"Ходит {player.Name}");
for (int i = 0; i < player.Hand.Count; i++)
    Console.WriteLine($"{i}: {player.Hand[i].Name}");

Console.Write("Что сбросить (номера через пробел, Enter - ничего): ");
var indexes = (Console.ReadLine() ?? "")
    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
    .Select(int.Parse)
    .ToList();

service.DiscardAndDraw(ctx, indexes);

Console.WriteLine($"На руке {player.Hand.Count}, в колоде {player.Deck.Count}, в сбросе {player.Discard.Count}");
for (int i = 0; i < player.Hand.Count; i++)
    Console.WriteLine($"{i}: {player.Hand[i].Name}");