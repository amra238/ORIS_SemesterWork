using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YProtocol.Serialization;

namespace YProtocol.Packets
{
    public class WinPacket : YPacket
    {
        public override YPacketType Type => YPacketType.Win;

        [YField(1)] public string Winner { get; set; }
    }
}