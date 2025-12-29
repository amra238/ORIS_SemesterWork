using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Reflection;

namespace YProtocol.Serialization
{

    public static class YPacketConverter
    {
        public static byte[] Serialize(YPacket packet)
        {
            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);

            bw.Write((ushort)packet.Type);

            var props = packet.GetType()
                .GetProperties()
                .Where(p => p.IsDefined(typeof(YFieldAttribute)))
                .OrderBy(p => p.GetCustomAttribute<YFieldAttribute>().Order);

            foreach (var prop in props)
                bw.Write(prop.GetValue(packet)?.ToString() ?? "");

            return SimpleCrypt.Encrypt(ms.ToArray());
        }

        public static YPacket Deserialize(byte[] data)
        {
            data = SimpleCrypt.Decrypt(data);
            using var br = new BinaryReader(new MemoryStream(data));
            var type = (YPacketType)br.ReadUInt16();
            return YPacketTypeManager.Create(type, br);
        }
    }
}