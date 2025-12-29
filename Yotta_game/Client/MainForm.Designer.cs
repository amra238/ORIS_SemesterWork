using System.Windows.Forms;
using System.Drawing;

namespace Client
{
    partial class MainForm
    {
        TextBox txtNick, txtEmail;
        Button btnConnect, btnMove;
        Button btnStart, btnDiscard, btnCancelTurn;
        FlowLayoutPanel pnlPlayers, pnlHand;
        Panel pnlTable;
        DataGridView dgvScores;
        Label lblStatus;
        Label lblDeck; // NEW
        private DataGridViewTextBoxColumn dataGridViewTextBoxColumn1;
        private DataGridViewTextBoxColumn dataGridViewTextBoxColumn2;
        private Label label1, label2, label3, label4;

        void InitializeComponent()
        {
            txtNick = new TextBox();
            txtEmail = new TextBox();
            btnConnect = new Button();
            btnMove = new Button();
            pnlPlayers = new FlowLayoutPanel();
            pnlTable = new Panel();
            pnlHand = new FlowLayoutPanel();
            dgvScores = new DataGridView();
            lblStatus = new Label();
            lblDeck = new Label();
            label1 = new Label();
            label2 = new Label();
            label3 = new Label();
            label4 = new Label();
            btnStart = new Button();
            btnDiscard = new Button();
            btnCancelTurn = new Button();
            ((System.ComponentModel.ISupportInitialize)dgvScores).BeginInit();
            SuspendLayout();
            //
            // txtNick
            //
            txtNick.Font = new Font("Times New Roman", 16F);
            txtNick.Location = new Point(26, 199);
            txtNick.Name = "txtNick";
            txtNick.Size = new Size(271, 44);
            txtNick.TabIndex = 0;
            //
            // txtEmail
            //
            txtEmail.Font = new Font("Times New Roman", 16F);
            txtEmail.Location = new Point(26, 82);
            txtEmail.Name = "txtEmail";
            txtEmail.Size = new Size(271, 44);
            txtEmail.TabIndex = 1;
            //
            // btnConnect
            //
            btnConnect.Font = new Font("Times New Roman", 16F);
            btnConnect.Location = new Point(26, 294);
            btnConnect.Name = "btnConnect";
            btnConnect.Size = new Size(271, 63);
            btnConnect.TabIndex = 2;
            btnConnect.Text = "Присоедениться";
            //
            // btnMove
            //
            btnMove.Font = new Font("Times New Roman", 16F);
            btnMove.Location = new Point(1797, 539);
            btnMove.Name = "btnMove";
            btnMove.Size = new Size(201, 47);
            btnMove.TabIndex = 7;
            btnMove.Text = "Сделать ход";
            btnMove.Click += btnMove_Click;
            //
            // pnlPlayers
            //
            pnlPlayers.Location = new Point(1797, 48);
            pnlPlayers.Name = "pnlPlayers";
            pnlPlayers.Size = new Size(216, 142);
            pnlPlayers.TabIndex = 3;
            //
            // pnlTable
            //
            pnlTable.Location = new Point(456, 24);
            pnlTable.Name = "pnlTable";
            pnlTable.Size = new Size(1277, 862);
            pnlTable.TabIndex = 4;
            //
            // pnlHand
            //
            pnlHand.Location = new Point(1797, 267);
            pnlHand.Name = "pnlHand";
            pnlHand.Size = new Size(201, 250);
            pnlHand.TabIndex = 5;
            //
            // dgvScores
            //
            dgvScores.BackgroundColor = SystemColors.Menu;
            dgvScores.ColumnHeadersHeight = 34;
            dgvScores.GridColor = SystemColors.ActiveCaption;
            dgvScores.Location = new Point(12, 495);
            dgvScores.Name = "dgvScores";
            dgvScores.RowHeadersWidth = 62;
            dgvScores.Size = new Size(364, 240);
            dgvScores.TabIndex = 6;
            //
            // lblStatus
            //
            lblStatus.Location = new Point(26, 450);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(600, 30);
            lblStatus.TabIndex = 8;
            //
            // lblDeck
            //
            lblDeck.Location = new Point(26, 420);
            lblDeck.Name = "lblDeck";
            lblDeck.Size = new Size(400, 30);
            lblDeck.TabIndex = 13;
            lblDeck.Text = "Колода: ?";
            //
            // label1
            //
            label1.AutoSize = true;
            label1.Font = new Font("Times New Roman", 16F);
            label1.Location = new Point(12, 161);
            label1.Name = "label1";
            label1.Size = new Size(195, 36);
            label1.TabIndex = 9;
            label1.Text = "Введите имя:";
            //
            // label2
            //
            label2.AutoSize = true;
            label2.Font = new Font("Times New Roman", 16F);
            label2.Location = new Point(12, 43);
            label2.Name = "label2";
            label2.Size = new Size(220, 36);
            label2.TabIndex = 10;
            label2.Text = "Введите почту:";
            //
            // label3
            //
            label3.AutoSize = true;
            label3.Font = new Font("Times New Roman", 16F);
            label3.Location = new Point(1797, 9);
            label3.Name = "label3";
            label3.Size = new Size(231, 36);
            label3.TabIndex = 11;
            label3.Text = "Список игроков";
            //
            // label4
            //
            label4.AutoSize = true;
            label4.Font = new Font("Times New Roman", 16F);
            label4.Location = new Point(1797, 199);
            label4.Name = "label4";
            label4.Size = new Size(182, 36);
            label4.TabIndex = 12;
            label4.Text = "Ваши карты";
            //
            // btnStart
            //
            btnStart.Font = new Font("Times New Roman", 16F);
            btnStart.Location = new Point(1797, 592);
            btnStart.Name = "btnStart";
            btnStart.Size = new Size(201, 47);
            btnStart.TabIndex = 7;
            btnStart.Text = "Начать";
            btnStart.Click += btnStart_Click;
            //
            // btnDiscard
            //
            btnDiscard.Font = new Font("Times New Roman", 16F);
            btnDiscard.Location = new Point(1797, 645);
            btnDiscard.Name = "btnDiscard";
            btnDiscard.Size = new Size(201, 47);
            btnDiscard.TabIndex = 7;
            btnDiscard.Text = "Сброс";
            btnDiscard.Click += btnDiscard_Click;
            //
            // btnCancelTurn
            //
            btnCancelTurn.Font = new Font("Times New Roman", 16F);
            btnCancelTurn.Location = new Point(1797, 698);
            btnCancelTurn.Name = "btnCancelTurn";
            btnCancelTurn.Size = new Size(201, 47);
            btnCancelTurn.TabIndex = 7;
            btnCancelTurn.Text = "Отмена хода";
            btnCancelTurn.Click += btnCancelTurn_Click;
            //
            // MainForm
            //
            ClientSize = new Size(2048, 938);
            Controls.Add(label4);
            Controls.Add(label3);
            Controls.Add(label2);
            Controls.Add(label1);
            Controls.Add(txtNick);
            Controls.Add(txtEmail);
            Controls.Add(btnConnect);
            Controls.Add(pnlPlayers);
            Controls.Add(pnlTable);
            Controls.Add(pnlHand);
            Controls.Add(dgvScores);
            Controls.Add(btnCancelTurn);
            Controls.Add(btnDiscard);
            Controls.Add(btnStart);
            Controls.Add(btnMove);
            Controls.Add(lblDeck);
            Controls.Add(lblStatus);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Yotta Game";
            ((System.ComponentModel.ISupportInitialize)dgvScores).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }
    }
}