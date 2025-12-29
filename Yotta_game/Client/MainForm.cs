using Client.Network;
using Client.UI;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using YProtocol;
using YProtocol.Packets;
using Timer = System.Windows.Forms.Timer;

namespace Client
{
    public partial class MainForm : Form
    {
        private readonly GameClient client = new();

        private const int BoardSize = 30;
        private const int CellSize = 84; 
        private const int Center = BoardSize / 2;

        private string myNick = "";
        private bool isConnected = false;
        private string currentTurn = "";
        private string phase = "Waiting";

        private readonly Dictionary<(int r, int c), string> board = new();
        private readonly Dictionary<(int r, int c), string> pending = new();

        // подсветка доступных клеток под текущую перетаскиваемую карту
        private readonly Dictionary<(int r, int c), bool> highlight = new(); // true=можно (зелёный), false=нельзя (красный)
        private string? draggingCardRaw; // карта, которую сейчас тянут
        private ToolTip toolTip = new ToolTip();

        private readonly HashSet<string> discardSelection = new(StringComparer.OrdinalIgnoreCase);

        // Анимация отмены
        private readonly List<FlyAnim> flyAnims = new();
        private Timer? flyTimer;

        public MainForm()
        {
            InitializeComponent();

            pnlTable.AllowDrop = true;
            pnlTable.AutoScroll = true;
            pnlTable.DragEnter += (s, e) => e.Effect = DragDropEffects.Move;
            pnlTable.DragDrop += PnlTable_DragDrop;
            pnlTable.DragOver += PnlTable_DragOver;
            pnlTable.DragLeave += (s, e) => { ClearHighlights(); };
            pnlTable.Paint += PnlTable_Paint;

            btnConnect.Click += btnConnect_Click;

            client.PacketReceived += p => BeginInvoke(new Action(() => HandlePacket(p)));

            RenderEmptyBoard();
            UpdateButtons();
        }

        private void PnlTable_MouseMove(object sender, MouseEventArgs e)
        {
            foreach (Control ctrl in pnlTable.Controls)
            {
                if (ctrl is CardControl cardControl && cardControl.CardData.StartsWith("Joker"))
                {
                    var jokerData = cardControl.CardData;

                    // Проверка на джокер
                    if (jokerData.Contains(">"))
                    {
                        var parts = jokerData.Split('>', StringSplitOptions.RemoveEmptyEntries);
                        var effectiveCard = parts[1]; // Карта джокера с разрешенными характеристиками
                        toolTip.SetToolTip(cardControl, $"Джокер: {effectiveCard}"); // Показать характеристику джокера
                    }
                    else
                    {
                        toolTip.SetToolTip(cardControl, "Джокер: не разрешен");
                    }
                }
            }
        }

        private void btnMove_Click(object sender, EventArgs e)
        {
            if (!IsMyTurn) return;
            if (pending.Count == 0)
            {
                MessageBox.Show("Сначала выложи 1-4 карты на стол (перетащи из руки).");
                return;
            }

            // Require single row/col locally (helps Удобство; сервер is source of truth)
            var coords = pending.Keys.ToList();
            bool sameRow = coords.All(x => x.r == coords[0].r);
            bool sameCol = coords.All(x => x.c == coords[0].c);
            if (!sameRow && !sameCol)
            {
                MessageBox.Show("За ход карты должны быть в одной линии (строка или столбец).");
                return;
            }

            var parts = pending.Select(kv => $"{kv.Key.r},{kv.Key.c},{kv.Value}");
            var cmd = "PLAY|" + string.Join(";", parts);

            client.Send(new MovePacket { Cards = cmd });

            // Сразу очищаем pending, а сервер потом пришлёт актуальное состояние
            pending.Clear();
            RedrawTable();
            UpdateButtons();
        }

