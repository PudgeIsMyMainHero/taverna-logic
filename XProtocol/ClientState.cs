using System.Collections.Generic;
using System.Linq;
using taverna_logic;
using taverna_logic.Services;
using XProtocol;
using XProtocol.Serializator;
using Array = System.Array;

namespace taverna_net;

public record HandCard(CharacterCard Card, bool Playable);
public record StackItem(byte Kind, int Source, int Target, CharacterCard? Card, bool Cancelled);

// То, что клиент знает об игре. Собирается из пакетов; готово к показу, когда пришёл StateEnd.
public class ClientState
{
    public int MyIndex { get; set; }
    public int Seq { get; private set; }
    public bool Ready { get; private set; }   // хотя бы один полный снимок получен

    public XPacketPlayerState?[] Players { get; } = new XPacketPlayerState?[4];
    public List<HandCard> Hand { get; private set; } = new();
    public XPacketTableState Table { get; private set; } = new();
    public List<StackItem> Stack { get; private set; } = new();

    public int PlayerCount => Players.Count(p => p != null);
    public Phase Phase => (Phase)Table.Phase;
    public bool IsOver => Table.Over == 1;
    public int Waiting => Table.Waiting;

    // независимая копия: её можно читать из другого потока, пока основное состояние обновляется
    public ClientState Snapshot()
    {
        var c = new ClientState { MyIndex = MyIndex, Seq = Seq, Ready = Ready, Hand = new(Hand), Table = Table, Stack = new(Stack) };
        Array.Copy(Players, c.Players, Players.Length);
        return c;
    }

    // true, если снимок завершён и можно перерисовывать интерфейс
    public bool Apply(XPacket p)
    {
        switch (XPacketTypeManager.GetTypeFromPacket(p))
        {
            case XPacketType.PlayerState:
                var ps = XPacketConverter.Deserialize<XPacketPlayerState>(p, strict: true);
                Players[ps.Index] = ps;
                break;

            case XPacketType.HandState:
                var raw = p.GetValueRaw(1);
                Hand = new();
                if (!(raw.Length == 1 && raw[0] == 255))
                    for (int i = 0; i + 2 < raw.Length; i += 3)
                        Hand.Add(new HandCard(CardCatalog.Get(raw[i], raw[i + 1]), raw[i + 2] == 1));
                break;

            case XPacketType.TableState:
                Table = XPacketConverter.Deserialize<XPacketTableState>(p, strict: true);
                break;

            case XPacketType.StackState:
                var s = p.GetValueRaw(1);
                Stack = new();
                if (!(s.Length == 1 && s[0] == 255))
                    for (int i = 0; i + 5 < s.Length; i += 6)
                        Stack.Add(new StackItem(s[i], s[i + 1], s[i + 2],
                            s[i + 3] == 255 ? null : CardCatalog.Get(s[i + 3], s[i + 4]), s[i + 5] == 1));
                break;

            case XPacketType.StateEnd:
                Seq = XPacketConverter.Deserialize<XPacketStateEnd>(p, strict: true).Seq;
                Ready = true;
                return true;
        }
        return false;
    }
}