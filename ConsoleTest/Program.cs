using taverna_logic;
using taverna_logic.Data;
using taverna_logic.Models;
using taverna_logic.Services;

if (args.Length > 0 && args[0] == "test") { Tests.Run(); return; }

var games = args.Length > 0 ? int.Parse(args[0]) : 500;
var reactChance = args.Length > 1 ? double.Parse(args[1]) : 0.5;
var rng = new Random(12345);
var svc = new GameService();
var played = new Dictionary<string, int>();
var finished = 0; var stuck = 0; var totalSteps = 0;
var winners = new Dictionary<CharacterType, int>();
var draws = 0;

void Fail(string msg, SessionContext ctx)
{
    Console.WriteLine("ОШИБКА: " + msg);
    Console.WriteLine($"фаза {ctx.Phase}, ходит {ctx.CurrentPlayer.Name}, стек {ctx.Stack.Count}");
    foreach (var p in ctx.Players)
        Console.WriteLine($"  {p.Name} вне:{p.IsOut} стойк {p.Fortitude} алк {p.Alcohol} зол {p.Gold} рука {p.Hand.Count} колода {p.Deck.Count} сброс {p.Discard.Count} пей {p.DrinkMe.Count}");
    Environment.Exit(1);
}

void Check(SessionContext ctx)
{
    foreach (var p in ctx.Players)
    {
        var total = p.Hand.Count + p.Deck.Count + p.Discard.Count + ctx.Stack.Count(e => e.Card != null && e.Source == p);
        if (total != 40) Fail($"у {p.Name} {total} карт вместо 40", ctx);
        if (p.Gold < 0 || p.Fortitude is < 0 or > 20 || p.Alcohol is < 0 or > 20)
            Fail($"{p.Name}: выход за пределы {p.Fortitude}/{p.Alcohol}/{p.Gold}", ctx);
    }
    var drinks = ctx.Table.DrinkDeck.Count + ctx.Table.DrinkDiscard.Count + ctx.Players.Sum(p => p.DrinkMe.Count);
    if (drinks != 30) Fail($"выпивки {drinks} вместо 30", ctx);
    if (ctx.Stack.Count == 0 && svc.WaitingFor(ctx) != null) Fail("пустой стек, но кто-то ждёт", ctx);
    if (ctx.Stack.Count > 0 && svc.WaitingFor(ctx) == null) Fail("стек не пуст, но никто не ждёт", ctx);
}

Player? PickTarget(SessionContext ctx, Player who, CharacterCard c)
{
    if (!c.RequiresTarget) return null;
    var list = ctx.Players.Where(p => !p.IsOut && (p != who || c.CanTargetSelf)).ToList();
    return list.Count == 0 ? null : list[rng.Next(list.Count)];
}

bool TryReact(SessionContext ctx, Player who, double chance)
{
    var cands = who.Hand.Select((c, i) => (c, i))
        .Where(x => (x.c.CardType.HasFlag(CardType.Sometimes) || x.c.CardType.HasFlag(CardType.Always)) &&
                    svc.CanUse(x.c, ctx, who)).ToList();
    if (cands.Count == 0 || rng.NextDouble() > chance) return false;
    var (card, idx) = cands[rng.Next(cands.Count)];
    var target = PickTarget(ctx, who, card);
    if (card.RequiresTarget && target == null) return false;
    try { svc.PlayCard(ctx, who.Index, idx, target?.Index); }
    catch (Exception e) { Fail($"PlayCard '{card.Name}' от {who.Name}: {e.Message}\n{e.StackTrace}", ctx); }
    played[card.Name] = played.GetValueOrDefault(card.Name) + 1;
    return true;
}

for (int g = 0; g < games; g++)
{
    var chars = Enum.GetValues<CharacterType>().OrderBy(_ => rng.Next()).Take(rng.Next(2, 5)).ToList();
    var ctx = svc.StartGame(chars.Select((c, i) => ($"{c}{i}", c)).ToList());
    int steps = 0;

    try
    {
        while (!ctx.IsGameOver && steps < 20000)
        {
            steps++;
            if (ctx.Stack.Count > 0)
            {
                var who = svc.WaitingFor(ctx)!;
                if (!TryReact(ctx, who, reactChance)) svc.Pass(ctx);
            }
            else
            {
                // иногда кто-то играет карту по своей инициативе
                if (rng.NextDouble() < 0.05)
                {
                    var any = ctx.Players.Where(p => !p.IsOut).OrderBy(_ => rng.Next()).First();
                    if (TryReact(ctx, any, 1)) { Check(ctx); continue; }
                }

                var cur = ctx.CurrentPlayer;
                switch (ctx.Phase)
                {
                    case Phase.DiscardAndDraw:
                        var drop = Enumerable.Range(0, cur.Hand.Count).Where(_ => rng.NextDouble() < 0.2).ToList();
                        svc.DiscardAndDraw(ctx, drop);
                        break;
                    case Phase.Action:
                        var acts = cur.Hand.Select((c, i) => (c, i))
                            .Where(x => x.c.CardType.HasFlag(CardType.Action) && svc.CanUse(x.c, ctx, cur)).ToList();
                        if (acts.Count > 0 && rng.NextDouble() < 0.7)
                        {
                            var (card, idx) = acts[rng.Next(acts.Count)];
                            var t = PickTarget(ctx, cur, card);
                            if (card.RequiresTarget && t == null) { svc.SkipAction(ctx); break; }
                            played[card.Name] = played.GetValueOrDefault(card.Name) + 1;
                            svc.PlayAction(ctx, idx, t?.Index);
                        }
                        else svc.SkipAction(ctx);
                        break;
                    case Phase.OrderDrink:
                        var others = ctx.Players.Where(p => !p.IsOut && p != cur).ToList();
                        svc.OrderDrink(ctx, others[rng.Next(others.Count)].Index);
                        break;
                    case Phase.Drink:
                        svc.Carouse(ctx);
                        break;
                }
            }
            Check(ctx);
        }
    }
    catch (Exception e) when (e is not OperationCanceledException)
    {
        Fail($"исключение на шаге {steps}: {e.GetType().Name}: {e.Message}\n{e.StackTrace}", ctx);
    }

    totalSteps += steps;
    if (!ctx.IsGameOver) { stuck++; continue; }
    finished++;
    var w = ctx.Players.FirstOrDefault(p => !p.IsOut);
    if (w == null) draws++; else winners[w.Character] = winners.GetValueOrDefault(w.Character) + 1;
}

Console.WriteLine($"партий: {games}, закончено: {finished}, застряло: {stuck}, ничьих: {draws}, шагов в среднем: {totalSteps / games}");
Console.WriteLine("победы: " + string.Join(", ", winners.Select(kv => $"{kv.Key} {kv.Value}")));
Console.WriteLine($"разных карт сыграно: {played.Count}");
foreach (var kv in played.OrderByDescending(k => k.Value)) Console.WriteLine($"  {kv.Value,6}  {kv.Key}");

Console.WriteLine("--- ни разу не сыграны ---");
foreach (var (who, list) in new[] { ("Fiona", DataSeed.Fiona), ("Deirdre", DataSeed.Deirdre), ("Zot", DataSeed.Zot), ("Gerki", DataSeed.Gerki) })
    foreach (var c in list.Where(c => !played.ContainsKey(c.Name)).Select(c => c).DistinctBy(c => c.Name))
        Console.WriteLine($"  {who,-8} {c.CardType,-28} {c.Name}");
