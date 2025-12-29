using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace YProtocol
{
    public abstract class YPacket
    {
        public abstract YPacketType Type { get; }
    }
}