        private void btnDiscard_Click(object sender, EventArgs e)
        {
            if (!IsMyTurn) return;

            if (pending.Count > 0)
            {
                MessageBox.Show("Нельзя сбрасывать карты, пока выложены карты на стол. Подтвердите ход или отмените его.");
                return;
            }

            
            var handCards = pnlHand.Controls
                .OfType<CardControl>()
                .ToList();

            if (handCards.Count == 0)
            {
                MessageBox.Show("В руке нет карт для сброса.");
                return;
            }

            using var dlg = new DialogDiscard(handCards);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var selected = dlg.SelectedCards.ToList();
            if (selected.Count is < 1 or > 4)
            {
                MessageBox.Show("Нужно выбрать от 1 до 4 карт.");
                return;
            }

            client.Send(new MovePacket { Cards = "DISCARD|" + string.Join(",", selected) });

            discardSelection.Clear();
        }

        private void btnCancelTurn_Click(object sender, EventArgs e)
        {
            if (!IsMyTurn) return;
            if (pending.Count == 0) return;

            // Снимок pending-карт (анимируем возврат и вернём в руку)
            var items = pending.Select(kv => (pos: kv.Key, raw: kv.Value)).ToList();
            pending.Clear();

            // Перерисовываем стол без pending
            ClearHighlights();
            RedrawTable();

            StartFlyBackAnimation(items);
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            client.Send(new MovePacket { Cards = "START" });
        }

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            if (isConnected) return;

            myNick = (txtNick.Text ?? "").Trim();
            var email = (txtEmail.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(myNick))
            {
                MessageBox.Show("Введите ник.");
                return;
            }

            lblStatus.Text = "Подключение...";
            await client.ConnectAsync("127.0.0.1", 5000);
            isConnected = true;
            btnConnect.Enabled = false;
            txtNick.Enabled = false;
            txtEmail.Enabled = false;

            client.Send(new JoinPacket { Nickname = myNick, Email = email });
            lblStatus.Text = "Подключено. Ожидание старта...";
        }

