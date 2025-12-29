using Server.Models;
using System.Net.Sockets;
using YProtocol;
using YProtocol.Packets;
using YProtocol.Serialization;

namespace Server
{
    internal class ClientSession
    {
        private readonly TcpClient client;
        private readonly NetworkStream stream;
        private readonly GameServer server;

        public Player? Player { get; private set; }

        // Сохранить необработанные карты, как они приходят из колоды/ руки, так невыбранный джокер остается "Joker-1"
        public List<string> HandRaw { get; } = new();

        public ClientSession(TcpClient client, GameServer server)
        {
            this.client = client;
            this.server = server;
            stream = client.GetStream();
        }

        public async Task RunAsync()
        {
            try
            {
                while (true)
                {
                    byte[] sizeBuf = new byte[4];
                    int read = await stream.ReadAsync(sizeBuf, 0, 4);
                    if (read == 0) break;

                    int size = BitConverter.ToInt32(sizeBuf, 0);
                    byte[] data = new byte[size];

                    int offset = 0;
                    while (offset < size)
                    {
                        int r = await stream.ReadAsync(data, offset, size - offset);
                        if (r == 0) break;
                        offset += r;
                    }

                    var packet = YPacketConverter.Deserialize(data);
                    Console.WriteLine($"Получен пакет: {packet.GetType().Name}");
                    Handle(packet);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Client disconnected: {ex.Message}");
            }
            finally
            {
                client.Close();
                server.Remove(this);
            }
        }

        private void Handle(YPacket packet)
        {
            switch (packet)
            {
                case JoinPacket join:
                    HandleJoin(join);
                    break;
                case MovePacket move:
                    HandleMove(move);
                    break;
            }
        }

        private void HandleJoin(JoinPacket packet)
        {
            if (Player != null) return;

            Player = new Player(packet.Nickname, packet.Email);
            server.BroadcastPlayers();

            // Отправляем "ожидание" этому игроку
            Send(new StatePacket { Data = "PHASE=Waiting" });
        }

        private void HandleMove(MovePacket packet)
        {
            var cmd = packet.Cards ?? "";
            if (cmd.Equals("START", StringComparison.OrdinalIgnoreCase))
            {
                if (server.Clients.FirstOrDefault() != this)
                {
                    Send(new ErrorPacket { Message = "Начать игру может только хост (первый подключившийся)." });
                    return;
                }

                server.StartGame();
                return;
            }

            server.HandleMove(this, cmd);
        }

        public void Send(YPacket packet)
        {
            try
            {
                byte[] data = YPacketConverter.Serialize(packet);
                Console.WriteLine($"Отправка пакета: {packet.GetType().Name}");
                stream.Write(BitConverter.GetBytes(data.Length));
                stream.Write(data);
            }
            catch (Exception ex)
            {
                Console.WriteLine($" Ошибка при отправке пакета: {ex.Message}");
            }
        }

        public bool HandContains(string placedRaw)
        {
            placedRaw = (placedRaw ?? "").Trim();
            if (placedRaw.StartsWith("Joker-", StringComparison.OrdinalIgnoreCase))
            {
                var id = placedRaw.Split('>', 2)[0];
                return HandRaw.Any(h => h.Equals(id, StringComparison.OrdinalIgnoreCase));
            }

            return HandRaw.Any(h => h.Equals(placedRaw, StringComparison.OrdinalIgnoreCase));
        }

        public bool RemoveFromHand(string placedRaw)
        {
            placedRaw = (placedRaw ?? "").Trim();
            if (placedRaw.StartsWith("Joker-", StringComparison.OrdinalIgnoreCase))
            {
                var id = placedRaw.Split('>', 2)[0];
                var idx = HandRaw.FindIndex(h => h.Equals(id, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0) { HandRaw.RemoveAt(idx); return true; }
                return false;
            }

            var idx2 = HandRaw.FindIndex(h => h.Equals(placedRaw, StringComparison.OrdinalIgnoreCase));
            if (idx2 >= 0) { HandRaw.RemoveAt(idx2); return true; }
            return false;
        }
    }
}