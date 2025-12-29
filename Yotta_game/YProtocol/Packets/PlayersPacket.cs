using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YProtocol.Serialization;

namespace YProtocol.Packets
{
    public class PlayersPacket : YPacket
    {
        public override YPacketType Type => YPacketType.Players;

        [YField(1)] public string Players { get; set; }
    }
}