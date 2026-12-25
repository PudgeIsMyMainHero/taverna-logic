namespace XProtocol
{
    public enum XPacketType
    {
        Unknown,
        Handshake,
        TestMessage,
        Join,
        Lobby,
        Command,
        Error,
        PlayerState,
        HandState,
        TableState,
        StackState,
        StateEnd
    }
}