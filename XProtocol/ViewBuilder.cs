using System;
using System.Collections.Generic;
using System.Linq;
using taverna_logic;
using taverna_logic.Models;
using taverna_logic.Services;
using XProtocol;
using XProtocol.Serializator;

namespace taverna_net;

// Что видит один игрок. Чужих карт, стопок "Выпей меня!" и порядка колод здесь нет в принципе:
// про других передаются только числа.
public static class ViewBuilder
{
    public static List<XPacket> Build(GameService svc, SessionContext ctx, int me, int seq)
    {
        var result = new List<XPacket>();
        var self = ctx.Players[me];

        foreach (var p in ctx.Players)
        {
            result.Add(XPacketConverter.Serialize(XPacketType.PlayerState, new XPacketPlayerState
            {
                Index = (byte)p.Index,
                Character = (byte)p.Character,
                Gold = (byte)Math.Min(p.Gold, 250),
                Fortitude = (byte)p.Fortitude,
                Alcohol = (byte)p.Alcohol,
                IsOut = (byte)(p.IsOut ? 1 : 0),
                HandCount = (byte)p.Hand.Count,
                DeckCount = (byte)p.Deck.Count,
                DiscardCount = (byte)p.Discard.Count,
                DrinkCount = (byte)p.DrinkMe.Count
            }));
        }

        result.Add(Hand(svc, ctx, self));
        result.Add(Table(svc, ctx));
        result.Add(Stack(ctx));
        result.Add(XPacketConverter.Serialize(XPacketType.StateEnd, new XPacketStateEnd { Seq = seq }));
        return result;
    }

    // рука: 3 байта на карту - персонаж, номер, можно ли сыграть прямо сейчас
    private static XPacket Hand(GameService svc, SessionContext ctx, Player me)
    {
        var bytes = new List<byte>();
        foreach (var card in me.Hand.Take(60))
        {
            var (ch, idx) = CardCatalog.IdOf(card);
            bytes.Add(ch);
            bytes.Add(idx);
            bytes.Add((byte)(CanPlayNow(svc, ctx, me, card) ? 1 : 0));
        }

        var p = XPacket.Create(XPacketType.HandState);
        p.SetValueRaw(1, bytes.Count == 0 ? new byte[] { 255 } : bytes.ToArray());   // 255 - рука пуста
        return p;
    }

    private static bool CanPlayNow(GameService svc, SessionContext ctx, Player me, CharacterCard card)
    {
        if (ctx.IsGameOver || me.IsOut || !svc.CanUse(card, ctx, me)) return false;

        var reaction = card.CardType.HasFlag(CardType.Sometimes) || card.CardType.HasFlag(CardType.Always);
        var gamble = card.CardType.HasFlag(CardType.Gambling) || card.CardType.HasFlag(CardType.Cheating);

        if (ctx.Stack.Count > 0) return reaction && svc.WaitingFor(ctx) == me;
        if (ctx.Gambling is { Finished: false }) return (gamble && ctx.Gambling.Turn == me) || reaction;
        if (card.CardType.HasFlag(CardType.Action)) return ctx.CurrentPlayer == me && ctx.Phase == Phase.Action;
        return reaction;
    }

    private static XPacket Table(GameService svc, SessionContext ctx)
    {
        var g = ctx.Gambling;
        var t = new XPacketTableState
        {
            Phase = (byte)ctx.Phase,
            Current = (byte)ctx.CurrentIndex,
            Waiting = (byte)(svc.WaitingFor(ctx)?.Index ?? Packets.None),
            DrinkDeck = (byte)ctx.Table.DrinkDeck.Count,
            DrinkDiscard = (byte)ctx.Table.DrinkDiscard.Count,
            Over = (byte)(ctx.IsGameOver ? 1 : 0),
        };

        if (ctx.IsGameOver)
            t.Winner = (byte)(ctx.Players.FirstOrDefault(p => !p.IsOut)?.Index ?? Packets.None);

        if (g != null)
        {
            t.RoundActive = 1;
            t.Pot = (byte)Math.Min(g.Pot, 250);
            t.Leader = (byte)(g.Leader?.Index ?? Packets.None);
            t.Turn = (byte)(g.Turn?.Index ?? Packets.None);
            foreach (var p in g.Left) t.LeftMask |= (byte)(1 << p.Index);
        }

        return XPacketConverter.Serialize(XPacketType.TableState, t);
    }

    // стек событий: 6 байт на событие
    private static XPacket Stack(SessionContext ctx)
    {
        var bytes = new List<byte>();
        foreach (var e in ctx.Stack.Reverse().Take(25))   // от старого к новому
        {
            bytes.Add((byte)e.Kind);
            bytes.Add((byte)(e.Source?.Index ?? Packets.None));
            bytes.Add((byte)(e.Target?.Index ?? Packets.None));
            if (e.Card != null)
            {
                var (ch, idx) = CardCatalog.IdOf(e.Card);
                bytes.Add(ch);
                bytes.Add(idx);
            }
            else
            {
                bytes.Add(Packets.None);
                bytes.Add(Packets.None);
            }
            bytes.Add((byte)(e.Cancelled ? 1 : 0));
        }

        var p = XPacket.Create(XPacketType.StackState);
        p.SetValueRaw(1, bytes.Count == 0 ? new byte[] { 255 } : bytes.ToArray());
        return p;
    }
}