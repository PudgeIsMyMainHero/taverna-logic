namespace XProtocol
{
    public enum XPacketType
    {
        Unknown,
        Handshake,
        TestMessage,
        Join,       // клиент: хочу играть (имя, персонаж)
        Lobby,      // сервер: кто сейчас в лобби
        Command,    // клиент: моё действие в игре
        Error,      // сервер: команда не принята
        State       // сервер: вся игра глазами одного игрока
    }
}