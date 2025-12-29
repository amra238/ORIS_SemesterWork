using Server.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Server.Logic
{
    public static class ScoreCalculator
    {
        public static int Calculate(List<Card> cards)
        {
            int sum = cards.Sum(c => c.Number);
            return cards.Count == 4 ? sum * 2 : sum;
        }
    }
}