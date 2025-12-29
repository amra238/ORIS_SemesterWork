using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YProtocol.Serialization;

namespace YProtocol.Packets
{
    public class JoinPacket : YPacket
    {
        public override YPacketType Type => YPacketType.Join;

        [YField(1)] public string Nickname { get; set; }
        [YField(2)] public string Email { get; set; }
    }
}