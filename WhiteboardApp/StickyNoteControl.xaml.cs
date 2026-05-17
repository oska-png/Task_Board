using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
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

        public StickyNoteControl()
        {
            InitializeComponent();

            var scheme = Colors[random.Next(Colors.Count)];
            MainBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(scheme[0]));
            MainBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(scheme[1]));
            HeaderBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(scheme[1]));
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

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            var parent = this.Parent as InkCanvas;
            if (parent != null)
            {
                parent.Children.Remove(this);
            }
        }
    }
}