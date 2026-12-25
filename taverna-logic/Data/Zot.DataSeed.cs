using taverna_logic.Models;
using taverna_logic.Services;

namespace taverna_logic.Data;

public static partial class DataSeed
{
    public static readonly List<CharacterCard> Zot = new()
    {
        new()
        {
            Name = "О нет! Опять! Пуки впал в пьяное буйство!",
            Description = "Каждый игрок (кроме вас) теряет по 1 ед. Стойкости.",
            Owner = CharacterType.Zot,
            CardType = CardType.Action,
            Amount = 2,
            Affects = Effect.Fortitude,
            ImagePath = "Zot/card_07.jpg",
            Play = (ctx, me, target) =>
            {
                foreach (var p in ctx.Players.Where(p => p != me && !p.IsOut))
                    DecreaseFortitude(p, 1);
            }
        },
        new()
        {
            Name = "Я же говорил не трогать мою волшебную палочку!",
            Description = "Выберите другого игрока. Он теряет 2 ед. Стойкости.",
            Owner = CharacterType.Zot,
            CardType = CardType.Action,
            RequiresTarget = true,
            Amount = 2,
            Affects = Effect.Fortitude,
            ImagePath = "Zot/card_08.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 2)
        },
        new()
        {
            Name = "Я же просил не отвлекать меня!",
            Description = "Выберите другого игрока. Он теряет 2 ед. Стойкости.",
            Owner = CharacterType.Zot,
            CardType = CardType.Action,
            RequiresTarget = true,
            Amount = 2,
            Affects = Effect.Fortitude,
            ImagePath = "Zot/card_10.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 2)
        },
        new()
        {
            Name = "Сидеть, Пуки!",
            Description = "Выберите другого игрока. Он теряет 1 ед. Стойкости.",
            Owner = CharacterType.Zot,
            CardType = CardType.Action,
            RequiresTarget = true,
            Affects = Effect.Fortitude,
            ImagePath = "Zot/card_11.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 1)
        },
        new()
        {
            Name = "Осторожнее! Не наступи на Пуки!",
            Description = "Выберите другого игрока. Он теряет 2 ед. Стойкости.",
            Owner = CharacterType.Zot,
            CardType = CardType.Action,
            RequiresTarget = true,
            Affects = Effect.Fortitude,
            ImagePath = "Zot/card_12.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 2)
        },
        new()
        {
            Name = "Узрите моё могущество! Я вытащил кролика из шляпы!",
            Description = "Каждый другой игрок платит вам по 1 Золотому.",
            Owner = CharacterType.Zot,
            CardType = CardType.Action,
            Affects = Effect.Gold,
            ImagePath = "Zot/card_19.jpg",
            Play = (ctx, me, target) =>
            {
                foreach (var p in ctx.Players.Where(p => p != me && !p.IsOut))
                    me.Gold += Pay(p, 1);
            }
        },
        new()
        {
            Name = "Пуки думает, что тебя мучает жажда...",
            Description = "Выберите другого игрока. Он должен вскрыть верхнюю карту Выпивки из своей стопки «Выпей меня!»",
            Owner = CharacterType.Zot,
            CardType = CardType.Always,
            RequiresTarget = true,
            ImagePath = "Zot/card_14.jpg",
            Play = (c, me, t) => ForceDrink(c, me, t)
        },
        new()
        {
            Name = "Мои руки пусты! Вуаля! Что это у тебя за ухом?",
            Description = "Выберите другого игрока. Отнимите у него 1 Золотой.",
            Owner = CharacterType.Zot,
            CardType = CardType.Always,
            RequiresTarget = true,
            Affects = Effect.Gold,
            ImagePath = "Zot/card_20.jpg",
            Play = (ctx, me, target) => me.Gold += Pay(target!, 1)
        },
        new()
        {
            Name = "Чаевые Служанке!",
            Description = "Игрок по вашему выбору Должен заплатить 1 Золотой Трактиру.",
            Owner = CharacterType.Zot,
            CardType = CardType.Always,
            RequiresTarget = true,
            Affects = Effect.Gold,
            ImagePath = "Zot/card_23.jpg",
            Play = (ctx, me, target) => Pay(target!, 1)
        },
        new()
        {
            Name = "Играете? Я с вами!",
            Description = "Сыграйте этой картой во время вашего этапа Совершения действия, чтобы начать раунд «Азарта». Каждый игрок ставит по 1 Золотому. Сейчас вы Контролируете раунд.",
            Owner = CharacterType.Zot,
            CardType = CardType.Action | CardType.Gambling,
            Amount = 6,
            Role = GambleRole.Start,
            ImagePath = "Zot/card_26.jpg",
            CanPlay = CanStart
        },
        new()
        {
            Name = "Повышаю!",
            Description = "Даёт контроль над раундом «Азарта». Каждый игрок (включая вас) ставит на кон ещё по 1 Золотому.\nЕсли вы не можете сделать ставку, то Другие игроки не делают ставку.",
            Owner = CharacterType.Zot,
            CardType = CardType.Gambling,
            Amount = 2,
            Role = GambleRole.Raise,
            ImagePath = "Zot/card_27.jpg",
            CanPlay = CanBet
        },
        new()
        {
            Name = "Выигрышная рука!",
            Description = "Даёт Контроль над раундом «Азарта».\nВы не можете играть эту карту, если последней картой контроля была Выигрышная рука.",
            Owner = CharacterType.Zot,
            CardType = CardType.Gambling,
            Role = GambleRole.WinningHand,
            Amount = 2,
            ImagePath = "Zot/card_28.jpg",
            CanPlay = CanBet
        },
        new()
        {
            Name = "Пуки! Перестать Заглядывать в чужие карты!",
            Description = "Даёт Контроль над раундом «Азарта».",
            Owner = CharacterType.Zot,
            CardType = CardType.Cheating,
            Role = GambleRole.Control,
            ImagePath = "Zot/card_04.jpg",
            CanPlay = CanCheat
        },
        new()
        {
            Name = "В этот раз используем мои игральные кости.",
            Description = "Даёт Контроль над раундом «Азарта».",
            Owner = CharacterType.Zot,
            CardType = CardType.Cheating,
            Role = GambleRole.Control,
            ImagePath = "Zot/card_05.jpg",
            CanPlay = CanCheat
        },
        new()
        {
            Name = "Вы только гляньте! Это же Король-лич!",
            Description = "Даёт Контроль над раундом «Азарта».",
            Owner = CharacterType.Zot,
            CardType = CardType.Cheating,
            Role = GambleRole.Control,
            ImagePath = "Zot/card_06.jpg",
            CanPlay = CanCheat
        },
        new()
        {
            Name = "Что это в твоём рукаве?",
            Description = "Даёт контроль над раундом «Азарта».\n- А так же -\nВыберите одного игрока в текущем раунде «Азарта», данная карта принуждает его покинуть раунд. Он не сможет больше играть карты «азарта» или «обмана» до конца этого раунда. Всё уже поставленное им Золото остаётся в игре.",
            Owner = CharacterType.Zot,
            CardType = CardType.Cheating,
            Role = GambleRole.Kick,
            RequiresTarget = true,
            ImagePath = "Zot/card_09.jpg",
            CanPlay = CanKick
        },
        new()
        {
            Name = "Не сейчас. Я медитирую.",
            Description = "Сыграйте эту карту, когда вы должны делать ставку, чтобы не платить и покинуть раунд «Азарта». Вы не сможете больше играть карты «азарта» или «обмана» до конца этого раунда. Всё уже поставленное вами Золото остаётся в игре.\n- ИЛИ -\nИгнорируйте карту Выпивки.\n(Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Zot,
            CardType = CardType.Sometimes,
            Amount = 2,
            Affects = Effect.DrinkChange,
            ImagePath = "Zot/card_01.jpg",
            CanPlay = (c, me) => CanFoldOrIgnoreDrink(c, me),
            Play = (c, me, t) => FoldOrIgnoreDrink(c, me)
        },
        new()
        {
            Name = "Ох, Барменша! Кажется с Пуки случилась авария!",
            Description = "Сыграйте эту карту, когда вы должны делать ставку, чтобы не платить и покинуть раунд «Азарта». Вы не сможете больше играть карты «азарта» или «обмана» до конца этого раунда. Всё уже поставленное вами Золото остаётся в игре.\n- ИЛИ -\nИгнорируйте карту Выпивки. (Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.) В любом случае вы должны заплатить 1 Золотой за полотенце, чтобы вытереть «несчастный случай» Пуки.",
            Owner = CharacterType.Zot,
            CardType = CardType.Sometimes,
            Affects = Effect.DrinkChange,
            ImagePath = "Zot/card_02.jpg",
            CanPlay = (c, me) => CanFoldOrIgnoreDrink(c, me),
            Play = (c, me, t) => { FoldOrIgnoreDrink(c, me); Pay(me, 1); }
        },
        new()
        {
            Name = "Ох, думаю, Служанка решила, что это были её чаевые...",
            Description = "Сыграйте этой картой в любое время, чтобы закончить раунд «Азарта». Всё поставленное Золото отходит Трактиру.",
            Owner = CharacterType.Zot,
            CardType = CardType.Sometimes,
            Role = GambleRole.EndsRound,
            ImagePath = "Zot/card_22.jpg",
            CanPlay = (c, me) => CanTips(c, me),
            Play = (c, me, t) => Tips(c, me)
        },
        new()
        {
            Name = "Превращаю орехи в золото.",
            Description = "Сыграйте эту карту, когда вы теряете Золото. (Включая плату Золотом, ставку Золотом или отъём вашего Золота.)\nВы платите Золотом из Трактира, а не из своего Тайника.",
            Owner = CharacterType.Zot,
            CardType = CardType.Sometimes,
            ImagePath = "Zot/card_03.jpg",
            CanPlay = (c, me) => CanTavernPay(c, me),
            Play = (c, me, t) => TavernPay(c, me)
        },
        new()
        {
            Name = "Нет, Пуки! Это мой друг!",
            Description = "Сыграйте эту карту сразу после того, как другой игрок нанёс урон вашей Стойкости. Он тоже теряет 2 ед. Стойкости.\nВы не можете сыграть эту карту, если играли карты для уменьшения или Игнорирования потери Стойкости.",
            Owner = CharacterType.Zot,
            CardType = CardType.Sometimes,
            ImagePath = "Zot/card_13.jpg",
            CanPlay = (c, me) => CanReflect(c, me),
            Play = (c, me, t) => Reflect(c, me)
        },
        new()
        {
            Name = "Звёзды говорят \"Нет!\"",
            Description = "Игнорируйте карту «действие», «иногда» или «всегда», воздействующую на вашу Стойкость, Опьянение или Золото.",
            Owner = CharacterType.Zot,
            CardType = CardType.Sometimes,
            ImagePath = "Zot/card_15.jpg",
            CanPlay = (c, me) => CanIgnoreCard(c, me, Self, true),
            Play = (c, me, t) => IgnoreCard(c, me)
        },
        new()
        {
            Name = "Сейчас ты меня видишь... а теперь нет!",
            Description = "Игнорируйте карту «действие» или «иногда», воздействующую на вашу Стойкость.",
            Owner = CharacterType.Zot,
            CardType = CardType.Sometimes,
            ImagePath = "Zot/card_18.jpg",
            CanPlay = (c, me) => CanIgnoreCard(c, me, Effect.Fortitude),
            Play = (c, me, t) => IgnoreCard(c, me)
        },
        new()
        {
            Name = "Телепортирую выпивку!",
            Description = "Передайте вскрытую вами карту Выпивки другому игроку. Он получает все эффекты от неё вместо вас.\n(Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Zot,
            CardType = CardType.Sometimes,
            RequiresTarget = true,
            Affects = Effect.DrinkChange,
            ImagePath = "Zot/card_16.jpg",
            CanPlay = (c, me) => CanIgnoreDrink(c, me),
            Play = (c, me, t) => RedirectDrink(c, me, t)
        },
        new()
        {
            Name = "Плохой Пуки! Не смей пить это!",
            Description = "Игнорируйте карту Выпивки. (Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Zot,
            CardType = CardType.Sometimes,
            Affects = Effect.DrinkChange,
            ImagePath = "Zot/card_17.jpg",
            CanPlay = (c, me) => CanIgnoreDrink(c, me),
            Play = (c, me, t) => IgnoreDrink(c, me)
        },
        new()
        {
            Name = "Я так не думаю!",
            Description = "Отменяет карту «иногда». Эта карта может быть Отменена только другой картой Я так не думаю!",
            Owner = CharacterType.Zot,
            CardType = CardType.Sometimes,
            ImagePath = "Zot/card_21.jpg",
            CanPlay = (c, me) => CanCancelSometimes(c, me),
            Play = (c, me, t) => CancelTop(c, me)
        },
        new()
        {
            Name = "Служанка считает, что пора прекратить играть с выпивкой.",
            Description = "Отменяет эффект воздействия карты «иногда» на Выпивку (Включая передачу Выпивки другими игроками, разделения и Игнорирования Выпивки).\nЭту карту можно отменить только картой Я так не думаю!",
            Owner = CharacterType.Zot,
            CardType = CardType.Sometimes,
            ImagePath = "Zot/card_24.jpg",
            CanPlay = (c, me) => CanCancelDrinkChange(c, me),
            Play = (c, me, t) => CancelTop(c, me)
        },
        new()
        {
            Name = "Служанка, принеси ещё выпивки для моих друзей!",
            Description = "Сыграйте эту карту во время своего хода на этапе «Заказа выпивки».\nЗаплатите 1 Золотой Трактиру, чтобы купить 2 дополнительные Выпивки. Вы можете разместить их лицом вниз на стопке «Выпей меня!» любого игрока.",
            Owner = CharacterType.Zot,
            CardType = CardType.Sometimes,
            Amount = 2,
            RequiresTarget = true,
            CanTargetSelf = true,
            ImagePath = "Zot/card_25.jpg",
            CanPlay = (c, me) => CanOrderMore(c, me),
            Play = (c, me, t) => OrderMore(c, me, t)
        },
    };
}