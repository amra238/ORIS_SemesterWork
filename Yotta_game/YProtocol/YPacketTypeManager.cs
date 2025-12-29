using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YProtocol.Packets;

namespace YProtocol
{
    public static class YPacketTypeManager
    {
        private static readonly Dictionary<YPacketType, Func<BinaryReader, YPacket>> map = new();

        static YPacketTypeManager()
        {
            map[YPacketType.Join] = r => new JoinPacket
            {
                Nickname = r.ReadString(),
                Email = r.ReadString()
            };

            map[YPacketType.Move] = r => new MovePacket
            {
                Cards = r.ReadString()
            };

            map[YPacketType.State] = r => new StatePacket
            {
                Data = r.ReadString()
            };

            map[YPacketType.Players] = r => new PlayersPacket
            {
                Players = r.ReadString()
            };

            map[YPacketType.Win] = r => new WinPacket
            {
                Winner = r.ReadString()
            };

            map[YPacketType.Error] = r => new ErrorPacket
            {
                Message = r.ReadString()
            };
        }

        public static YPacket Create(YPacketType type, BinaryReader reader)
            => map[type](reader);
    }
}