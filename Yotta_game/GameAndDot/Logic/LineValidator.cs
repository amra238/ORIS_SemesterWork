using Server.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Server.Logic
{
    public static class LineValidator
    {
        public static bool IsValid(List<Card> cards)
        {
            if (cards.Count < 2 || cards.Count > 4)
                return false;

            return Check(cards.Select(c => c.Color)) &&
                   Check(cards.Select(c => c.Shape)) &&
                   Check(cards.Select(c => c.Number));
        }

        private static bool Check<T>(IEnumerable<T> values)
        {
            int distinct = values.Distinct().Count();
            return distinct == 1 || distinct == values.Count();
        }
    }
}