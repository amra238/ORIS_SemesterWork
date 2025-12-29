using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Server.Models
{
    public class Player
    {
        public string Nickname { get; }
        public string Email { get; }
        public int Score { get; set; }

        public Player(string nickname, string email)
        {
            Nickname = nickname;
            Email = email;
            Score = 0;
        }
    }
}