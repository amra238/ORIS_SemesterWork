using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YProtocol.Serialization;

namespace YProtocol.Packets
{
    public class StatePacket : YPacket
    {
        public override YPacketType Type => YPacketType.State;

        [YField(1)] public string Data { get; set; }
    }
}