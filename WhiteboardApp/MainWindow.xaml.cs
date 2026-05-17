using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WhiteboardApp
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            MainInkCanvas.DefaultDrawingAttributes.Color = Colors.Black;
            MainInkCanvas.DefaultDrawingAttributes.Width = 3;
            MainInkCanvas.DefaultDrawingAttributes.Height = 3;
            MainInkCanvas.EditingMode = InkCanvasEditingMode.Ink;
            MainInkCanvas.Cursor = Cursors.Pen;

            this.Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            CreateWelcomeSticker();
        }

        private void CreateWelcomeSticker()
        {
            var welcomeNote = new StickyNoteControl();
            welcomeNote.Width = 280;
            welcomeNote.Height = 240;

            welcomeNote.SetHeader("Добро пожаловать!");

            welcomeNote.SetText("Это ваша персональная доска!\r\n\r\n" +
                               "Черный, Красный, Зеленый, Синий - выберите цвет маркера\r\n" +
                               "Ластик - стирайте нарисованное\r\n" +
                               "Выбор - двигайте стикеры и рисунки\r\n" +
                               "Добавить стикер - создайте новый\r\n" +
                               "Очистить все - удалить все\r\n\r\n" +
                               "Совет:\r\n" +
                               "Кликните на заголовок чтобы изменить его!\r\n" +
                               "X - закрыть стикер\r\n\r\n" +
                               "Приятной работы!");

            welcomeNote.SetCustomColor("#FFF9E6", "#FFD700");

            InkCanvas.SetLeft(welcomeNote, (MainInkCanvas.ActualWidth - welcomeNote.Width) / 2);
            InkCanvas.SetTop(welcomeNote, (MainInkCanvas.ActualHeight - welcomeNote.Height) / 2);

            MainInkCanvas.Children.Add(welcomeNote);
        }

        // Обработчики кнопок маркеров
        private void BlackMarkerButton_Click(object sender, RoutedEventArgs e) => SetMarkerColor(Colors.Black);
        private void RedMarkerButton_Click(object sender, RoutedEventArgs e) => SetMarkerColor(Colors.Red);
        private void GreenMarkerButton_Click(object sender, RoutedEventArgs e) => SetMarkerColor(Colors.Green);
        private void BlueMarkerButton_Click(object sender, RoutedEventArgs e) => SetMarkerColor(Colors.Blue);

        private void SetMarkerColor(Color color)
        {
            MainInkCanvas.DefaultDrawingAttributes.Color = color;
            MainInkCanvas.EditingMode = InkCanvasEditingMode.Ink;
            MainInkCanvas.Cursor = Cursors.Pen;
        }

        private void EraseButton_Click(object sender, RoutedEventArgs e)
        {
            MainInkCanvas.EditingMode = InkCanvasEditingMode.EraseByPoint;
            MainInkCanvas.Cursor = Cursors.Cross;
        }

        private void SelectButton_Click(object sender, RoutedEventArgs e)
        {
            MainInkCanvas.EditingMode = InkCanvasEditingMode.Select;
            MainInkCanvas.Cursor = Cursors.Arrow;
        }

        private void AddNoteButton_Click(object sender, RoutedEventArgs e)
        {
            var note = new StickyNoteControl();
            note.Width = 200;
            note.Height = 150;

            note.SetHeader("Новая задача");

            var random = new Random();
            InkCanvas.SetLeft(note, 50 + random.Next(0, 400));
            InkCanvas.SetTop(note, 50 + random.Next(0, 300));

            MainInkCanvas.Children.Add(note);
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Очистить все? Это действие нельзя отменить.",
                                        "Подтверждение",
                                        MessageBoxButton.YesNo,
                                        MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                MainInkCanvas.Strokes.Clear();
                MainInkCanvas.Children.Clear();

                CreateWelcomeSticker();
            }
        }

        // Управление окном
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1)
                this.DragMove();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = this.WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}