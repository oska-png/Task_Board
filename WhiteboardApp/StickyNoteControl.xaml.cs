using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WhiteboardApp
{
    public partial class StickyNoteControl : UserControl
    {
        private static readonly List<string[]> Colors = new List<string[]>
        {
            new[] { "#FFF9E6", "#FFD700" },
            new[] { "#E8F5E9", "#4CAF50" },
            new[] { "#E3F2FD", "#2196F3" },
            new[] { "#FCE4EC", "#E91E63" },
            new[] { "#F3E5F5", "#9C27B0" },
            new[] { "#FFE0B2", "#FF9800" },
            new[] { "#FFCDD2", "#F44336" },
        };

        private static readonly Random random = new Random();

        private bool isDragging;
        private Point dragStartPoint;

        public string NoteId { get; set; } = Guid.NewGuid().ToString("N");
        public string OwnerId { get; set; }

        public event Action<StickyNoteControl> OnMoved;
        public event Action<StickyNoteControl> OnEdited;
        public event Action<StickyNoteControl> OnRemoved;

        public StickyNoteControl()
        {
            InitializeComponent();

            var scheme = Colors[random.Next(Colors.Count)];
            MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(scheme[0]));
            MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(scheme[1]));
            HeaderBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(scheme[1]));

            MouseLeftButtonDown += StickyNoteControl_MouseLeftButtonDown;
            MouseMove += StickyNoteControl_MouseMove;
            MouseLeftButtonUp += StickyNoteControl_MouseLeftButtonUp;

            HeaderTextBox.LostFocus += (s, e) => OnEdited?.Invoke(this);
            NoteTextBox.LostFocus += (s, e) => OnEdited?.Invoke(this);
        }

        public void SetHeader(string header)
        {
            HeaderTextBox.Text = header;
        }

        public string GetHeader()
        {
            return HeaderTextBox.Text;
        }

        public void SetText(string text)
        {
            NoteTextBox.Text = text;
        }

        public string GetText()
        {
            return NoteTextBox.Text;
        }

        public void SetCustomColor(string backgroundColor, string headerColor)
        {
            MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(backgroundColor));
            MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(headerColor));
            HeaderBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(headerColor));
        }

        private void StickyNoteControl_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is TextBox)
                return;

            if (!(this.Parent is UIElement parent))
                return;

            isDragging = true;
            dragStartPoint = e.GetPosition(parent);
            CaptureMouse();
            e.Handled = true;
        }

        private void StickyNoteControl_MouseMove(object sender, MouseEventArgs e)
        {
            if (!isDragging)
                return;

            if (!(this.Parent is InkCanvas canvas))
                return;

            var currentPos = e.GetPosition(canvas);
            var offset = currentPos - dragStartPoint;

            var left = InkCanvas.GetLeft(this) + offset.X;
            var top = InkCanvas.GetTop(this) + offset.Y;

            left = Math.Max(0, Math.Min(left, canvas.ActualWidth - this.ActualWidth));
            top = Math.Max(0, Math.Min(top, canvas.ActualHeight - this.ActualHeight));

            InkCanvas.SetLeft(this, left);
            InkCanvas.SetTop(this, top);

            dragStartPoint = currentPos;
        }

        private void StickyNoteControl_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!isDragging)
                return;

            isDragging = false;
            ReleaseMouseCapture();
            e.Handled = true;

            OnMoved?.Invoke(this);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            OnRemoved?.Invoke(this);
            var parent = this.Parent as InkCanvas;
            if (parent != null)
            {
                parent.Children.Remove(this);
            }
        }

        public double GetLeft() => InkCanvas.GetLeft(this);
        public double GetTop() => InkCanvas.GetTop(this);
    }
}
