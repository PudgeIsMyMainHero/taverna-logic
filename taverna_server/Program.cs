using taverna_server;

// Запуск: taverna_server [игроков] [порт]      например: taverna_server 3 5000
int players = args.Length > 0 ? int.Parse(args[0]) : AskPlayers();
int port = args.Length > 1 ? int.Parse(args[1]) : 5000;

var server = new ServerObject(players);
server.Log += Console.WriteLine;

try
{
    server.Start(port);
}
catch (Exception e)
{
    Console.WriteLine($"Не удалось запустить сервер: {e.Message}");
    return;
}

await server.ListenAsync();

static int AskPlayers()
{
    while (true)
    {
        Console.Write("Сколько игроков в партии (2-4)? ");
        if (int.TryParse(Console.ReadLine(), out var n) && n is >= 2 and <= 4) return n;
    }
}