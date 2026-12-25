using System;
using System.Linq;
using taverna_logic.Services;
using XProtocol;
using XProtocol.Serializator;

namespace taverna_net;

// Принимает пакет Command от игрока и вызывает GameService. Индекс игрока берётся из соединения, а не из пакета.
public static class CommandHandler
{
    // null - команда выполнена, иначе текст ошибки
    public static string? Handle(GameService svc, SessionContext ctx, int me, XPacket packet)
    {
        if (XPacketTypeManager.GetTypeFromPacket(packet) != XPacketType.Command)
            return "Это не команда";
        if (ctx.IsGameOver)
            return "Игра закончена";

        XPacketCommand cmd;
        try { cmd = XPacketConverter.Deserialize<XPacketCommand>(packet, strict: true); }
        catch (Exception) { return "Испорченная команда"; }

        int? target = cmd.Target == Packets.None ? null : cmd.Target;
        bool myTurn = ctx.CurrentIndex == me;

        try
        {
            switch ((CommandKind)cmd.Kind)
            {
                case CommandKind.Discard:
                    if (!myTurn) return "Сейчас не ваш ход";
                    svc.DiscardAndDraw(ctx, Packets.CommandIndexes(packet).Select(b => (int)b).ToList());
                    break;
                case CommandKind.Action:
                    if (!myTurn) return "Сейчас не ваш ход";
                    svc.PlayAction(ctx, cmd.Hand, target);
                    break;
                case CommandKind.Skip:
                    if (!myTurn) return "Сейчас не ваш ход";
                    svc.SkipAction(ctx);
                    break;
                case CommandKind.Order:
                    if (!myTurn) return "Сейчас не ваш ход";
                    if (target is null) return "Не выбран игрок";
                    svc.OrderDrink(ctx, target.Value);
                    break;
                case CommandKind.Carouse:
                    if (!myTurn) return "Сейчас не ваш ход";
                    svc.Carouse(ctx);
                    break;
                case CommandKind.Play:
                    svc.PlayCard(ctx, me, cmd.Hand, target);
                    break;
                case CommandKind.Pass:
                    if (svc.WaitingFor(ctx)?.Index != me || ctx.Top == null) return "От вас не ждут ответа";
                    svc.Pass(ctx);
                    break;
                case CommandKind.Gamble:
                    svc.PlayGambling(ctx, me, cmd.Hand, target);
                    break;
                case CommandKind.PassGamble:
                    svc.PassGambling(ctx, me);
                    break;
                default:
                    return "Неизвестная команда";
            }
        }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException)
        {
            return e.Message;
        }

        return null;
    }
}