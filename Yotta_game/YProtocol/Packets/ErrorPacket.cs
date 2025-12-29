using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YProtocol.Serialization;

namespace YProtocol.Packets
{
    public class ErrorPacket : YPacket
    {
        public override YPacketType Type => YPacketType.Error;

        [YField(1)] public string Message { get; set; }
    }
}