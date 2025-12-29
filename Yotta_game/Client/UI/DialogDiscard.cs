using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Client.UI
{
    public sealed class DialogDiscard : Form
    {
        private readonly CheckedListBox clbCards;
        private readonly Button btnOk;
        private readonly Button btnCancel;
        private readonly Label lblHint;

        public IReadOnlyList<string> SelectedCards =>
            clbCards.CheckedItems.Cast<CardControl>().Select(c => c.CardData).ToList();

        public DialogDiscard(IEnumerable<CardControl> handCards)
        {
            Text = "Сброс карт";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(420, 360);

            lblHint = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = 44,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 10, 10, 0),
                Text = "Выберите 1–4 карты, которые хотите сбросить:"
            };

            clbCards = new CheckedListBox
            {
                Dock = DockStyle.Fill,
                CheckOnClick = true,
                IntegralHeight = false,
                
                DisplayMember = nameof(CardControl.CardData)
            };

            clbCards.DisplayMember = nameof(CardControl.CardData);

            foreach (var c in handCards ?? Enumerable.Empty<CardControl>())
                clbCards.Items.Add(c);

            clbCards.ItemCheck += ClbCards_ItemCheck;

            var pnlButtons = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                Padding = new Padding(10)
            };

            btnOk = new Button
            {
                Text = "Сбросить",
                DialogResult = DialogResult.OK,
                Width = 120,
                Height = 30,
                Anchor = AnchorStyles.Right | AnchorStyles.Bottom
            };

            btnCancel = new Button
            {
                Text = "Отмена",
                DialogResult = DialogResult.Cancel,
                Width = 120,
                Height = 30,
                Anchor = AnchorStyles.Right | AnchorStyles.Bottom
            };

            // расположение справа
            btnCancel.Location = new Point(pnlButtons.Width - btnCancel.Width, 10);
            btnOk.Location = new Point(pnlButtons.Width - btnCancel.Width - btnOk.Width - 10, 10);
            pnlButtons.Resize += (_, __) =>
            {
                btnCancel.Location = new Point(pnlButtons.Width - btnCancel.Width, 10);
                btnOk.Location = new Point(pnlButtons.Width - btnCancel.Width - btnOk.Width - 10, 10);
            };

            pnlButtons.Controls.Add(btnOk);
            pnlButtons.Controls.Add(btnCancel);

            Controls.Add(clbCards);
            Controls.Add(pnlButtons);
            Controls.Add(lblHint);

            AcceptButton = btnOk;
            CancelButton = btnCancel;

            // Простая валидация при ОК
            btnOk.Click += (_, __) =>
            {
                var count = SelectedCards.Count;
                if (count < 1 || count > 4)
                {
                    MessageBox.Show(this, "Нужно выбрать от 1 до 4 карт.", "Сброс карт",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    DialogResult = DialogResult.None;
                }
            };
        }

                private void DialogDiscard_FormClosed(object? sender, FormClosedEventArgs e)
        {
            // Если диалог закрыли (OK или Отмена) — убираем подсветку со всех карт
            foreach (var item in clbCards.Items)
            {
                if (item is CardControl card)
                    card.BorderStyle = BorderStyle.FixedSingle;
            }
        }

private void ClbCards_ItemCheck(object? sender, ItemCheckEventArgs e)
        {
            // Ограничение выбора 4 карт
            if (e.NewValue == CheckState.Checked)
            {
                int alreadyChecked = clbCards.CheckedItems.Count;
                if (alreadyChecked >= 4)
                {
                    // отменяем чек
                    e.NewValue = CheckState.Unchecked;
                    System.Media.SystemSounds.Beep.Play();
                    return;
                }
            }

            // Подсветка выбранных для сброса карт прямо в руке
            if (e.Index >= 0 && e.Index < clbCards.Items.Count)
            {
                if (clbCards.Items[e.Index] is CardControl card)
                {
                    card.BorderStyle = (e.NewValue == CheckState.Checked)
                        ? BorderStyle.Fixed3D
                        : BorderStyle.FixedSingle;
                }
            }
        }
    }
}