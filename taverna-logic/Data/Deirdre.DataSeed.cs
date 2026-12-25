using taverna_logic.Models;
using taverna_logic.Services;

namespace taverna_logic.Data;

public static partial class DataSeed
{
    public static readonly List<CharacterCard> Deirdre = new()
    {
        new()
        {
            Name = "Давайте выпьем за Богиню!",
            Description = "Каждый игрок (включая вас) вскрывает по карте из колоды Выпивки.\nЕсли вскрывается карта «событие пьянки», сбросьте её (без применения её эффекта) и продолжайте вскрывать карты, пока не попадётся карта Выпивки.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Action,
            ImagePath = "Deirdre/card_12.jpg",
            Play = (c, me, t) => c.DrinkRoundBy = me   // GameService вскроет по выпивке каждому игроку
        },
        new()
        {
            Name = "Моя богиня заставила меня это сделать!",
            Description = "Выберите другого игрока. Он теряет 2 ед. Стойкости.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Action,
            RequiresTarget = true,
            Amount = 2,
            Affects = Effect.Fortitude,
            ImagePath = "Deirdre/card_13.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 2)
        },
        new()
        {
            Name = "О, нет! Похоже, что нарост на твоей руке это гниль мумии!",
            Description = "Выберите другого игрока. Он теряет 2 ед. Стойкости.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Action,
            RequiresTarget = true,
            Affects = Effect.Fortitude,
            ImagePath = "Deirdre/card_15.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 2)
        },
        new()
        {
            Name = "Извини, иногда моё Исцеление просто не работает.",
            Description = "Выберите другого игрока. Он теряет 1 ед. Стойкости.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Action,
            RequiresTarget = true,
            Affects = Effect.Fortitude,
            ImagePath = "Deirdre/card_17.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 1)
        },
        new()
        {
            Name = "Я помолюсь об Исцелении",
            Description = "Выберите другого игрока. Он добавляет 2 к своей Стойкости и платит вам 1 Золотой.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Action,
            RequiresTarget = true,
            Affects = Effect.Fortitude | Effect.Gold,
            ImagePath = "Deirdre/card_18.jpg",
            Play = (ctx, me, target) =>
            {
                target!.Fortitude = Math.Min(20, target.Fortitude + 2);
                me.Gold += Pay(target, 1);
            }
        },
        new()
        {
            Name = "Массовое Исцеление!",
            Description = "Каждый игрок (включая вас) добавляет по 1 к Стойкости. Каждый другой игрок платит вам по 1 Золотому.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Action,
            Affects = Effect.Fortitude | Effect.Gold,
            ImagePath = "Deirdre/card_19.jpg",
            Play = (ctx, me, target) =>
            {
                foreach (var p in ctx.Players.Where(p => !p.IsOut))
                {
                    p.Fortitude = Math.Min(20, p.Fortitude + 1);
                    if (p != me) me.Gold += Pay(p, 1);
                }
            }
        },
        new()
        {
            Name = "Я не такая жрица!",
            Description = "Выберите другого игрока. Он теряет 2 ед. Стойкости.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Action,
            RequiresTarget = true,
            Affects = Effect.Fortitude,
            ImagePath = "Deirdre/card_21.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 2)
        },
        new()
        {
            Name = "Моя богиня исцелила меня.",
            Description = "Добавьте 2 к Стойкости.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Always,
            Amount = 2,
            ImagePath = "Deirdre/card_14.jpg",
            Play = (ctx, me, target) => me.Fortitude = Math.Min(20, me.Fortitude + 2)
        },
        new()
        {
            Name = "Чаевые Служанке!",
            Description = "Игрок по вашему выбору должен заплатить 1 Золотой Трактиру.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Always,
            RequiresTarget = true,
            Affects = Effect.Gold,
            ImagePath = "Deirdre/card_23.jpg",
            Play = (ctx, me, target) => Pay(target!, 1)
        },
        new()
        {
            Name = "Играете? Я с вами!",
            Description = "Сыграйте этой картой во время вашего этапа Совершения действия, чтобы начать раунд «Азарта». Каждый игрок ставит по 1 Золотому. Сейчас вы Контролируете раунд.\n- ИЛИ - Сыграйте этой картой во время раунда «Азарта» для Контроля над раундом.\nВы не можете играть эту карту, если последней картой Контроля была Выигрышная рука.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Action | CardType.Gambling,
            Amount = 6,
            Role = GambleRole.Start,
            ImagePath = "Deirdre/card_26.jpg",
            CanPlay = CanStart
        },
        new()
        {
            Name = "Повышаю!",
            Description = "Даёт Контроль над раундом «Азарта». Каждый игрок (включая вас) ставит на кон ещё по 1 Золотому.\nЕсли вы не можете сделать ставку, то Другие игроки не делают ставку.\nВы не можете играть эту карту, если последней картой Контроля была Выигрышная рука.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Gambling,
            Amount = 2,
            Role = GambleRole.Raise,
            ImagePath = "Deirdre/card_27.jpg",
            CanPlay = CanBet
        },
        new()
        {
            Name = "Выигрышная рука!",
            Description = "Даёт Контроль над раундом «Азарта».\nВы не можете играть эту карту, если последней картой Контроля была Выигрышная рука.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Gambling,
            Role = GambleRole.WinningHand,
            Amount = 2,
            ImagePath = "Deirdre/card_28.jpg",
            CanPlay = CanBet
        },
        new()
        {
            Name = "Сожалею, но сейчас я должна молиться...",
            Description = "Сыграйте эту карту, когда вы должны делать ставку, чтобы не платить и покинуть раунд «Азарта». Вы не сможете больше играть карты «азарта» или «обмана» до конца этого раунда. Всё уже поставленное вами Золото остаётся в игре.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            ImagePath = "Deirdre/card_01.jpg",
            CanPlay = (c, me) => Betting(c, me),
            Play = (c, me, t) => FoldBet(c, me)
        },
        new()
        {
            Name = "Я сохраню эти деньги для бедных.",
            Description = "Сыграйте эту карту, когда вы должны делать ставку, чтобы не платить и покинуть раунд «Азарта». Вы не сможете больше играть карты «азарта» или «обмана» до конца этого раунда. Всё уже поставленное вами Золото остаётся в игре.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            ImagePath = "Deirdre/card_05.jpg",
            CanPlay = (c, me) => Betting(c, me),
            Play = (c, me, t) => FoldBet(c, me)
        },
        new()
        {
            Name = "Не сейчас! Этим людям интересна моя религия!",
            Description = "Сыграйте эту карту, когда вы должны делать ставку, чтобы не платить и покинуть раунд «Азарта». Вы не сможете больше играть карты «азарта» или «обмана» до конца этого раунда. Всё уже поставленное вами Золото остаётся в игре.\n- ИЛИ -\nИгнорируйте карту Выпивки.\n(Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            Affects = Effect.DrinkChange,
            ImagePath = "Deirdre/card_04.jpg",
            CanPlay = (c, me) => CanFoldOrIgnoreDrink(c, me),
            Play = (c, me, t) => FoldOrIgnoreDrink(c, me)
        },
        new()
        {
            Name = "Моя богиня узрела твой постыдный обман!",
            Description = "Сыграйте эту карту, когда другой игрок играет карту «обмана», чтобы Отменить её и закончить раунд «Азарта».\nВы побеждаете в раунде «Азарта».\nВы не можете играть эту карту, если уже покинули раунд «Азарта». (Но Можете играть её в ответ на карту, принуждающую вас покинуть раунд.)",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            Role = GambleRole.EndsRound,
            ImagePath = "Deirdre/card_06.jpg",
            CanPlay = (c, me) => CanCallCheat(c, me),
            Play = (c, me, t) => CallCheat(c, me)
        },
        new()
        {
            Name = "Ох, думаю, Служанка решила, что это были её чаевые...",
            Description = "Сыграйте этой картой в любое время, чтобы закончить раунд «Азарта». Всё поставленное Золото отходит Трактиру.\nВы можете играть эту карту, даже если покинули раунд «Азарта». Вы не можете играть эту карту, когда раунд уже закончился, в ответ на карту повышения ставок или в ответ на карту, заканчивающую раунд.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            Role = GambleRole.EndsRound,
            ImagePath = "Deirdre/card_22.jpg",
            CanPlay = (c, me) => CanTips(c, me),
            Play = (c, me, t) => Tips(c, me)
        },
        new()
        {
            Name = "Моя Богиня даровала это!",
            Description = "Сыграйте эту карту, когда вы теряете Золото. (Включая плату Золотом, ставку Золотом или отъём вашего Золота.)\nЗаплатите Золотом из кассы Трактира, а не из своего Тайника.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            ImagePath = "Deirdre/card_02.jpg",
            CanPlay = (c, me) => CanTavernPay(c, me),
            Play = (c, me, t) => TavernPay(c, me)
        },
        new()
        {
            Name = "Жрица может достать деньги практически везде!",
            Description = "Сыграйте эту карту, когда вы теряете Золото. (Включая плату Золотом, ставку Золотом или отъём вашего Золота.)\nЗаплатите Золотом из кассы Трактира, а не из своего Тайника.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            ImagePath = "Deirdre/card_03.jpg",
            CanPlay = (c, me) => CanTavernPay(c, me),
            Play = (c, me, t) => TavernPay(c, me)
        },
        new()
        {
            Name = "Воду в Вино",
            Description = "Сыграйте эту карту после того, как другой игрок вскроет карту Выпивки. Помимо своего обычного эффекта, карта Выпивки добавляет 2 к Опьянению.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            Amount = 2,
            Affects = Effect.DrinkChange,
            ImagePath = "Deirdre/card_07.jpg",
            CanPlay = (c, me) => CanSpikeDrink(c, me),
            Play = (c, me, t) => SpikeDrink(c, me)
        },
        new()
        {
            Name = "Вино в Воду",
            Description = "Уменьшает Опьянение от Выпивки на 2. (Опьянение от Выпивки не может опуститься ниже 0.)\n(Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            Affects = Effect.DrinkChange,
            ImagePath = "Deirdre/card_08.jpg",
            CanPlay = (c, me) => CanDiluteDrink(c, me),
            Play = (c, me, t) => DiluteDrink(c, me)
        },
        new()
        {
            Name = "Судя по твоему виду, тебе это нужнее, чем мне!",
            Description = "Передайте вскрытую вами карту Выпивки другому игроку. Он получает все эффекты от неё вместо вас.\n(Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            RequiresTarget = true,
            Affects = Effect.DrinkChange,
            ImagePath = "Deirdre/card_09.jpg",
            CanPlay = (c, me) => CanIgnoreDrink(c, me),
            Play = (c, me, t) => RedirectDrink(c, me, t)
        },
        new()
        {
            Name = "Не будь глупцом!",
            Description = "Игнорируйте карту «действие» или «иногда», воздействующие на вашу Стойкость или Опьянение.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            ImagePath = "Deirdre/card_10.jpg",
            CanPlay = (c, me) => CanIgnoreCard(c, me, Effect.Fortitude | Effect.Alcohol),
            Play = (c, me, t) => IgnoreCard(c, me)
        },
        new()
        {
            Name = "Моя Богиня защищает меня!",
            Description = "Игнорируйте карту «действие» или «иногда», воздействующую на вашу Стойкость.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            Amount = 2,
            ImagePath = "Deirdre/card_16.jpg",
            CanPlay = (c, me) => CanIgnoreCard(c, me, Effect.Fortitude),
            Play = (c, me, t) => IgnoreCard(c, me)
        },
        new()
        {
            Name = "Такое не нравится моей Богине!",
            Description = "Сыграйте эту карту сразу после того, как другой игрок нанёс урон вашей Стойкости. Он тоже теряет 2 ед. Стойкости.\nВы не можете сыграть эту карту, если играли карты для уменьшения или Игнорирования потери Стойкости.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            ImagePath = "Deirdre/card_20.jpg",
            CanPlay = (c, me) => CanReflect(c, me),
            Play = (c, me, t) => Reflect(c, me)
        },
        new()
        {
            Name = "Я так не думаю!",
            Description = "Отменяет карту «иногда». Эта карта может быть Отменена только другой картой Я так не думаю!",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            ImagePath = "Deirdre/card_11.jpg",
            CanPlay = (c, me) => CanCancelSometimes(c, me),
            Play = (c, me, t) => CancelTop(c, me)
        },
        new()
        {
            Name = "Служанка считает, что пора прекратить играть с выпивкой.",
            Description = "Отменяет эффект воздействия карты «иногда» на Выпивку (Включая передачу Выпивки другими игроками, разделения и Игнорирования Выпивки). Эту карту можно отменить только картой Я так не думаю!",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            ImagePath = "Deirdre/card_24.jpg",
            CanPlay = (c, me) => CanCancelDrinkChange(c, me),
            Play = (c, me, t) => CancelTop(c, me)
        },
        new()
        {
            Name = "Служанка, принеси ещё выпивки для моих друзей!",
            Description = "Сыграйте эту карту во время своего хода на этапе «Заказа выпивки».\nЗаплатите 1 Золотой Трактиру, чтобы купить 2 дополнительные Выпивки. Вы можете разместить их лицом вниз на стопке «Выпей меня!» любого игрока.",
            Owner = CharacterType.Deirdre,
            CardType = CardType.Sometimes,
            Amount = 2,
            RequiresTarget = true,
            CanTargetSelf = true,
            ImagePath = "Deirdre/card_25.jpg",
            CanPlay = (c, me) => CanOrderMore(c, me),
            Play = (c, me, t) => OrderMore(c, me, t)
        },
    };
}