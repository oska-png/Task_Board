using System;
using System.Windows;
using System.Windows.Input;

namespace WhiteboardApp.Windows
{
    public partial class ConnectWindow : Window
    {
        public bool IsHost { get; private set; }
        public string PlayerName => NameBox.Text.Trim();
        public string ServerIP => IPBox.Text.Trim();

        public ConnectWindow()
        {
            InitializeComponent();
            NameBox.Focus();
        }

        private void ClientRadio_Checked(object sender, RoutedEventArgs e)
        {
            IPBox.IsEnabled = true;
            ActionButton.Content = "Подключиться";
        }

        private void HostRadio_Checked(object sender, RoutedEventArgs e)
        {
            IPBox.IsEnabled = false;
            ActionButton.Content = "Создать доску";
        }

        private void ActionButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text))
            {
                StatusText.Text = "Введите имя";
                return;
            }

            if (ClientRadio.IsChecked == true && string.IsNullOrWhiteSpace(IPBox.Text))
            {
                StatusText.Text = "Введите IP-адрес";
                return;
            }

            IsHost = HostRadio.IsChecked == true;
            DialogResult = true;
            Close();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1) this.DragMove();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                DialogResult = false;
                Close();
            }
        }
    }
}