        private void HandlePacket(YPacket packet)
        {
            switch (packet)
            {
                case PlayersPacket pp:
                    RenderPlayers(pp.Players);
                    break;
                case StatePacket st:
                    ApplyState(st.Data);
                    break;
                case ErrorPacket er:
                    MessageBox.Show(er.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    break;
                case WinPacket win:
                    MessageBox.Show($"Победитель: {win.Winner}", "Игра завершена");
                    break;
            }
        }

        private void RenderPlayers(string playersCsv)
        {
            pnlPlayers.Controls.Clear();
            foreach (var name in (playersCsv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                pnlPlayers.Controls.Add(new Label { Text = name, AutoSize = true, Padding = new Padding(4) });
            }
        }

        private void ApplyState(string data)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in (data ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var idx = line.IndexOf('=');
                if (idx <= 0) continue;
                dict[line.Substring(0, idx).Trim()] = line.Substring(idx + 1).Trim();
            }

            if (dict.TryGetValue("PHASE", out var ph)) phase = ph;
            if (dict.TryGetValue("TURN", out var t)) currentTurn = t;

            if (dict.TryGetValue("SCORES", out var scores))
                RenderScores(scores);

            if (dict.TryGetValue("HAND", out var hand))
                RenderHand(hand);

            if (dict.TryGetValue("BOARD", out var b))
                RenderBoard(b);

            // Счётчик колоды
            if (dict.TryGetValue("DECK", out var deckLeft))
                lblDeck.Text = $"Колода: {deckLeft}";

            lblStatus.Text = $"Фаза: {phase} | Ход: {currentTurn}";
            UpdateButtons();
        }

        private void RenderScores(string scores)
        {
            var dt = new DataTable();
            dt.Columns.Add("Player");
            dt.Columns.Add("Score");

            foreach (var p in (scores ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var parts = p.Split(':', 2);
                if (parts.Length != 2) continue;
                dt.Rows.Add(parts[0], parts[1]);
            }

            dgvScores.DataSource = dt;
        }

        private void RenderHand(string handCsv)
        {
            discardSelection.Clear();
            pnlHand.Controls.Clear();

            var cards = (handCsv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var raw in cards)
            {
                var cc = new CardControl(raw);

                cc.DoubleClick += (s, e) => ToggleDiscard(raw, cc);
                cc.MouseUp += (s, e) =>
                {
                    if (e.Button == MouseButtons.Right) ToggleDiscard(raw, cc);
                };

                pnlHand.Controls.Add(cc);
            }
        }

        private void ToggleDiscard(string raw, Control cardCtrl)
        {
            if (discardSelection.Contains(raw))
            {
                discardSelection.Remove(raw);
                cardCtrl.BackColor = SystemColors.Control;
            }
            else
            {
                if (discardSelection.Count >= 4) return;
                discardSelection.Add(raw);
                cardCtrl.BackColor = Color.LightGoldenrodYellow;
            }
        }

        private void StartFlyBackAnimation(List<((int r, int c) pos, string raw)> items)
        {
            flyTimer?.Stop();
            flyTimer?.Dispose();
            flyAnims.Clear();

            int cardW = 80;
            int cardH = 80;
            int gap = 6;
            int cols = Math.Max(1, pnlHand.ClientSize.Width / (cardW + gap));
            int startIndex = pnlHand.Controls.Count;

            for (int i = 0; i < items.Count; i++)
            {
                var (pos, raw) = items[i];

                var startInTable = new Point(pos.c * CellSize + pnlTable.AutoScrollPosition.X, pos.r * CellSize + pnlTable.AutoScrollPosition.Y);
                var startScreen = pnlTable.PointToScreen(startInTable);
                var start = this.PointToClient(startScreen);

                int idx = startIndex + i;
                int row = idx / cols;
                int col = idx % cols;
                var endInHand = new Point(col * (cardW + gap) + 4, row * (cardH + gap) + 4);
                var endScreen = pnlHand.PointToScreen(endInHand);
                var end = this.PointToClient(endScreen);

                var pb = new PictureBox
                {
                    Width = cardW,
                    Height = cardH,
                    SizeMode = PictureBoxSizeMode.StretchImage,
                    Left = start.X,
                    Top = start.Y,
                    Image = new CardControl(raw).Image // джокер всё равно отрисуется джокером
                };

                pb.BringToFront();
                Controls.Add(pb);
                pb.BringToFront();

                flyAnims.Add(new FlyAnim(pb, start, end, raw));
            }

            flyTimer = new Timer { Interval = 15 };
            flyTimer.Tick += (s, e) => TickFlyAnimation();
            flyTimer.Start();
        }

        private void TickFlyAnimation()
        {
            if (flyAnims.Count == 0)
            {
                flyTimer?.Stop();
                return;
            }

            const float speed = 0.08f;
            for (int i = flyAnims.Count - 1; i >= 0; i--)
            {
                var a = flyAnims[i];
                a.T = Math.Min(1f, a.T + speed);

                float t = EaseOutCubic(a.T);
                int nx = (int)Math.Round(a.Start.X + (a.End.X - a.Start.X) * t);
                int ny = (int)Math.Round(a.Start.Y + (a.End.Y - a.Start.Y) * t);
                a.Box.Left = nx;
                a.Box.Top = ny;

                if (a.T >= 1f)
                {
                    Controls.Remove(a.Box);
                    a.Box.Dispose();
                    flyAnims.RemoveAt(i);

                    // При отмене сбрасываем выбор джокера
                    AddCardToHand(StripJokerResolution(a.Raw));
                }
                else
                {
                    flyAnims[i] = a;
                }
            }

            UpdateButtons();
        }

        private static float EaseOutCubic(float x)
        {
            float inv = 1f - x;
            return 1f - inv * inv * inv;
        }

        private string StripJokerResolution(string raw)
        {
            raw = (raw ?? "").Trim();
            if (raw.StartsWith("Joker-", StringComparison.OrdinalIgnoreCase))
                return raw.Split('>', 2)[0]; // "Joker-1>..." => "Joker-1"
            return raw;
        }

        private void AddCardToHand(string raw)
        {
            raw = StripJokerResolution(raw);

            var cc = new CardControl(raw);
            cc.DoubleClick += (s, e) => ToggleDiscard(raw, cc);
            cc.MouseUp += (s, e) => { if (e.Button == MouseButtons.Right) ToggleDiscard(raw, cc); };
            pnlHand.Controls.Add(cc);
        }

        private sealed class FlyAnim
        {
            public PictureBox Box { get; }
            public Point Start { get; }
            public Point End { get; }
            public string Raw { get; }
            public float T { get; set; }

            public FlyAnim(PictureBox box, Point start, Point end, string raw)
            {
                Box = box;
                Start = start;
                End = end;
                Raw = raw;
                T = 0f;
            }
        }

        private void RenderEmptyBoard()
        {
            board.Clear();
            pending.Clear();
            pnlTable.Controls.Clear();
            pnlTable.AutoScrollMinSize = new Size(BoardSize * CellSize + 20, BoardSize * CellSize + 20);
        }

        private void RenderBoard(string boardStr)
        {
            board.Clear();

            foreach (var item in (boardStr ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var seg = item.Split(',', 3, StringSplitOptions.TrimEntries);
                if (seg.Length != 3) continue;
                if (!int.TryParse(seg[0], out var r)) continue;
                if (!int.TryParse(seg[1], out var c)) continue;
                board[(r, c)] = seg[2];
            }

            RedrawTable();
        }

        private void RedrawTable()
        {
            pnlTable.SuspendLayout();
            pnlTable.Controls.Clear();

            pnlTable.AutoScrollMinSize = new Size(BoardSize * CellSize + 20, BoardSize * CellSize + 20);

            foreach (var kv in board)
                AddCardToTable(kv.Key.r, kv.Key.c, kv.Value, isPending: false);

            foreach (var kv in pending)
                AddCardToTable(kv.Key.r, kv.Key.c, kv.Value, isPending: true);

            pnlTable.ResumeLayout();
        }

        private void AddCardToTable(int r, int c, string raw, bool isPending)
        {
            var cc = new CardControl(raw);

            cc.Left = c * CellSize + pnlTable.AutoScrollPosition.X;
            cc.Top = r * CellSize + pnlTable.AutoScrollPosition.Y;

            if (isPending)
            {
                cc.BorderStyle = BorderStyle.Fixed3D;
                cc.Tag = $"PENDING:{r},{c}";
                cc.Cursor = Cursors.Hand;
            }
            else
            {
                cc.Tag = $"BOARD:{r},{c}";
                cc.Cursor = Cursors.Default;
            }

            pnlTable.Controls.Add(cc);
        }

        private bool IsMyTurn => string.Equals(currentTurn, myNick, StringComparison.OrdinalIgnoreCase)
                                 && phase.Equals("Running", StringComparison.OrdinalIgnoreCase);

        private void UpdateButtons()
        {
            bool myTurn = IsMyTurn;
            bool hasPending = pending.Count > 0;

            btnStart.Enabled = phase.Equals("Waiting", StringComparison.OrdinalIgnoreCase);

            // подтверждать ход можно только если мой ход и есть pending
            btnMove.Enabled = myTurn && hasPending;

            // сброс запрещён, если уже есть pending
            btnDiscard.Enabled = myTurn && !hasPending;

            // отмена доступна только если мой ход и есть pending
            btnCancelTurn.Enabled = myTurn && hasPending;
        }

        private void PnlTable_DragDrop(object sender, DragEventArgs e)
        {
            if (!IsMyTurn) return;

            if (e.Data?.GetData(typeof(CardControl)) is not CardControl cc) return;

            var pt = pnlTable.PointToClient(new Point(e.X, e.Y));
            pt.X -= pnlTable.AutoScrollPosition.X;
            pt.Y -= pnlTable.AutoScrollPosition.Y;

            int c = pt.X / CellSize;
            int r = pt.Y / CellSize;

            if (r < 0 || r >= BoardSize || c < 0 || c >= BoardSize) return;

            (int r, int c)? fromPos = null;
            if (cc.Parent == pnlTable && cc.Tag is string tag && tag.StartsWith("PENDING:", StringComparison.OrdinalIgnoreCase))
            {
                var parts = tag.Substring("PENDING:".Length).Split(',', 2);
                if (parts.Length == 2 && int.TryParse(parts[0], out var fr) && int.TryParse(parts[1], out var fc))
                    fromPos = (fr, fc);
            }

            bool fromHand = cc.Parent == pnlHand;
            if (!fromHand && fromPos == null) return;

            if (board.ContainsKey((r, c))) return;
            if (pending.ContainsKey((r, c)) && (fromPos == null || fromPos.Value != (r, c)))
                return;

            string raw = cc.CardData;

            // Джокер: после выбора клетки открываем выбор характеристик
            if (raw.StartsWith("Joker-", StringComparison.OrdinalIgnoreCase) && !raw.Contains('>'))
            {
                var resolved = ResolveJokerDialog(raw);
                if (resolved == null) return; // Отмена
                raw = resolved; // логически джокер = Joker-1 => Red-Circle-2
            }

            var prospective = new Dictionary<(int r, int c), string>(pending);
            if (fromPos != null)
                prospective.Remove(fromPos.Value);

            prospective[(r, c)] = raw;

            if (!IsProspectivePendingValid(prospective, out var err))
            {
                if (raw.StartsWith("Joker-", StringComparison.OrdinalIgnoreCase) && raw.Contains('>'))
                {
                    var face = raw.Split('>', 2)[1];
                    MessageBox.Show(
                        $"Нельзя поставить джокера как '{face}' в эту клетку.\n{err}",
                        "Неверный джокер",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );
                }
                return;
            }

            if (fromPos != null)
                pending.Remove(fromPos.Value);

            pending[(r, c)] = raw;

            if (fromHand)
                pnlHand.Controls.Remove(cc);

            ClearHighlights();
            RedrawTable();
            UpdateButtons();
        }


        void PnlTable_DragOver(object sender, DragEventArgs e)
        {
            if (!IsMyTurn) { e.Effect = DragDropEffects.None; return; }
            if (e.Data?.GetData(typeof(CardControl)) is not CardControl cc) { e.Effect = DragDropEffects.None; return; }

            var raw = cc.CardData;
            if (!string.Equals(draggingCardRaw, raw, StringComparison.Ordinal))
            {
                draggingCardRaw = raw;
                RecomputeHighlightsForCard(raw);
            }

            e.Effect = DragDropEffects.Move;
        }

        private void ClearHighlights()
        {
            highlight.Clear();
            draggingCardRaw = null;
            pnlTable.Invalidate();
        }

        private void RecomputeHighlightsForCard(string raw)
        {
            highlight.Clear();

            var occupied = new HashSet<(int r, int c)>(board.Keys.Concat(pending.Keys));

            foreach (var cell in occupied)
            {
                foreach (var n in Neighbors4(cell.r, cell.c))
                {
                    if (n.r < 0 || n.r >= BoardSize || n.c < 0 || n.c >= BoardSize) continue;
                    if (occupied.Contains(n)) continue;

                    bool ok;

                    // Если тянем джокер из руки — подсветим клетки, где есть хоть одно подходящее место
                    if (raw.StartsWith("Joker-", StringComparison.OrdinalIgnoreCase) && !raw.Contains('>'))
                        ok = JokerHasAnyResolutionForCell(raw, n.r, n.c);
                    else
                        ok = IsPlacementOk(raw, n.r, n.c);

                    highlight[(n.r, n.c)] = ok;
                }
            }

            pnlTable.Invalidate();
        }

        private bool JokerHasAnyResolutionForCell(string jokerRaw, int r, int c)
        {
            foreach (var col in new[] { "Red", "Green", "Blue", "Yellow" })
                foreach (var sh in new[] { "Circle", "Triangle", "Square", "Cross" })
                    for (int num = 1; num <= 4; num++)
                    {
                        var resolved = $"{jokerRaw}>{col}-{sh}-{num}";
                        if (IsPlacementOk(resolved, r, c)) return true;
                    }
            return false;
        }

        private bool IsPlacementOk(string raw, int r, int c)
        {
            var prospective = new Dictionary<(int r, int c), string>(pending)
            {
                [(r, c)] = raw
            };
            return IsProspectivePendingValid(prospective, out _);
        }

        private bool IsProspectivePendingValid(Dictionary<(int r, int c), string> prospective, out string? error)
        {
            error = null;

            if (prospective.Count < 1 || prospective.Count > 4)
            {
                error = "За ход можно выложить 1..4 карты.";
                return false;
            }

            var placements = prospective.Select(kv => (kv.Key.r, kv.Key.c, kv.Value)).ToList();

            bool sameRow = placements.All(p => p.r == placements[0].r);
            bool sameCol = placements.All(p => p.c == placements[0].c);
            if (!sameRow && !sameCol)
            {
                error = "Карты за ход должны лежать в одной линии.";
                return false;
            }

            foreach (var p in placements)
            {
                if (board.ContainsKey((p.r, p.c)))
                {
                    error = "Клетка занята.";
                    return false;
                }
            }

            var tempOcc = new HashSet<(int r, int c)>(board.Keys.Concat(placements.Select(p => (p.r, p.c))));
            if (sameRow)
            {
                int r = placements[0].r;
                int minC = placements.Min(p => p.c);
                int maxC = placements.Max(p => p.c);
                for (int c = minC; c <= maxC; c++)
                {
                    if (!tempOcc.Contains((r, c)))
                    {
                        error = "В линии не должно быть дыр.";
                        return false;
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
                    if (!tempOcc.Contains((r, c)))
                    {
                        error = "В линии не должно быть дыр.";
                        return false;
                    }
                }
            }

            bool touches = placements.Any(p => Neighbors4(p.r, p.c).Any(n => board.ContainsKey(n)));
            if (!touches)
            {
                error = "Карты должны примыкать к уже лежащим.";
                return false;
            }

            var temp = new Dictionary<(int r, int c), CardModel>();
            foreach (var kv in board)
                temp[kv.Key] = CardModel.Parse(kv.Value);
            foreach (var p in placements)
                temp[(p.r, p.c)] = CardModel.Parse(p.Value);

            foreach (var p in placements)
            {
                var rowLine = GetLine(temp, p.r, p.c, 0, 1);
                if (rowLine.Count > 4) { error = "Линия не может быть длиннее 4."; return false; }
                if (rowLine.Count >= 2 && !IsLineValid(rowLine)) { error = "Неверная линия."; return false; }

                var colLine = GetLine(temp, p.r, p.c, 1, 0);
                if (colLine.Count > 4) { error = "Линия не может быть длиннее 4."; return false; }
                if (colLine.Count >= 2 && !IsLineValid(colLine)) { error = "Неверная линия."; return false; }
            }

            return true;
        }

        private void PnlTable_Paint(object? sender, PaintEventArgs e)
        {
            if (highlight.Count == 0) return;

            int ox = pnlTable.AutoScrollPosition.X;
            int oy = pnlTable.AutoScrollPosition.Y;

            foreach (var kv in highlight)
            {
                var (r, c) = kv.Key;
                bool ok = kv.Value;

                // рамка по размеру клетки
                var rect = new Rectangle(
                    c * CellSize + ox,
                    r * CellSize + oy,
                    CellSize - 1,
                    CellSize - 1
                );

                using var pen = new Pen(
                    Color.FromArgb(180, ok ? Color.Green : Color.Red),
                    3
                );

                
                pen.Alignment = System.Drawing.Drawing2D.PenAlignment.Inset;

                e.Graphics.DrawRectangle(pen, rect);
            }
        }

        private IEnumerable<(int r, int c)> Neighbors4(int r, int c)
        {
            yield return (r - 1, c);
            yield return (r + 1, c);
            yield return (r, c - 1);
            yield return (r, c + 1);
        }

        private List<CardModel> GetLine(Dictionary<(int r, int c), CardModel> b, int r, int c, int dr, int dc)
        {
            int rr = r, cc = c;
            while (b.ContainsKey((rr - dr, cc - dc)))
            {
                rr -= dr; cc -= dc;
            }

            var line = new List<CardModel>();
            while (b.TryGetValue((rr, cc), out var card))
            {
                line.Add(card);
                rr += dr; cc += dc;
            }
            return line;
        }

        private bool IsLineValid(List<CardModel> line)
        {
            bool okColor = AllSameOrAllDifferent(line.Select(x => x.Color));
            bool okShape = AllSameOrAllDifferent(line.Select(x => x.Shape));
            bool okNum = AllSameOrAllDifferent(line.Select(x => x.Number));
            return okColor && okShape && okNum;
        }

        private bool AllSameOrAllDifferent<T>(IEnumerable<T> vals)
        {
            var list = vals.ToList();
            if (list.Count <= 1) return true;
            bool allSame = list.All(v => EqualityComparer<T>.Default.Equals(v, list[0]));
            if (allSame) return true;
            return list.Distinct().Count() == list.Count;
        }

        private sealed class CardModel
        {
            public string Color { get; private set; } = "";
            public string Shape { get; private set; } = "";
            public int Number { get; private set; }
            public bool IsJoker { get; private set; }
            public bool IsResolvedJoker { get; private set; }

            public static CardModel Parse(string raw)
            {
                raw = (raw ?? "").Trim();
                if (raw.StartsWith("Joker-", StringComparison.OrdinalIgnoreCase))
                {
                    if (raw.Contains('>'))
                    {
                        var parts = raw.Split('>', 2);
                        var face = parts[1];
                        var cm = Parse(face);
                        cm.IsJoker = true;
                        cm.IsResolvedJoker = true;
                        return cm;
                    }
                    return new CardModel { IsJoker = true, IsResolvedJoker = false, Color = "Joker", Shape = "Joker", Number = 0 };
                }

                var seg = raw.Split('-', 3, StringSplitOptions.TrimEntries);
                if (seg.Length != 3) throw new FormatException("Bad card");
                return new CardModel
                {
                    Color = seg[0],
                    Shape = seg[1],
                    Number = int.Parse(seg[2])
                };
            }
        }

        // Диалог выбора характеристик джокера
        private string? ResolveJokerDialog(string jokerRaw)
        {
            using var f = new Form
            {
                Text = "Джокер: выбрать признаки",
                Width = 380, 
                Height = 330, 
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lbl1 = new Label { Left = 20, Top = 18, Width = 280, Text = "Цвет:" };
            var cbColor = new ComboBox { Left = 20, Top = 40, Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };
            cbColor.Items.AddRange(new object[] { "Red", "Green", "Blue", "Yellow" });
            cbColor.SelectedIndex = 0;

            var lbl2 = new Label { Left = 20, Top = 75, Width = 280, Text = "Форма:" };
            var cbShape = new ComboBox { Left = 20, Top = 97, Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };
            cbShape.Items.AddRange(new object[] { "Circle", "Triangle", "Square", "Cross" });
            cbShape.SelectedIndex = 0;

            var lbl3 = new Label { Left = 20, Top = 132, Width = 280, Text = "Число:" };
            var cbNum = new ComboBox { Left = 20, Top = 154, Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };
            cbNum.Items.AddRange(new object[] { "1", "2", "3", "4" });
            cbNum.SelectedIndex = 0;

            var btnOk = new Button { Text = "OK", Left = 140, Top = 190, Width = 75, Height = 32, DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "Отмена", Left = 225, Top = 190, Width = 75, Height = 32, DialogResult = DialogResult.Cancel };

            f.Controls.AddRange(new Control[] { lbl1, cbColor, lbl2, cbShape, lbl3, cbNum, btnOk, btnCancel });
            f.AcceptButton = btnOk;
            f.CancelButton = btnCancel;

            if (f.ShowDialog(this) != DialogResult.OK)
                return null;

            var chosen = $"{cbColor.SelectedItem}-{cbShape.SelectedItem}-{cbNum.SelectedItem}";
            return $"{jokerRaw}>{chosen}";
        }

    }
}