using taverna_logic.Models;

namespace taverna_logic.Data;

public static partial class DataSeed
{
    public static readonly List<DrinkCard> Drinks = new()
    {
        new()
        {
            Name = "Светлое пиво",
            Description = "Обычная выпивка: опьянение повышается на 1.",
            Amount = 3, Alcohol = 1, ImagePath = "card_01.jpg"
        },
        new()
        {
            Name = "Тёмное пиво",
            Description = "Обычная выпивка: опьянение повышается на 1.",
            Amount = 3, Alcohol = 1, ImagePath = "card_02.jpg"
        },
        new()
        {
            Name = "Вино",
            Description = "Обычная выпивка: опьянение повышается на 2.",
            Amount = 3, Alcohol = 2, ImagePath = "card_03.jpg"
        },
        new()
        {
            Name = "Светлое пиво с \"прицепом\"",
            Description = "Раскрой ещё одну карту выпивки и добавь её эффект. Крепость самой выпивки 1.",
            Alcohol = 1, HasChaser = true, ImagePath = "card_04.jpg"
        },
        new()
        {
            Name = "Тёмное пиво с \"прицепом\"",
            Description = "Раскрой ещё одну карту выпивки и добавь её эффект. Крепость самой выпивки 1.",
            Alcohol = 1, HasChaser = true, ImagePath = "card_05.jpg"
        },
        new()
        {
            Name = "Вино с \"прицепом\"",
            Description = "Раскрой ещё одну карту выпивки и добавь её эффект. Крепость самой выпивки 2.",
            Alcohol = 2, HasChaser = true, ImagePath = "card_06.jpg"
        },
        new()
        {
            Name = "Эль \"Дыхание дракона\"",
            Description = "Обычная выпивка: опьянение повышается на 4.",
            Amount = 3, Alcohol = 4, ImagePath = "card_07.jpg"
        },
        new()
        {
            Name = "Эльфийское вино",
            Description = "Обычная выпивка: опьянение повышается на 3.",
            Amount = 2, Alcohol = 3, ImagePath = "card_08.jpg"
        },
        new()
        {
            Name = "Эльфийское вино с \"прицепом\"",
            Description = "Раскрой ещё одну карту выпивки и добавь её эффект. Крепость самой выпивки 3.",
            Alcohol = 3, HasChaser = true, ImagePath = "card_09.jpg"
        },
        new()
        {
            Name = "Троллье пойло",
            Description = "Крепость выпивки 1, стойкость понижается на 1. Если вы Тролль, то вместо этого крепость 2.",
            Alcohol = 1, FortitudeChange = -1, ImagePath = "card_10.jpg"
        },
        new()
        {
            Name = "Помойная водица",
            Description = "Понижает стойкость на 1.",
            FortitudeChange = -1, ImagePath = "card_11.jpg"
        },
        new()
        {
            Name = "Орочья бурда",
            Description = "Стойкость понижается на 2. Если вы Орк, то вместо этого крепость 2.",
            FortitudeChange = -2, ImagePath = "card_12.jpg"
        },
        new()
        {
            Name = "Пьём по кругу!",
            Description = "Пьянка: раскрывается выпивка, и каждый игрок сразу получает эффект этой выпивки.",
            Amount = 2, Event = DrinkEvent.RoundForAll, ImagePath = "card_13.jpg"
        },
        new()
        {
            Name = "Кто больше выпьет!",
            Description = "Пьянка: все игроки раскрывают выпивку из колоды, у кого она самая крепкая, получает по 1 золотому от каждого другого игрока. При ничьей раскрытие повторяют.",
            Amount = 2, Event = DrinkEvent.DrinkingContest, ImagePath = "card_14.jpg"
        },
        new()
        {
            Name = "Вода",
            Description = "Перерыв. Крепость выпивки 0.",
            ImagePath = "card_15.jpg"
        },
        new()
        {
            Name = "Настойка Волшебников",
            Description = "Крепость выпивки 2, стойкость повышается на 2.",
            Alcohol = 2, FortitudeChange = 2, ImagePath = "card_16.jpg"
        },
        new()
        {
            Name = "Святая вода",
            Description = "Повышает стойкость на 2.",
            FortitudeChange = 2, ImagePath = "card_17.jpg"
        },
        new()
        {
            Name = "Взбодрись-ка!",
            Description = "Перерыв. Понижает опьянение на 1.",
            Alcohol = -1, ImagePath = "card_18.jpg"
        },
        new()
        {
            Name = "До дна!",
            Description = "Пьянка: каждый игрок берёт карту выпивки из своей стопки \"Выпей меня!\"",
            Event = DrinkEvent.BottomsUp, ImagePath = "card_19.jpg"
        },
    };
}
