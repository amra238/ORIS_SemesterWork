using Server.Models;
using YProtocol;
using YProtocol.Packets;

using System.Net;
using System.Net.Sockets;

namespace Server
{
    internal enum GamePhase { Waiting, Running, Finished }

    internal class GameServer
    {
        private const int BOARD_SIZE = 40;
        private const int CENTER = BOARD_SIZE / 2;

        private readonly TcpListener listener;
        public readonly List<ClientSession> Clients = new();

        private readonly Dictionary<(int r, int c), Card> board = new();
        private Deck? deck;

        private int currentTurn = 0;
        private GamePhase phase = GamePhase.Waiting;

        public GameServer(int port)
        {
            listener = new TcpListener(IPAddress.Any, port);
        }

        public async Task StartAsync()
        {
            listener.Start();
            Console.WriteLine("Yotta Server started");
            while (true)
            {
                var tcp = await listener.AcceptTcpClientAsync();
                var session = new ClientSession(tcp, this);

                lock (Clients)
                {
                    if (phase != GamePhase.Waiting || Clients.Count >= 4)
                    {
                        session.Send(new ErrorPacket { Message = "Игра уже началась или комната заполнена (макс 4 игрока)." });
                        tcp.Close();
                        continue;
                    }

                    Clients.Add(session);
                }

                _ = session.RunAsync();
            }
        }

        public void Broadcast(YPacket packet)
        {
            lock (Clients)
            {
                foreach (var c in Clients.ToList())
                {
                    Console.WriteLine($"Рассылаем пакет {packet.GetType().Name} клиенту {c.Player?.Nickname}");
                    c.Send(packet);
                }
            }
        }

        public void Remove(ClientSession session)
        {
            lock (Clients)
            {
                Clients.Remove(session);
            }
            BroadcastPlayers();
        }

        public void BroadcastPlayers()
        {
            var names = string.Join(",", Clients.Where(c => c.Player != null).Select(c => c.Player!.Nickname));
            Broadcast(new PlayersPacket { Players = names });
        }
            
        public bool CanStart(out string error)
        {
            error = "";
            if (phase != GamePhase.Waiting) { error = "Игра уже запущена."; return false; }
            if (Clients.Count < 2) { error = "Нужно минимум 2 игрока."; return false; }
            if (Clients.Any(c => c.Player == null)) { error = "Не все игроки присоединились (Join)."; return false; }
            return true;
        }

        public void StartGame()
        {
            if (!CanStart(out var err))
            {
                Broadcast(new ErrorPacket { Message = err });
                Console.WriteLine($"Не удалось запустить игру: {err}");
                return;
            }
                
            deck = new Deck();
            board.Clear();
            phase = GamePhase.Running;

            Console.WriteLine("Игра началась.");

            // стартовая карта по центру
            var startRaw = deck.DrawRaw();
            if (startRaw == null) throw new InvalidOperationException("Колода пуста.");
            var startCard = Card.Parse(startRaw);
            if (startCard.IsJoker)
            {
                // на старте не должен быть джокер
                var next = deck.DrawRaw() ?? "Red-Circle-1";
                startCard = Card.Parse(next);
            }
            board[(CENTER, CENTER)] = startCard;

            // раздать по 4 карты
            foreach (var c in Clients)
            {
                c.HandRaw.Clear();
                for (int i = 0; i < 4; i++)
                {
                    var raw = deck.DrawRaw();
                    if (raw != null) c.HandRaw.Add(raw);
                }
                c.Player!.Score = 0;
            }

            currentTurn = 0;
            SendStateToAll();
        }

        public ClientSession? CurrentPlayer
        {
            get
            {
                lock (Clients)
                {
                    if (Clients.Count == 0) return null;
                    return Clients[currentTurn % Clients.Count];
                }
            }
        }

        public void AdvanceTurn()
        {
            lock (Clients)
            {
                if (Clients.Count == 0) return;
                currentTurn = (currentTurn + 1) % Clients.Count;
            }
        }

        public void SendStateToAll()
        {
            lock (Clients)
            {
                foreach (var c in Clients)
                    SendStateTo(c);
            }
        }

