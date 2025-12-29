using System;
using System.Globalization;

namespace Server.Models
{
    public enum CardColor { Red, Green, Blue, Yellow }
    public enum CardShape { Circle, Triangle, Square, Cross }
    public class Card
    {
        public bool IsJoker { get; private set; }
        public int JokerId { get; private set; } // 1..2, 0

        public CardColor Color { get; private set; }
        public CardShape Shape { get; private set; }
        public int Number { get; private set; }
        public Card? Effective { get; private set; }

        public bool IsResolvedJoker => IsJoker && Effective != null;

        public int ScoreValue => IsJoker ? 0 : Number;

        private Card() { }

        public static Card Regular(CardColor color, CardShape shape, int number)
        {
            return new Card
            {
                IsJoker = false,
                JokerId = 0,
                Color = color,
                Shape = shape,
                Number = number,
                Effective = null
            };
        }

        public static Card JokerInHand(int jokerId)
        {
            return new Card
            {
                IsJoker = true,
                JokerId = jokerId,
                Color = CardColor.Red,
                Shape = CardShape.Circle,
                Number = 1,
                Effective = null
            };
        }

        public static Card JokerResolved(int jokerId, Card effective)
        {
            return new Card
            {
                IsJoker = true,
                JokerId = jokerId,
                Effective = effective,
                Color = effective.Color,
                Shape = effective.Shape,
                Number = effective.Number
            };
        }

        public override string ToString()
        {
            if (!IsJoker)
                return $"{Color}-{Shape}-{Number}";

            if (Effective == null)
                return $"Joker-{JokerId}";

            return $"Joker-{JokerId}>{Effective}";
        }

        public static Card Parse(string raw)
        {
            raw = raw.Trim();

            if (raw.StartsWith("Joker-", StringComparison.OrdinalIgnoreCase))
            {
                // "Joker-1" ? "Joker-1 => Red-Circle-2"
                var parts = raw.Split('>', 2, StringSplitOptions.TrimEntries);

                var idPart = parts[0].Split('-', 2, StringSplitOptions.TrimEntries);
                if (idPart.Length != 2 || !int.TryParse(idPart[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var jid))
                    throw new FormatException($"Invalid joker: {raw}");

                if (parts.Length == 1)
                    return JokerInHand(jid);

                var eff = ParseRegular(parts[1]);
                return JokerResolved(jid, eff);
            }

            return ParseRegular(raw);
        }

        private static Card ParseRegular(string raw)
        {
            var p = raw.Split('-', StringSplitOptions.TrimEntries);
            if (p.Length != 3)
                throw new FormatException($"Invalid card: {raw}");

            return Regular(
                Enum.Parse<CardColor>(p[0], ignoreCase: true),
                Enum.Parse<CardShape>(p[1], ignoreCase: true),
                int.Parse(p[2], CultureInfo.InvariantCulture)
            );
        }
    }
}