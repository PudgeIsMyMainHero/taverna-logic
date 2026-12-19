using taverna_logic.Models;
using taverna_logic.Services;

namespace taverna_logic.Data;

public static partial class DataSeed
{
    public static readonly List<CharacterCard> Fiona = new()
    {
        // ===================== ДЕЙСТВИЕ =====================
        new()
        {
            Name = "Эй, ребята... Одолжите пару золотых на ремонт доспехов?",
            Description = "Каждый другой игрок платит вам по 1 Золотому.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Action,
            Affects = Effect.Gold,
            ImagePath = "Fiona/card_06.jpg",
            Play = (ctx, me, target) =>
            {
                foreach (var p in ctx.Players.Where(p => p != me && !p.IsOut))
                    me.Gold += Pay(p, 1);
            }
        },
        new()
        {
            Name = "Будет ещё больнее, если сделать вот так!",
            Description = "Выберите другого игрока. Он теряет 1 ед. Стойкости.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Action,
            RequiresTarget = true,
            Amount = 2,
            Affects = Effect.Fortitude,
            ImagePath = "Fiona/card_15.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 1)
        },
        new()
        {
            Name = "А затем я схватила Огра вот так.",
            Description = "Выберите другого игрока. Он теряет 3 ед. Стойкости.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Action,
            RequiresTarget = true,
            Affects = Effect.Fortitude,
            ImagePath = "Fiona/card_18.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 3)
        },
        new()
        {
            Name = "Эй! Довольно шуток про бронелифчик!",
            Description = "Выберите другого игрока. Он теряет 2 ед. Стойкости.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Action,
            RequiresTarget = true,
            Amount = 2,
            Affects = Effect.Fortitude,
            ImagePath = "Fiona/card_19.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 2)
        },
        new()
        {
            Name = "Кто вякнул, что я не Леди?",
            Description = "Выберите другого игрока. Он теряет 2 ед. Стойкости.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Action,
            RequiresTarget = true,
            Affects = Effect.Fortitude,
            ImagePath = "Fiona/card_20.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 2)
        },
        new()
        {
            Name = "Так ты хочешь помериться силой?",
            Description = "Выберите другого игрока. Он теряет 1 ед. Стойкости.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Action,
            RequiresTarget = true,
            Affects = Effect.Fortitude,
            ImagePath = "Fiona/card_21.jpg",
            Play = (ctx, me, target) => DecreaseFortitude(target!, 1)
        },

        // ===================== ВСЕГДА =====================
        new()
        {
            Name = "Мы в трактире, а ты не пьёшь. Да что с тобой такое?!",
            Description = "Выберите другого игрока. Он должен вскрыть верхнюю карту Выпивки из своей стопки «Выпей меня!»",
            Owner = CharacterType.Fiona,
            CardType = CardType.Always,
            RequiresTarget = true,
            ImagePath = "Fiona/card_12.jpg",
            Play = (c, me, t) => ForceDrink(c, me, t)
        },
        new()
        {
            Name = "Да на мне ни царапины!",
            Description = "Добавьте 2 к Стойкости.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Always,
            ImagePath = "Fiona/card_16.jpg",
            Play = (ctx, me, target) => me.Fortitude = Math.Min(20, me.Fortitude + 2)
        },
        new()
        {
            Name = "Чаевые Служанке!",
            Description = "Игрок по вашему выбору должен заплатить 1 Золотой Трактиру.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Always,
            RequiresTarget = true,
            Affects = Effect.Gold,
            ImagePath = "Fiona/card_23.jpg",
            Play = (ctx, me, target) => Pay(target!, 1)
        },

        // ===================== АЗАРТ =====================
        new()
        {
            Name = "Играете? Я с вами!",
            Description = "Сыграйте этой картой во время вашего этапа Совершения действия, чтобы начать раунд «Азарта». Каждый игрок ставит по 1 Золотому. Сейчас Вы Контролируете раунд.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Action | CardType.Gambling,
            Amount = 6,
            Role = GambleRole.Start,
            ImagePath = "Fiona/card_26.jpg",
            CanPlay = NotYet   // TODO: азарт
        },
        new()
        {
            Name = "Повышаю!",
            Description = "Даёт контроль над раундом «Азарта». Каждый игрок (включая вас) ставит на кон ещё по 1 Золотому.\nЕсли вы не можете сделать ставку, то Другие игроки не делают ставку.\nВы не можете играть эту карту, если последней картой Контроля была Выигрышная рука.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Gambling,
            Amount = 2,
            Role = GambleRole.Raise,
            ImagePath = "Fiona/card_27.jpg",
            CanPlay = NotYet   // TODO: азарт
        },
        new()
        {
            Name = "Выигрышная рука!",
            Description = "Даёт Контроль над раундом «Азарта».\nВы не можете играть эту карту, если последней картой Контроля была Выигрышная рука.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Gambling,
            Amount = 2,
            ImagePath = "Fiona/card_28.jpg",
            CanPlay = NotYet   // TODO: азарт
        },

        // ===================== ИНОГДА: азарт и золото =====================
        new()
        {
            Name = "Отвали! Я полирую свой арсенал",
            Description = "Сыграйте эту карту, когда вы должны делать ставку, чтобы не платить и покинуть раунд «Азарта». Вы не сможете больше играть карты «азарта» или «обмана» до конца этого раунда. Всё уже поставленное вами Золото остаётся в игре.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            ImagePath = "Fiona/card_01.jpg",
            CanPlay = (c, me) => Betting(c, me),
            Play = (c, me, t) => FoldBet(c, me)
        },
        new()
        {
            Name = "Отвали! Я сортирую оружие по размеру.",
            Description = "Сыграйте эту карту, когда вы должны делать ставку, чтобы не платить и покинуть раунд «Азарта». Вы не сможете больше играть карты «азарта» или «обмана» до конца этого раунда. Всё уже поставленное вами Золото остаётся в игре.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            ImagePath = "Fiona/card_05.jpg",
            CanPlay = (c, me) => Betting(c, me),
            Play = (c, me, t) => FoldBet(c, me)
        },
        new()
        {
            Name = "Так вот что гремело в моём доспехе!",
            Description = "Сыграйте эту карту, когда вы теряете Золото. (Включая плату Золотом, ставку Золотом или отъём вашего Золота.)\nЗаплатите Золотом из кассы Трактира, а не из своего Тайника.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            ImagePath = "Fiona/card_02.jpg",
            CanPlay = (c, me) => CanTavernPay(c, me),
            Play = (c, me, t) => TavernPay(c, me)
        },
        new()
        {
            Name = "Мне нравится этот город! Они дали мне скидку на ремонт!",
            Description = "Сыграйте эту карту, когда вы теряете Золото. (Включая плату Золотом, ставку Золотом или отъём вашего Золота.)\nЗаплатите Золотом из кассы Трактира, а не из своего Тайника.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            ImagePath = "Fiona/card_04.jpg",
            CanPlay = (c, me) => CanTavernPay(c, me),
            Play = (c, me, t) => TavernPay(c, me)
        },
        new()
        {
            Name = "Я считаю, что ты сжульничал. У тебя есть два варианта...",
            Description = "Сыграйте эту карту, когда другой игрок играет карту «обмана», чтобы отменить её и закончить раунд «Азарта».\nВы побеждаете в раунде «Азарта».\nВы не можете играть эту карту, если уже покинули раунд «Азарта». (Но можете играть её в ответ на карту, принуждающую вас покинуть раунд.)",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            Role = GambleRole.EndsRound,
            ImagePath = "Fiona/card_03.jpg",
            CanPlay = (c, me) => CanCallCheat(c, me),
            Play = (c, me, t) => CallCheat(c, me)
        },
        new()
        {
            Name = "Ох, думаю, Служанка решила, что это были её чаевые...",
            Description = "Сыграйте этой картой в любое время, чтобы закончить раунд «Азарта». Всё поставленное Золото отходит Трактиру.\nВы можете играть эту карту, даже если покинули раунд «Азарта». Вы не можете играть эту карту, когда раунд уже закончился, в ответ на карту повышения ставок или в ответ на карту, заканчивающую раунд.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            Role = GambleRole.EndsRound,
            ImagePath = "Fiona/card_22.jpg",
            CanPlay = (c, me) => CanTips(c, me),
            Play = (c, me, t) => Tips(c, me)
        },

        // ===================== ИНОГДА: выпивка =====================
        new()
        {
            Name = "Нет ничего лучше, чем пинта жидкой храбрости!",
            Description = "Добавьте Опьянение от выпитой вами Выпивки к Стойкости, а не к вашему Опьянению.\n(Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            Affects = Effect.DrinkChange,
            ImagePath = "Fiona/card_07.jpg",
            CanPlay = (c, me) => CanIgnoreDrink(c, me),
            Play = (c, me, t) => Courage(c, me)
        },
        new()
        {
            Name = "Выпьем до дна, дружище!",
            Description = "Сыграйте эту карту после того, как другой игрок вскроет карту Выпивки. Он должен вскрыть ещё одну карту из стопки «Выпей меня!».",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            ImagePath = "Fiona/card_09.jpg",
            CanPlay = (c, me) => CanDrinkMore(c, me),
            Play = (c, me, t) => DrinkMore(c, me)
        },
        new()
        {
            Name = "Этой штукой я очищу кровь со своего меча!",
            Description = "Игнорируйте карту Выпивки. (Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            Affects = Effect.DrinkChange,
            ImagePath = "Fiona/card_11.jpg",
            CanPlay = (c, me) => CanIgnoreDrink(c, me),
            Play = (c, me, t) => IgnoreDrink(c, me)
        },
        new()
        {
            Name = "Этой штукой я очищу ржавчину со своих доспехов!",
            Description = "Игнорируйте карту Выпивки.\n(Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            Affects = Effect.DrinkChange,
            ImagePath = "Fiona/card_14.jpg",
            CanPlay = (c, me) => CanIgnoreDrink(c, me),
            Play = (c, me, t) => IgnoreDrink(c, me)
        },
        new()
        {
            Name = "Ну же, друг мой, садись и выпей со мной!",
            Description = "Поделитесь вскрытой вами Выпивкой с другим игроком. Каждый из вас получает по половине от полного эффекта (округляя вверх).\n(Вы можете посмотреть карту Выпивки прежде, чем решите сыграть эту карту.)",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            RequiresTarget = true,
            Affects = Effect.DrinkChange,
            ImagePath = "Fiona/card_13.jpg",
            CanPlay = (c, me) => CanIgnoreDrink(c, me),
            Play = (c, me, t) => SplitDrink(c, me, t)
        },
        new()
        {
            Name = "Служанка считает, что пора прекратить играть с выпивкой.",
            Description = "Отменяет эффект воздействия карты «иногда» на Выпивку (Включая передачу Выпивки другими игроками, разделения и Игнорирования Выпивки).\nЭту карту можно отменить только картой Я так не думаю!",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            ImagePath = "Fiona/card_24.jpg",
            CanPlay = (c, me) => CanCancelDrinkChange(c, me),
            Play = (c, me, t) => CancelTop(c, me)
        },
        new()
        {
            Name = "Служанка, принеси ещё выпивки для моих друзей!",
            Description = "Сыграйте эту карту во время своего хода на этапе «Заказа выпивки».\nЗаплатите 1 Золотой Трактиру, чтобы купить 2 дополнительные Выпивки. Вы можете разместить их лицом вниз на стопке «Выпей меня!» любого игрока.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            Amount = 2,
            RequiresTarget = true,
            CanTargetSelf = true,
            ImagePath = "Fiona/card_25.jpg",
            CanPlay = (c, me) => CanOrderMore(c, me),
            Play = (c, me, t) => OrderMore(c, me, t)
        },

        // ===================== ИНОГДА: защита и ответ =====================
        new()
        {
            Name = "Я так не думаю!",
            Description = "Отменяет карту «иногда». Эта карта может быть Отменена только другой картой Я так не думаю!",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            ImagePath = "Fiona/card_08.jpg",
            CanPlay = (c, me) => CanCancelSometimes(c, me),
            Play = (c, me, t) => CancelTop(c, me)
        },
        new()
        {
            Name = "К счастью для меня, я надела доспех.",
            Description = "Игнорируйте карту «действие» или «иногда», воздействующую на вашу Стойкость.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            Amount = 2,
            ImagePath = "Fiona/card_10.jpg",
            CanPlay = (c, me) => CanIgnoreCard(c, me, Effect.Fortitude),
            Play = (c, me, t) => IgnoreCard(c, me)
        },
        new()
        {
            Name = "Извини, просто у меня инстинкт целиться в голову...",
            Description = "Сыграйте эту карту сразу после того, как другой игрок нанёс урон вашей Стойкости. Он тоже теряет 2 ед. Стойкости.\nВы не можете сыграть эту карту, если играли карты для уменьшения или Игнорирования потери Стойкости.",
            Owner = CharacterType.Fiona,
            CardType = CardType.Sometimes,
            Amount = 2,
            ImagePath = "Fiona/card_17.jpg",
            CanPlay = (c, me) => CanReflect(c, me),
            Play = (c, me, t) => Reflect(c, me)
        },
    };

}
