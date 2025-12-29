using System;
using System.Collections.Generic;
using System.Linq;

namespace Client.UI
{
    public class Deck
    {
        private List<string> cards;
        private Random rng = new Random();

        public Deck()
        {
            cards = new List<string>();

            string[] colors = { "Yellow", "Red", "Blue", "Green" };
            string[] shapes = { "Square", "Circle", "Cross", "Triangle" };
            int[] numbers = { 1, 2, 3, 4 };

            // Создаём карты
            foreach (var color in colors)
            {
                foreach (var shape in shapes)
                {
                    foreach (var number in numbers)
                    {
                        cards.Add($"{color}-{shape}-{number}");
                    }
                }
            }

            // Добавляем 2 джокера
            cards.Add("Joker-1");
            cards.Add("Joker-2");
        }

        public int Count => cards.Count;

        // Раздать n случайных карт
        public List<string> Deal(int n)
        {
            if (n > cards.Count)
                throw new InvalidOperationException("Недостаточно карт в колоде");

            var hand = new List<string>();
            for (int i = 0; i < n; i++)
            {
                int index = rng.Next(cards.Count);
                hand.Add(cards[index]);
                cards.RemoveAt(index);
            }
            return hand;
        }

        // Вернуть все карты обратно
        public void Reset()
        {
            cards.Clear();

            string[] colors = { "Yellow", "Red", "Blue", "Green" };
            string[] shapes = { "Square", "Circle", "Cross", "Triangle" };
            int[] numbers = { 1, 2, 3, 4 };

            foreach (var color in colors)
            {
                foreach (var shape in shapes)
                {
                    foreach (var number in numbers)
                    {
                        cards.Add($"{color}-{shape}-{number}");
                    }
                }
            }

            cards.Add("Joker-1");
            cards.Add("Joker-2");
        }
    }
}