        private void SendStateTo(ClientSession session)
        {
            var turnName = CurrentPlayer?.Player?.Nickname ?? "";
            var scores = string.Join("|", Clients.Where(c => c.Player != null).Select(c => $"{c.Player!.Nickname}:{c.Player!.Score}"));
            var boardStr = string.Join(";", board.Select(kv => $"{kv.Key.r},{kv.Key.c},{kv.Value}"));
            var handStr = string.Join(",", session.HandRaw);

            var lines = new List<string>
            {
                $"PHASE={phase}",
                $"TURN={turnName}",
                $"SCORES={scores}",
                $"DECK={(deck?.Count ?? 0)}",
                $"BOARD={boardStr}",
                $"HAND={handStr}"
            };

            session.Send(new StatePacket { Data = string.Join("\n", lines) });
        }

        public void HandleMove(ClientSession session, string rawCommand)
        {
            try
            {
                // Логирование
                Console.WriteLine($"Фаза игры: {phase}, Игрок: {session.Player?.Nickname}");

                if (phase != GamePhase.Running)
                {
                    session.Send(new ErrorPacket { Message = "Игра ещё не началась. Нажмите 'Начать' у хоста." });
                    return;
                }

                if (CurrentPlayer != session)
                {
                    session.Send(new ErrorPacket { Message = "Сейчас ход другого игрока." });
                    return;
                }

                if (deck == null)
                {
                    session.Send(new ErrorPacket { Message = "Колода не инициализирована." });
                    return;
                }

                rawCommand = (rawCommand ?? "").Trim();

                // Обработка команды сброса карт
                if (rawCommand.StartsWith("DISCARD|", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine($"Игрок {session.Player?.Nickname} сбросил карты: {rawCommand.Substring("DISCARD|".Length)}");

                    var list = rawCommand.Substring("DISCARD|".Length).Trim();
                    var toDiscard = list.Length == 0 ? new List<string>() : list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

                    if (toDiscard.Count < 1 || toDiscard.Count > 4)
                    {
                        session.Send(new ErrorPacket { Message = "Можно сбросить от 1 до 4 карт." });
                        return;
                    }

                    foreach (var c in toDiscard)
                    {
                        if (!session.RemoveFromHand(c))
                        {
                            session.Send(new ErrorPacket { Message = $"В руке нет карты: {c}" });
                            return;
                        }
                    }
                    
                    Console.WriteLine("Произошел сброс карт.");

                    // Добавляем сброшенные карты в колоду с помощью метода Push
                    foreach (var card in toDiscard)
                    {
                        deck.Push(card);
                    }

                    // Добираем карты, но не уменьшаем количество карт в колоде
                    while (session.HandRaw.Count < 4)
                    {
                        var d = deck.DrawRaw();
                        if (d == null) break;
                        session.HandRaw.Add(d);
                    }

                    AdvanceTurn();
                    SendStateToAll();
                    return;
                }

                // Обработка PLAY
                if (rawCommand.StartsWith("PLAY|", StringComparison.OrdinalIgnoreCase))
                {
                    var payload = rawCommand.Substring("PLAY|".Length).Trim();
                    var parts = payload.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                    if (parts.Length < 1 || parts.Length > 4)
                    {
                        session.Send(new ErrorPacket { Message = "За ход можно выложить от 1 до 4 карт." });
                        return;
                    }

                    var placements = new List<(int r, int c, string raw, Card card)>();
                    foreach (var p in parts)
                    {
                        var seg = p.Split(',', 3, StringSplitOptions.TrimEntries);
                        if (seg.Length != 3 || !int.TryParse(seg[0], out var r) || !int.TryParse(seg[1], out var c))
                        {
                            session.Send(new ErrorPacket { Message = $"Неверный формат хода: {p}" });
                            return;
                        }

                        if (r < 0 || r >= BOARD_SIZE || c < 0 || c >= BOARD_SIZE)
                        {
                            session.Send(new ErrorPacket { Message = "Координаты вне поля." });
                            return;
                        }

                        var cardRaw = seg[2];
                        Card card;
                        try
                        {
                            card = Card.Parse(cardRaw);
                        }
                        catch (Exception ex)
                        {
                            session.Send(new ErrorPacket { Message = $"Неверная карта '{cardRaw}': {ex.Message}" });
                            return;
                        }

                        if (card.IsJoker && !card.IsResolvedJoker)
                        {
                            session.Send(new ErrorPacket { Message = "Джокер нужно выкладывать как 'Joker-1>Color-Shape-Num'." });
                            return;
                        }

                        placements.Add((r, c, cardRaw, card));
                    }

                    // Проверка наличия карт в руке
                    foreach (var pl in placements)
                    {
                        if (!session.HandContains(pl.raw))
                        {
                            session.Send(new ErrorPacket { Message = $"В руке нет карты: {pl.raw}" });
                            return;
                        }
                    }

                    // Проверка уникальности позиций
                    if (placements.Select(x => (x.r, x.c)).Distinct().Count() != placements.Count)
                    {
                        session.Send(new ErrorPacket { Message = "Нельзя класть две карты в одну клетку." });
                        return;
                    }

                    // Проверка пустоты клеток
                    foreach (var pl in placements)
                    {
                        if (board.ContainsKey((pl.r, pl.c)))
                        {
                            session.Send(new ErrorPacket { Message = "Клетка уже занята." });
                            return;
                        }
                    }

                    // Проверка, что карты лежат в одной линии
                    bool sameRow = placements.All(p => p.r == placements[0].r);
                    bool sameCol = placements.All(p => p.c == placements[0].c);
                    if (!sameRow && !sameCol)
                    {
                        session.Send(new ErrorPacket { Message = "Карты за ход должны лежать в одной линии (строка или столбец)." });
                        return;
                    }

                    // Проверка на отсутствие дыр в линии
                    if (sameRow)
                    {
                        int r = placements[0].r;
                        int minC = placements.Min(p => p.c);
                        int maxC = placements.Max(p => p.c);
                        for (int c = minC; c <= maxC; c++)
                        {
                            bool filled = board.ContainsKey((r, c)) || placements.Any(p => p.c == c);
                            if (!filled)
                            {
                                session.Send(new ErrorPacket { Message = "В линии не должно быть дыр между картами." });
                                return;
                            }
                        }
                    }
                    else
                    {
                        int c = placements[0].c;
                        int minR = placements.Min(p => p.r);
                        int maxR = placements.Max(p => p.r);
                        for (int r = minR; r <= maxR; r++)
                        {
                            bool filled = board.ContainsKey((r, c)) || placements.Any(p => p.r == r);
                            if (!filled)
                            {
                                session.Send(new ErrorPacket { Message = "В линии не должно быть дыр между картами." });
                                return;
                            }
                        }
                    }

                    // Проверка на примыкание
                    bool touches = placements.Any(p => Neighbors4(p.r, p.c).Any(n => board.ContainsKey(n)));
                    if (!touches)
                    {
                        session.Send(new ErrorPacket { Message = "Карты должны примыкать стороной к уже лежащим на столе." });
                        return;
                    }

                    // Применяем изменения к временной доске для проверки
                    var temp = new Dictionary<(int r, int c), Card>(board);
                    foreach (var pl in placements)
                        temp[(pl.r, pl.c)] = pl.card;

                    // Проверяем линии и вычисляем очки
                    var scoringLines = new Dictionary<string, List<Card>>();
                    foreach (var pl in placements)
                    {
                        var rowLine = GetLine(temp, pl.r, pl.c, 0, 1);
                        if (rowLine.Count > 4) { session.Send(new ErrorPacket { Message = "Линия не может быть длиннее 4." }); return; }
                        if (rowLine.Count >= 2 && !IsLineValid(rowLine)) { session.Send(new ErrorPacket { Message = "Неверная линия по правилам." }); return; }

                        var colLine = GetLine(temp, pl.r, pl.c, 1, 0);
                        if (colLine.Count > 4) { session.Send(new ErrorPacket { Message = "Линия не может быть длиннее 4." }); return; }
                        if (colLine.Count >= 2 && !IsLineValid(colLine)) { session.Send(new ErrorPacket { Message = "Неверная линия по правилам." }); return; }

                        AddLine(scoringLines, temp, pl.r, pl.c, 0, 1);
                        AddLine(scoringLines, temp, pl.r, pl.c, 1, 0);
                    }

                    // Убираем 1-длинные линии из подсчета
                    foreach (var key in scoringLines.Keys.ToList())
                    {
                        if (scoringLines[key].Count < 2)
                            scoringLines.Remove(key);
                    }

                    int baseScore = scoringLines.Values.Sum(line => line.Sum(c => c.ScoreValue));
                    int chains = scoringLines.Values.Count(line => line.Count == 4);

                    int multiplier = 1;
                    for (int i = 0; i < chains; i++) multiplier *= 2;
                    if (placements.Count == 4) multiplier *= 2;

                    // Удаляем карты из руки игрока
                    foreach (var pl in placements)
                        session.RemoveFromHand(pl.raw);

                    // Размещаем карты на доске
                    foreach (var pl in placements)
                        board[(pl.r, pl.c)] = pl.card;

                    // Добираем карты до 4 в руке
                    while (session.HandRaw.Count < 4)
                    {
                        var d = deck.DrawRaw();
                        if (d == null) break;
                        session.HandRaw.Add(d);
                    }

                    bool endBonus = deck.Count == 0 && session.HandRaw.Count == 0;
                    if (endBonus) multiplier *= 2;

                    session.Player!.Score += baseScore * multiplier;

                    // Условие окончания игры
                    if (deck.Count == 0 && Clients.Any(c => c.HandRaw.Count == 0))
                    {
                        phase = GamePhase.Finished;
                        var winner = Clients.OrderByDescending(c => c.Player!.Score).First().Player!.Nickname;
                        Broadcast(new WinPacket { Winner = winner });
                        SendStateToAll();
                        return;
                    }

                    AdvanceTurn();
                    SendStateToAll();
                    return;
                }

                session.Send(new ErrorPacket { Message = "Неизвестная команда. Используй PLAY|... или DISCARD|..." });
            }
            catch (Exception ex)
            {
                // Логирование ошибок
                Console.WriteLine($"Ошибка в HandleMove: {ex.Message}");
            }
        }


        private static IEnumerable<(int r, int c)> Neighbors4(int r, int c)
        {
            yield return (r - 1, c);
            yield return (r + 1, c);
            yield return (r, c - 1);
            yield return (r, c + 1);
        }

        private static List<Card> GetLine(Dictionary<(int r, int c), Card> b, int r, int c, int dr, int dc)
        {
            int sr = r, sc = c;
            while (b.ContainsKey((sr - dr, sc - dc))) { sr -= dr; sc -= dc; }

            var line = new List<Card>();
            while (b.TryGetValue((sr, sc), out var card))
            {
                line.Add(card);
                sr += dr; sc += dc;
            }
            return line;
        }

        private static void AddLine(Dictionary<string, List<Card>> store, Dictionary<(int r, int c), Card> b, int r, int c, int dr, int dc)
        {
            int sr = r, sc = c;
            while (b.ContainsKey((sr - dr, sc - dc))) { sr -= dr; sc -= dc; }
            int er = r, ec = c;
            while (b.ContainsKey((er + dr, ec + dc))) { er += dr; ec += dc; }

            var key = $"{dr},{dc}:{sr},{sc}-{er},{ec}";
            if (!store.ContainsKey(key))
                store[key] = GetLine(b, r, c, dr, dc);
        }

        private static bool IsLineValid(List<Card> cards)
        {
            if (cards.Count < 2 || cards.Count > 4) return false;

            bool okColor = Check(cards.Select(x => x.Color));
            bool okShape = Check(cards.Select(x => x.Shape));
            bool okNum = Check(cards.Select(x => x.Number));
            return okColor && okShape && okNum;
        }

        private static bool Check<T>(IEnumerable<T> values)
        {
            var list = values.ToList();
            int distinct = list.Distinct().Count();
            return distinct == 1 || distinct == list.Count;
        }
    }
}