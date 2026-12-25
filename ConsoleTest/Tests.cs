using taverna_logic;
using taverna_logic.Data;
using taverna_logic.Models;
using taverna_logic.Services;

public static class Tests
{
    static int ok, bad;
    static readonly GameService svc = new();

    static CharacterCard C(CharacterType who, string startsWith)
    {
        var list = who switch
        {
            CharacterType.Fiona => DataSeed.Fiona, CharacterType.Zot => DataSeed.Zot,
            CharacterType.Gerki => DataSeed.Gerki, _ => DataSeed.Deirdre
        };
        return list.First(c => c.Name.StartsWith(startsWith));
    }

    static DrinkCard D(string name) => DataSeed.Drinks.First(d => d.Name == name);

    // партия на двоих: руки заданы, ходит игрок 0
    static SessionContext Setup(CharacterType a, CharacterType b, Phase phase,
        CharacterCard[] hand0, CharacterCard[] hand1)
    {
        var ctx = svc.StartGame(new[] { ("A", a), ("B", b) });
        ctx.CurrentIndex = 0;
        ctx.Phase = phase;
        ctx.Players[0].Hand.Clear(); ctx.Players[0].Hand.AddRange(hand0);
        ctx.Players[1].Hand.Clear(); ctx.Players[1].Hand.AddRange(hand1);
        return ctx;
    }

    static void Is(string name, object expected, object actual)
    {
        if (Equals(expected, actual)) { ok++; Console.WriteLine($"  ok    {name}"); }
        else { bad++; Console.WriteLine($"  FAIL  {name}: ожидали {expected}, получили {actual}"); }
    }

