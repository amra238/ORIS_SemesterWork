using System;
using System.Collections.Generic;

namespace Server.Models
{
    public class Deck
    {
        private readonly List<string> cards = new();
        private readonly Random rng = new();

        public int Count => cards.Count;

        public Deck()
        {
            string[] colors = { "Yellow", "Red", "Blue", "Green" };
            string[] shapes = { "Circle", "Triangle", "Square", "Cross" };
            int[] numbers = { 1, 2, 3, 4 };

            foreach (var color in colors)
            foreach (var shape in shapes)
            foreach (var number in numbers)
                cards.Add($"{color}-{shape}-{number}");

            cards.Add("Joker-1");
            cards.Add("Joker-2");

            Shuffle();
        }

        private void Shuffle()
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (cards[i], cards[j]) = (cards[j], cards[i]);
            }
        }

        public string? DrawRaw()
        {
            if (cards.Count == 0) return null;
            var c = cards[^1];
            cards.RemoveAt(cards.Count - 1);
            return c;
        }

        public void Push(string card)
        {
            cards.Add(card);      
            Shuffle();
        }
    }
}