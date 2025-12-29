using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Client.UI
{
    public class CardControl : PictureBox
    {
        public string CardData { get; }
        private ToolTip toolTip = new ToolTip(); 

        private static Bitmap allCards;
        private static Bitmap jokerCard;

        public CardControl(string cardData)
        {
            CardData = cardData;
            Width = 80;
            Height = 80;
            BorderStyle = BorderStyle.FixedSingle;
            SizeMode = PictureBoxSizeMode.StretchImage;

            // Загрузка спрайтов (один раз)
            if (allCards == null)
            {
                string path = Path.Combine(Application.StartupPath, "Resources", "AllCards.png");
                if (File.Exists(path))
                    allCards = new Bitmap(path);
            }

            if (jokerCard == null)
            {
                string pathJ = Path.Combine(Application.StartupPath, "Resources", "Joker.png");
                if (File.Exists(pathJ))
                    jokerCard = new Bitmap(pathJ);
            }

            // Назначение изображения
            if (cardData.StartsWith("Joker"))
            {
                Image = jokerCard ?? GetFallbackImage();
            }
            else
            {
                Image = allCards != null ? GetCardImage(cardData) : GetFallbackImage();
            }

            // включаем перетаскивание
            MouseDown += (s, e) => {
                if (e.Button == MouseButtons.Left)
                    DoDragDrop(this, DragDropEffects.Move);
            };

            // Добавим обработчик для показа подсказки о джокере
            MouseMove += (s, e) =>
            {
                if (CardData.StartsWith("Joker"))
                {
                    ShowJokerToolTip();
                }
            };
        }

        private Bitmap GetFallbackImage()
        {
            Bitmap bmp = new Bitmap(Width, Height);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.LightGray);
                g.DrawString(CardData, SystemFonts.DefaultFont, Brushes.Black, new PointF(5, 40));
            }
            return bmp;
        }

        private Bitmap GetCardImage(string cardData)
        {
            int index = CardToIndex(cardData);
            int cardWidth = allCards.Width / 8;
            int cardHeight = allCards.Height / 8;
            int x = (index % 8) * cardWidth;
            int y = (index / 8) * cardHeight;

            Bitmap bmp = new Bitmap(cardWidth, cardHeight);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.DrawImage(allCards, 0, 0, new Rectangle(x, y, cardWidth, cardHeight), GraphicsUnit.Pixel);
            }
            return bmp;
        }

        private int CardToIndex(string cardData)
        {
            string[] parts = cardData.Split('-');
            if (parts.Length != 3) throw new Exception("Неверный формат карты");

            string color = parts[0];
            string shape = parts[1];
            int number = int.Parse(parts[2]);

            int colorOffset = color switch
            {
                "Yellow" => 0,
                "Red" => 16,
                "Blue" => 32,
                "Green" => 48,
                _ => throw new Exception("Неверный цвет")
            };

            int shapeOffset = (color, shape) switch
            {
                ("Blue", "Square") => 0,
                ("Blue", "Cross") => 4,
                ("Blue", "Triangle") => 8,
                ("Blue", "Circle") => 12,

                (_, "Square") => 0,
                (_, "Circle") => 4,
                (_, "Cross") => 8,
                (_, "Triangle") => 12,
                _ => throw new Exception("Неверная форма")
            };

            return colorOffset + shapeOffset + (number - 1);
        }

        // Метод для отображения подсказки о джокере
        private void ShowJokerToolTip()
        {
            if (CardData.Contains(">"))
            {
                var parts = CardData.Split('>', StringSplitOptions.RemoveEmptyEntries);
                var effectiveCard = parts[1]; // Карта джокера с разрешенными характеристиками
                toolTip.SetToolTip(this, $"Джокер: {effectiveCard}"); // Показать характеристику джокера
            }
            else
            {
                toolTip.SetToolTip(this, "Джокер: не разрешен");
            }
        }
    }
}