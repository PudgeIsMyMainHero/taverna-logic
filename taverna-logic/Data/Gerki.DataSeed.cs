using taverna_logic.Models;
using taverna_logic.Services;

namespace taverna_logic.Data;

public static partial class DataSeed
{
    public static readonly List<CharacterCard> Gerki = new()
    {
        new()
        {
            Name = "Ну и как же это воткнулось в твою спину?",
            Description = "Выберите другого игрока. Он теряет 2 ед. Стойкости.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Action,
            RequiresTarget = true,
            Amount = 2,
            Affects = Effect.Fortitude,
            ImagePath = "Gerki/card_01.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 2)
        },
        new()
        {
            Name = "Ох! Я забыл обезвредить одну из ловушек!",
            Description = "Выберите другого игрока. Он теряет 3 ед. Стойкости.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Action,
            RequiresTarget = true,
            Affects = Effect.Fortitude,
            ImagePath = "Gerki/card_02.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 3)
        },
        new()
        {
            Name = "Ты не видел мой яд? Он был в кружке, что здесь стояла...",
            Description = "Выберите другого игрока. Он теряет 3 ед. Стойкости.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Action,
            RequiresTarget = true,
            Affects = Effect.Fortitude,
            ImagePath = "Gerki/card_8.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 3)
        },
        new()
        {
            Name = "Это не целебный бальзам! Это контактный яд!",
            Description = "Выберите другого игрока. Он теряет 2 ед. Стойкости.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Action,
            RequiresTarget = true,
            Amount = 2,
            Affects = Effect.Fortitude,
            ImagePath = "Gerki/card_9.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 2)
        },
        new()
        {
            Name = "Хм... Я думаю, что здесь была допущена ошибка при дележе...",
            Description = "Каждый другой игрок платит вам по 1 Золотому.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Action,
            Affects = Effect.Gold,
            ImagePath = "Gerki/card_10.jpg",
            Play = (ctx, me, target) =>
            {
                foreach (var p in ctx.Players.Where(p => p != me && !p.IsOut))
                    me.Gold += Pay(p, 1);
            }
        },
        new()
        {
            Name = "Ну... я не вижу на ней твоего имени.",
            Description = "Выберите другого игрока. Отнимите у него 1 Золотой.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Always,
            RequiresTarget = true,
            Affects = Effect.Gold,
            ImagePath = "Gerki/card_06.jpg",
            Play = (ctx, me, target) => me.Gold += Pay(target!, 1)
        },
        new()
        {
            Name = "Ах, эта монета? Хм... я нашёл её... под твоим стулом...",
            Description = "Выберите другого игрока. Отнимите у него 1 Золотой.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Always,
            RequiresTarget = true,
            Affects = Effect.Gold,
            ImagePath = "Gerki/card_12.jpg",
            Play = (ctx, me, target) => me.Gold += Pay(target!, 1)
        },
        new()
        {
            Name = "Чаевые Служанке!",
            Description = "Игрок по вашему выбору Должен заплатить 1 Золотой Трактиру.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Always,
            RequiresTarget = true,
            Affects = Effect.Gold,
            ImagePath = "Gerki/card_22.jpg",
            Play = (ctx, me, target) => Pay(target!, 1)
        },
        new()
        {
            Name = "Играете? Я с вами!",
            Description = "Сыграйте этой картой во время вашего этапа Совершения действия, чтобы начать раунд «Азарта». Каждый игрок ставит по 1 Золотому. Сейчас вы Контролируете раунд.\n- ИЛИ - Сыграйте этой картой во время раунда «Азарта» для Контроля над раундом.\nВы не можете играть эту карту, если последней картой Контроля была Выигрышная рука.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Action | CardType.Gambling,
            Amount = 6,
            Role = GambleRole.Start,
            ImagePath = "Gerki/card_25.jpg",
            CanPlay = CanStart
        },
        new()
        {
            Name = "Повышаю!",
            Description = "Даёт Контроль над раундом «Азарта». Каждый игрок (включая вас) ставит на кон ещё по 1 Золотому.\nЕсли вы не можете сделать ставку, то Другие игроки не делают ставку.\nВы не можете играть эту карту, если последней картой Контроля была Выигрышная рука.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Gambling,
            Amount = 2,
            Role = GambleRole.Raise,
            ImagePath = "Gerki/card_26.jpg",
            CanPlay = CanBet
        },
        new()
        {
            Name = "Выигрышная рука!",
            Description = "Даёт Контроль над раундом «Азарта».\nВы не можете играть эту карту, если последней картой Контроля была Выигрышная рука.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Gambling,
            Role = GambleRole.WinningHand,
            Amount = 2,
            ImagePath = "Gerki/card_27.jpg",
            CanPlay = CanBet
        },
        new()
        {
            Name = "Я выигрываю... Честно-честно!",
            Description = "Даёт Контроль над раундом «Азарта».",
            Owner = CharacterType.Gerki,
            CardType = CardType.Cheating,
            Role = GambleRole.Control,
            ImagePath = "Gerki/card_17.jpg",
            CanPlay = CanCheat
        },
        new()
        {
            Name = "Ой... Я уронил свои карты...",
            Description = "Даёт Контроль над раундом «Азарта».",
            Owner = CharacterType.Gerki,
            CardType = CardType.Cheating,
            Role = GambleRole.Control,
            ImagePath = "Gerki/card_18.jpg",
            CanPlay = CanCheat
        },
        new()
        {
            Name = "Что это в твоём рукаве?",
            Description = "Даёт Контроль над раундом «Азарта».\n- А так же -\nВыберите одного игрока в текущем раунде «Азарта», данная карта принуждает его покинуть раунд. Он не сможет больше играть карты «азарта» или «обмана» до конца этого раунда. Всё уже поставленное им Золото остаётся в игре.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Cheating,
            Role = GambleRole.Kick,
            RequiresTarget = true,
            ImagePath = "Gerki/card_19.jpg",
            CanPlay = CanKick
        },
        new()
        {
            Name = "Пять карт одного достоинства! Это значит что я выиграл?",
            Description = "Даёт Контроль над раундом «Азарта».",
            Owner = CharacterType.Gerki,
            CardType = CardType.Cheating,
            Role = GambleRole.Control,
            ImagePath = "Gerki/card_20.jpg",
            CanPlay = CanCheat
        },
        new()
        {
            Name = "Стырил монету, пока никто не видел!",
            Description = "Возьмите 1 Золотой из ставок на раунд «Азарта».\nНе оказывает других эффектов на раунд.\nВы можете играть этой картой, даже если покинули раунд «Азарта».",
            Owner = CharacterType.Gerki,
            CardType = CardType.Sometimes,
            ImagePath = "Gerki/card_15.jpg",
            CanPlay = (c, me) => CanSnatchCoin(c, me),
            Play = (c, me, t) => SnatchCoin(c, me)
        },
        new()
        {
            Name = "Хм... Я знаю, ты думал, что победил, но...",
            Description = "Сыграйте эту карту, когда раунд «Азарта» закончен.\nВсё поставленное Золото достаётся вам, как победителю.\nВы можете играть этой картой, даже если уже покинули раунд «Азарта». Вы не можете играть этой картой, если была сыграна карта Ох, думаю, Служанка решила, что это были её чаевые...",
            Owner = CharacterType.Gerki,
            CardType = CardType.Sometimes,
            ImagePath = "Gerki/card_16.jpg",
            CanPlay = (c, me) => CanStealWin(c, me),
            Play = (c, me, t) => StealWin(c, me)
        },
        new()
        {
            Name = "Ох, думаю, Служанка решила, что это были её чаевые...",
            Description = "Сыграйте этой картой в любое время, чтобы закончить раунд «Азарта». Всё поставленное Золото отходит Трактиру.\nВы можете играть эту карту, даже если покинули раунд «Азарта». Вы не можете играть эту карту, когда раунд уже закончился, в ответ на карту повышения ставок или в ответ на карту, заканчивающую раунд.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Sometimes,
            Role = GambleRole.EndsRound,
            ImagePath = "Gerki/card_21.jpg",
            CanPlay = (c, me) => CanTips(c, me),
            Play = (c, me, t) => Tips(c, me)
        },
        new()
        {
            Name = "Свистнул чаевые!",
            Description = "Сыграйте эту карту, когда вы теряете Золото. (Включая плату Золотом, ставку Золотом или отъём вашего Золота.)\nЗаплатите Золотом из кассы Трактира, а не из своего Тайника.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Sometimes,
            Amount = 2,
            ImagePath = "Gerki/card_03.jpg",
            CanPlay = (c, me) => CanTavernPay(c, me),
            Play = (c, me, t) => TavernPay(c, me)
        },
        new()
        {
            Name = "Эй! Куда это смылся тот мелкий?",
            Description = "Игнорируйте карту «действие», «иногда» или «всегда», воздействующую на вашу Стойкость, Опьянение или Золото.\n- ИЛИ -\nИгнорируйте карту Выпивки. (Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Gerki,
            CardType = CardType.Sometimes,
            Affects = Effect.DrinkChange,
            ImagePath = "Gerki/card_04.jpg",
            CanPlay = (c, me) => CanIgnoreCard(c, me, Self, true) || CanIgnoreDrink(c, me),
            Play = (c, me, t) => { if (CanIgnoreDrink(c, me)) IgnoreDrink(c, me); else IgnoreCard(c, me); }
        },
        new()
        {
            Name = "Я так не думаю!",
            Description = "Отменяет карту «иногда». Эта карта может быть Отменена только другой картой Я так не думаю!",
            Owner = CharacterType.Gerki,
            CardType = CardType.Sometimes,
            ImagePath = "Gerki/card_05.jpg",
            CanPlay = (c, me) => CanCancelSometimes(c, me),
            Play = (c, me, t) => CancelTop(c, me)
        },
        new()
        {
            Name = "Спрятался в тени",
            Description = "Игнорируйте карту «действие» или «иногда», воздействующую на вашу Стойкость или Опьянение.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Sometimes,
            ImagePath = "Gerki/card_07.jpg",
            CanPlay = (c, me) => CanIgnoreCard(c, me, Effect.Fortitude | Effect.Alcohol),
            Play = (c, me, t) => IgnoreCard(c, me)
        },
        new()
        {
            Name = "Клофелин улучшит вкус",
            Description = "Сыграйте эту карту после того, как другой игрок вскроет карту Выпивки. Помимо своего обычного эффекта, карта Выпивки добавляет 2 к Опьянению.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Sometimes,
            Amount = 2,
            Affects = Effect.DrinkChange,
            ImagePath = "Gerki/card_11.jpg",
            CanPlay = (c, me) => CanSpikeDrink(c, me),
            Play = (c, me, t) => SpikeDrink(c, me)
        },
        new()
        {
            Name = "Разлил по полу.",
            Description = "Игнорируйте карту Выпивки. (Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Gerki,
            CardType = CardType.Sometimes,
            Amount = 2,
            Affects = Effect.DrinkChange,
            ImagePath = "Gerki/card_13.jpg",
            CanPlay = (c, me) => CanIgnoreDrink(c, me),
            Play = (c, me, t) => IgnoreDrink(c, me)
        },
        new()
        {
            Name = "К счастью для меня, я сварил противоядие!",
            Description = "Игнорируйте карту Выпивки.\n(Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Gerki,
            CardType = CardType.Sometimes,
            Affects = Effect.DrinkChange,
            ImagePath = "Gerki/card_14.jpg",
            CanPlay = (c, me) => CanIgnoreDrink(c, me),
            Play = (c, me, t) => IgnoreDrink(c, me)
        },
        new()
        {
            Name = "Служанка считает, что пора прекратить играть с выпивкой.",
            Description = "Отменяет эффект воздействия карты «иногда» на Выпивку (Включая передачу Выпивки другими игроками, разделения и Игнорирования Выпивки).\nЭту карту можно отменить только картой Я так не думаю!",
            Owner = CharacterType.Gerki,
            CardType = CardType.Sometimes,
            ImagePath = "Gerki/card_23.jpg",
            CanPlay = (c, me) => CanCancelDrinkChange(c, me),
            Play = (c, me, t) => CancelTop(c, me)
        },
        new()
        {
            Name = "Служанка, принеси ещё выпивки для моих друзей!",
            Description = "Сыграйте эту карту во время своего хода на этапе «Заказа выпивки».\nЗаплатите 1 Золотой Трактиру, чтобы купить 2 дополнительные Выпивки. Вы можете разместить их лицом вниз на стопке «Выпей меня!» любого игрока.",
            Owner = CharacterType.Gerki,
            CardType = CardType.Sometimes,
            Amount = 2,
            RequiresTarget = true,
            CanTargetSelf = true,
            ImagePath = "Gerki/card_24.jpg",
            CanPlay = (c, me) => CanOrderMore(c, me),
            Play = (c, me, t) => OrderMore(c, me, t)
        },
    };
}