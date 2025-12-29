using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using YProtocol;
using YProtocol.Serialization;

namespace Client.Network
{
    public class GameClient
    {
        TcpClient client;
        NetworkStream stream;
        public event Action<YPacket> PacketReceived;

        public async Task ConnectAsync(string host, int port)
        {
            client = new TcpClient();
            await client.ConnectAsync(host, port);
            stream = client.GetStream();
            _ = Task.Run(ReadLoop);
        }

        async Task ReadLoop()
        {
            while (true)
            {
                byte[] sizeBuf = new byte[4];
                await stream.ReadAsync(sizeBuf);
                int size = BitConverter.ToInt32(sizeBuf);
                byte[] data = new byte[size];
                await stream.ReadAsync(data);
                PacketReceived?.Invoke(YPacketConverter.Deserialize(data));
            }
        }

        public void Send(YPacket packet)
        {
            byte[] data = YPacketConverter.Serialize(packet);
            stream.Write(BitConverter.GetBytes(data.Length));
            stream.Write(data);
        }
    }
}