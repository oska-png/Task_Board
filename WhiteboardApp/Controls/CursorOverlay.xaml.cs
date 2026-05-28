using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace WhiteboardApp.Controls
{
    public partial class CursorOverlay : UserControl
    {
        private readonly Dictionary<string, UIElement> cursors = new Dictionary<string, UIElement>();
        private static readonly SolidColorBrush CursorBrush = new SolidColorBrush(Colors.Red);
        private static readonly SolidColorBrush TextBrush = new SolidColorBrush(Colors.White);
        private static readonly FontFamily Font = new FontFamily("Segoe UI");

        public CursorOverlay()
        {
            InitializeComponent();
        }

        public void UpdateCursor(string userId, string userName, double x, double y)
        {
            if (cursors.TryGetValue(userId, out var existing))
            {
                Canvas.SetLeft(existing, x);
                Canvas.SetTop(existing, y - 30);
                return;
            }

            var grid = new Grid();
            var ellipse = new Ellipse
            {
                Width = 12,
                Height = 12,
                Fill = Brushes.Red,
                Stroke = Brushes.White,
                StrokeThickness = 1.5
            };
            var text = new TextBlock
            {
                Text = userName,
                Foreground = Brushes.White,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                FontFamily = Font,
                Margin = new Thickness(16, -4, 0, 0),
                Background = new SolidColorBrush(Color.FromArgb(180, 0, 0, 0))
            };
            grid.Children.Add(ellipse);
            grid.Children.Add(text);

            Canvas.SetLeft(grid, x);
            Canvas.SetTop(grid, y - 30);
            CursorCanvas.Children.Add(grid);
            cursors[userId] = grid;
        }

        public void RemoveCursor(string userId)
        {
            if (cursors.TryGetValue(userId, out var el))
            {
                CursorCanvas.Children.Remove(el);
                cursors.Remove(userId);
            }
        }

        public void ClearAll()
        {
            CursorCanvas.Children.Clear();
            cursors.Clear();
        }
    }
}
