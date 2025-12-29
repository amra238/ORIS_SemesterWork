using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YProtocol.Serialization;

namespace YProtocol.Packets
{
    public class MovePacket : YPacket
    {
        public override YPacketType Type => YPacketType.Move;

        [YField(1)] public string Cards { get; set; }
    }
}