    public static void Run()
    {
        // 1. урон проходит, если никто не отвечает
        var ctx = Setup(CharacterType.Fiona, CharacterType.Zot, Phase.Action,
            new[] { C(CharacterType.Fiona, "Кто вякнул") }, new CharacterCard[0]);
        svc.PlayAction(ctx, 0, 1);
        Is("урон 2 без ответа: стойкость Зота", 18, ctx.Players[1].Fortitude);
        Is("после действия этап заказа выпивки", Phase.OrderDrink, ctx.Phase);

        // 2. Зот игнорирует урон
        ctx = Setup(CharacterType.Fiona, CharacterType.Zot, Phase.Action,
            new[] { C(CharacterType.Fiona, "Кто вякнул") }, new[] { C(CharacterType.Zot, "Сейчас ты меня видишь") });
        svc.PlayAction(ctx, 0, 1);
        Is("ждём Зота", 1, svc.WaitingFor(ctx)?.Index ?? -1);
        svc.PlayCard(ctx, 1, 0);
        Is("урон проигнорирован: стойкость Зота", 20, ctx.Players[1].Fortitude);
        Is("стек пуст", 0, ctx.Stack.Count);

        // 3. кража золота и игнор: у вора ничего не прибавилось
        ctx = Setup(CharacterType.Gerki, CharacterType.Zot, Phase.OrderDrink,
            new[] { C(CharacterType.Gerki, "Ну... я не вижу") }, new[] { C(CharacterType.Zot, "Звёзды говорят") });
        svc.PlayCard(ctx, 0, 0, 1);
        svc.PlayCard(ctx, 1, 0);
        Is("кража проигнорирована: золото Герки", 8, ctx.Players[0].Gold);
        Is("кража проигнорирована: золото Зота", 8, ctx.Players[1].Gold);

        // 3b. кража без ответа
        ctx = Setup(CharacterType.Gerki, CharacterType.Zot, Phase.OrderDrink,
            new[] { C(CharacterType.Gerki, "Ну... я не вижу") }, new CharacterCard[0]);
        svc.PlayCard(ctx, 0, 0, 1);
        Is("кража без ответа: золото Герки", 9, ctx.Players[0].Gold);
        Is("кража без ответа: золото Зота", 7, ctx.Players[1].Gold);

        // 4. платит таверна: вор получил, жертва не потеряла
        ctx = Setup(CharacterType.Gerki, CharacterType.Zot, Phase.OrderDrink,
            new[] { C(CharacterType.Gerki, "Ну... я не вижу") }, new[] { C(CharacterType.Zot, "Превращаю орехи") });
        svc.PlayCard(ctx, 0, 0, 1);
        svc.PlayCard(ctx, 1, 0);
        Is("платит таверна: золото Герки", 9, ctx.Players[0].Gold);
        Is("платит таверна: золото Зота", 8, ctx.Players[1].Gold);

        // 5. выпивка и игнор; игнор отменён "Я так не думаю!"
        ctx = Setup(CharacterType.Fiona, CharacterType.Zot, Phase.Drink,
            new[] { C(CharacterType.Fiona, "Этой штукой я очищу кровь") }, new[] { C(CharacterType.Zot, "Я так не думаю") });
        ctx.Players[0].DrinkMe.Clear(); ctx.Players[0].DrinkMe.Push(D("Эль \"Дыхание дракона\""));
        svc.Carouse(ctx);
        svc.PlayCard(ctx, 0, 0);          // игнорирую выпивку
        Is("ждём Зота с отменой", 1, svc.WaitingFor(ctx)?.Index ?? -1);
        svc.PlayCard(ctx, 1, 0);          // отменяю игнор
        Is("игнор отменён: опьянение Фионы", 4, ctx.Players[0].Alcohol);
        Is("ход перешёл", 1, ctx.CurrentIndex);

        ctx = Setup(CharacterType.Fiona, CharacterType.Zot, Phase.Drink,
            new[] { C(CharacterType.Fiona, "Этой штукой я очищу кровь") }, new CharacterCard[0]);
        ctx.Players[0].DrinkMe.Clear(); ctx.Players[0].DrinkMe.Push(D("Эль \"Дыхание дракона\""));
        svc.Carouse(ctx);
        svc.PlayCard(ctx, 0, 0);
        Is("игнор сработал: опьянение Фионы", 0, ctx.Players[0].Alcohol);

        // 6. ответный урон в окне после урона
        ctx = Setup(CharacterType.Fiona, CharacterType.Zot, Phase.Action,
            new[] { C(CharacterType.Fiona, "Кто вякнул") }, new[] { C(CharacterType.Zot, "Нет, Пуки") });
        svc.PlayAction(ctx, 0, 1);
        Is("после урона Зот может ответить", 1, svc.WaitingFor(ctx)?.Index ?? -1);
        svc.PlayCard(ctx, 1, 0);
        Is("ответный урон: стойкость Фионы", 18, ctx.Players[0].Fortitude);
        Is("стойкость Зота", 18, ctx.Players[1].Fortitude);

        // 7. разделить выпивку
        ctx = Setup(CharacterType.Fiona, CharacterType.Zot, Phase.Drink,
            new[] { C(CharacterType.Fiona, "Ну же, друг мой") }, new CharacterCard[0]);
        ctx.Players[0].DrinkMe.Clear(); ctx.Players[0].DrinkMe.Push(D("Вино"));
        svc.Carouse(ctx);
        svc.PlayCard(ctx, 0, 0, 1);
        Is("разделили вино: Фиона", 1, ctx.Players[0].Alcohol);
        Is("разделили вино: Зот", 1, ctx.Players[1].Alcohol);

        // 8. заказ выпивки по своей инициативе
        ctx = Setup(CharacterType.Fiona, CharacterType.Zot, Phase.OrderDrink,
            new[] { C(CharacterType.Fiona, "Служанка, принеси") }, new CharacterCard[0]);
        svc.PlayCard(ctx, 0, 0, 1);
        Is("заказали ещё: в стопке Зота", 3, ctx.Players[1].DrinkMe.Count);
        Is("заплатили таверне", 7, ctx.Players[0].Gold);
        Is("этап не сменился", Phase.OrderDrink, ctx.Phase);

        // 9. принуждение пить
        ctx = Setup(CharacterType.Fiona, CharacterType.Zot, Phase.OrderDrink,
            new[] { C(CharacterType.Fiona, "Мы в трактире") }, new CharacterCard[0]);
        ctx.Players[1].DrinkMe.Clear(); ctx.Players[1].DrinkMe.Push(D("Вино"));
        svc.PlayCard(ctx, 0, 0, 1);
        Is("Зот вскрыл вино: опьянение", 2, ctx.Players[1].Alcohol);
        Is("стопка Зота пуста", 0, ctx.Players[1].DrinkMe.Count);

        // 10. "Выпьем до дна" и "Воду в вино" не влияют на пьянки; добавление +2
        ctx = Setup(CharacterType.Fiona, CharacterType.Deirdre, Phase.Drink,
            new CharacterCard[0], new[] { C(CharacterType.Deirdre, "Воду в Вино") });
        ctx.Players[0].DrinkMe.Clear(); ctx.Players[0].DrinkMe.Push(D("Вино"));
        svc.Carouse(ctx);
        svc.PlayCard(ctx, 1, 0);
        Is("+2 к вину: опьянение", 4, ctx.Players[0].Alcohol);

        // 11. пьянка "Пьём по кругу!": все получают выпивку
        ctx = Setup(CharacterType.Fiona, CharacterType.Zot, Phase.Drink, new CharacterCard[0], new CharacterCard[0]);
        ctx.Players[0].DrinkMe.Clear(); ctx.Players[0].DrinkMe.Push(D("Пьём по кругу!"));
        ctx.Table.DrinkDeck.Push(D("Вино"));
        svc.Carouse(ctx);
        Is("пьём по кругу: Фиона", 2, ctx.Players[0].Alcohol);
        Is("пьём по кругу: Зот", 2, ctx.Players[1].Alcohol);

        // 12. "Кто больше выпьет!": победитель получает золото
        ctx = Setup(CharacterType.Fiona, CharacterType.Zot, Phase.Drink, new CharacterCard[0], new CharacterCard[0]);
        ctx.Players[0].DrinkMe.Clear(); ctx.Players[0].DrinkMe.Push(D("Кто больше выпьет!"));
        ctx.Table.DrinkDeck.Push(D("Светлое пиво"));      // достанется второму
        ctx.Table.DrinkDeck.Push(D("Эль \"Дыхание дракона\""));   // достанется первому
        svc.Carouse(ctx);
        Is("состязание: золото победителя", 9, ctx.Players[0].Gold);
        Is("состязание: золото проигравшего", 7, ctx.Players[1].Gold);

        // ===== азарт =====
        var none = new CharacterCard[0];

        // 1. старт, все ставят, спасовали - стартовавший выигрывает банк
        ctx = Setup(CharacterType.Fiona, CharacterType.Gerki, Phase.Action, new[] { C(CharacterType.Fiona, "Играете?") }, none);
        svc.PlayAction(ctx, 0);
        Is("азарт: раунд идёт", Phase.Gambling, ctx.Phase);
        Is("азарт: банк", 2, ctx.Gambling!.Pot);
        Is("азарт: ходит второй", 1, svc.WaitingFor(ctx)?.Index ?? -1);
        svc.PassGambling(ctx, 1);
        Is("азарт: победитель забрал банк", 9, ctx.Players[0].Gold);
        Is("азарт: проигравший", 7, ctx.Players[1].Gold);
        Is("азарт: после раунда заказ выпивки", Phase.OrderDrink, ctx.Phase);
        Is("азарт: раунд очищен", true, ctx.Gambling == null);

        // 2. шулерство перехватывает контроль
        ctx = Setup(CharacterType.Fiona, CharacterType.Gerki, Phase.Action, new[] { C(CharacterType.Fiona, "Играете?") },
            new[] { C(CharacterType.Gerki, "Ой... Я уронил") });
        svc.PlayAction(ctx, 0);
        svc.PlayGambling(ctx, 1, 0);
        Is("шулер: ходит первый", 0, svc.WaitingFor(ctx)?.Index ?? -1);
        svc.PassGambling(ctx, 0);
        Is("шулер: выиграл золото", 9, ctx.Players[1].Gold);

        // 3. после "Выигрышной руки" азарт играть нельзя
        ctx = Setup(CharacterType.Fiona, CharacterType.Gerki, Phase.Action, new[] { C(CharacterType.Fiona, "Играете?"), C(CharacterType.Fiona, "Повышаю!") },
            new[] { C(CharacterType.Gerki, "Выигрышная рука!") });
        svc.PlayAction(ctx, 0);
        svc.PlayGambling(ctx, 1, 0);
        Is("козырь: Повышаю запрещено", false, svc.CanUse(ctx.Players[0].Hand[0], ctx, ctx.Players[0]));

        // 4. повышение ставки
        ctx = Setup(CharacterType.Fiona, CharacterType.Gerki, Phase.Action, new[] { C(CharacterType.Fiona, "Играете?") },
            new[] { C(CharacterType.Gerki, "Повышаю!") });
        svc.PlayAction(ctx, 0);
        svc.PlayGambling(ctx, 1, 0);
        Is("повышение: банк", 4, ctx.Gambling!.Pot);
        svc.PassGambling(ctx, 0);
        Is("повышение: выиграл повысивший", 10, ctx.Players[1].Gold);

        // 4b. золото уходит из тайника
        ctx = Setup(CharacterType.Gerki, CharacterType.Fiona, Phase.Action, new[] { C(CharacterType.Gerki, "Играете?") },
            new[] { C(CharacterType.Fiona, "Отвали! Я полирую") });
        svc.PlayAction(ctx, 0);
        svc.PlayCard(ctx, 1, 0);
        Is("выход со ставки: банк", 1, ctx.Gambling?.Pot ?? 1);
        Is("выход со ставки: золото осталось", 8, ctx.Players[1].Gold);
        Is("выход со ставки: раунд закончился", true, ctx.Gambling == null);
        Is("выход со ставки: победитель", 8, ctx.Players[0].Gold);

        // 5. чаевые: всё золото таверне
        ctx = Setup(CharacterType.Gerki, CharacterType.Fiona, Phase.Action, new[] { C(CharacterType.Gerki, "Играете?") },
            new[] { C(CharacterType.Fiona, "Ох, думаю, Служанка") });
        svc.PlayAction(ctx, 0);
        svc.PlayCard(ctx, 1, 0);
        Is("чаевые: золото первого", 7, ctx.Players[0].Gold);
        Is("чаевые: золото второго", 7, ctx.Players[1].Gold);
        Is("чаевые: раунд закрыт", true, ctx.Gambling == null);

        // 6. поймали шулера
        ctx = Setup(CharacterType.Fiona, CharacterType.Gerki, Phase.Action,
            new[] { C(CharacterType.Fiona, "Играете?"), C(CharacterType.Fiona, "Я считаю, что ты сжульничал") },
            new[] { C(CharacterType.Gerki, "Ой... Я уронил") });
        svc.PlayAction(ctx, 0);
        svc.PlayGambling(ctx, 1, 0);
        Is("поймали: ждём Фиону", 0, svc.WaitingFor(ctx)?.Index ?? -1);
        svc.PlayCard(ctx, 0, 0);
        Is("поймали: Фиона забрала банк", 9, ctx.Players[0].Gold);

        // 7. "Стырил монету" и "Хм... ты думал, что победил"
        ctx = Setup(CharacterType.Fiona, CharacterType.Gerki, Phase.Action, new[] { C(CharacterType.Fiona, "Играете?") },
            new[] { C(CharacterType.Gerki, "Хм... Я знаю") });
        svc.PlayAction(ctx, 0);
        svc.PassGambling(ctx, 1);
        Is("перехват выигрыша: ждём Герки", 1, svc.WaitingFor(ctx)?.Index ?? -1);
        svc.PlayCard(ctx, 1, 0);
        Is("перехват выигрыша: золото Герки", 9, ctx.Players[1].Gold);
        Is("перехват выигрыша: золото Фионы", 7, ctx.Players[0].Gold);

        // 8. "Давайте выпьем за Богиню!": у каждого своя выпивка
        ctx = Setup(CharacterType.Deirdre, CharacterType.Zot, Phase.Action, new[] { C(CharacterType.Deirdre, "Давайте выпьем") }, new CharacterCard[0]);
        ctx.Table.DrinkDeck.Push(D("Вино"));
        ctx.Table.DrinkDeck.Push(D("Эль \"Дыхание дракона\""));
        svc.PlayAction(ctx, 0);
        Is("за Богиню: Дейрдре", 4, ctx.Players[0].Alcohol);
        Is("за Богиню: Зот", 2, ctx.Players[1].Alcohol);
        Is("за Богиню: этап заказа", Phase.OrderDrink, ctx.Phase);

        Console.WriteLine($"\nпройдено {ok}, провалено {bad}");
        if (bad > 0) Environment.Exit(1);
    }
}