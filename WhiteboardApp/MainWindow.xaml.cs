using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using WhiteboardApp.Controls;
using WhiteboardApp.Models;
using WhiteboardApp.Network;
using WhiteboardApp.Services;
using WhiteboardApp.Windows;

namespace WhiteboardApp
{
    public partial class MainWindow : Window
    {
        private bool isDrawing;
        private bool isErasing;
        private Point lastPoint;
        private Color currentColor = Colors.Black;
        private double currentStrokeWidth = 3;

        private readonly BoardManager boardManager = new BoardManager();
        private Server server;
        private Client client;
        private UserInfo currentUser;
        private bool isMultiplayer;

        public MainWindow()
        {
            InitializeComponent();

            MainInkCanvas.EditingMode = InkCanvasEditingMode.None;
            MainInkCanvas.Cursor = Cursors.Pen;

            MainInkCanvas.MouseDown += MainInkCanvas_MouseDown;
            MainInkCanvas.MouseMove += MainInkCanvas_MouseMove;
            MainInkCanvas.MouseUp += MainInkCanvas_MouseUp;

            this.Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            boardManager.CreateBoard("WhiteBoard");
            CreateWelcomeSticker();
        }

        // ==================== Drawing ====================

        private bool IsOverStickyNote(MouseEventArgs e)
        {
            var hit = MainInkCanvas.InputHitTest(e.GetPosition(MainInkCanvas)) as DependencyObject;
            while (hit != null)
            {
                if (hit is StickyNoteControl)
                    return true;
                hit = VisualTreeHelper.GetParent(hit);
            }
            return false;
        }

        private void MainInkCanvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed)
                return;

            if (IsOverStickyNote(e))
                return;

            if (isErasing)
            {
                TryEraseStroke(e);
                return;
            }

            isDrawing = true;
            lastPoint = e.GetPosition(MainInkCanvas);
            MainInkCanvas.CaptureMouse();
        }

        private void MainInkCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (isErasing && e.LeftButton == MouseButtonState.Pressed && !IsOverStickyNote(e))
            {
                TryEraseStroke(e);
                return;
            }

            if (isMultiplayer && currentUser != null)
            {
                var pos = e.GetPosition(MainInkCanvas);
                var cursorMsg = new Message
                {
                    Type = MessageType.CursorMove,
                    SenderId = currentUser.Id,
                    CursorX = pos.X,
                    CursorY = pos.Y,
                    UserInfo = currentUser
                };
                client?.Send(cursorMsg);
                server?.Broadcast(cursorMsg, currentUser?.Id);
            }

            if (!isDrawing)
                return;

            var currentPoint = e.GetPosition(MainInkCanvas);
            var stylusPoints = new StylusPointCollection(new[] { lastPoint, currentPoint });
            var stroke = new Stroke(stylusPoints)
            {
                DrawingAttributes = new DrawingAttributes
                {
                    Color = currentColor,
                    Width = currentStrokeWidth,
                    Height = currentStrokeWidth,
                    FitToCurve = false
                }
            };
            MainInkCanvas.Strokes.Add(stroke);

            var strokeData = new StrokeData
            {
                OwnerId = currentUser?.Id ?? "local",
                Color = currentColor.ToString(),
                Width = currentStrokeWidth,
                Height = currentStrokeWidth,
                Points = new[] { new[] { lastPoint.X, lastPoint.Y }, new[] { currentPoint.X, currentPoint.Y } }
            };

            boardManager.ActiveBoard?.Strokes.Add(strokeData);

            if (isMultiplayer)
            {
                var msg = new Message
                {
                    Type = MessageType.StrokeAdd,
                    StrokeData = strokeData,
                    BoardId = boardManager.ActiveBoard?.Id,
                    SenderId = currentUser?.Id
                };
                client?.Send(msg);
                server?.Broadcast(msg, currentUser?.Id);
            }

            lastPoint = currentPoint;
        }

        private void MainInkCanvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (isDrawing)
            {
                isDrawing = false;
                MainInkCanvas.ReleaseMouseCapture();
            }
        }

        private void TryEraseStroke(MouseEventArgs e)
        {
            var pos = e.GetPosition(MainInkCanvas);
            var strokes = MainInkCanvas.Strokes.HitTest(pos, 5);
            if (strokes.Count > 0)
            {
                var index = MainInkCanvas.Strokes.IndexOf(strokes[0]);
                MainInkCanvas.Strokes.Remove(strokes[0]);

                var board = boardManager.ActiveBoard;
                if (board != null && index >= 0 && index < board.Strokes.Count)
                {
                    var strokeId = board.Strokes[index].Id;
                    board.Strokes.RemoveAt(index);

                    if (isMultiplayer)
                    {
                        var msg = new Message
                        {
                            Type = MessageType.StrokeRemove,
                            StrokeId = strokeId,
                            BoardId = board.Id,
                            SenderId = currentUser?.Id
                        };
                        client?.Send(msg);
                        server?.Broadcast(msg, currentUser?.Id);
                    }
                }
            }
        }

        // ==================== Sticky Notes ====================

        private void CreateWelcomeSticker()
        {
            var welcomeNote = new StickyNoteControl();
            welcomeNote.Width = 280;
            welcomeNote.Height = 240;

            welcomeNote.SetHeader("Добро пожаловать!");
            welcomeNote.SetText("Это ваша персональная доска!\r\n\r\n" +
                               "Черный, Красный, Зеленый, Синий - выберите цвет маркера\r\n" +
                               "Ластик - стирайте нарисованное\r\n" +
                               "Добавить стикер - создайте новый\r\n" +
                               "Очистить свое - удалить только свои объекты\r\n\r\n" +
                               "Совет:\r\n" +
                               "Кликните на заголовок чтобы изменить его!\r\n" +
                               "X - закрыть стикер\r\n\r\n" +
                               "Приятной работы!");

            welcomeNote.SetCustomColor("#FFF9E6", "#FFD700");

            InkCanvas.SetLeft(welcomeNote, (MainInkCanvas.ActualWidth - welcomeNote.Width) / 2);
            InkCanvas.SetTop(welcomeNote, (MainInkCanvas.ActualHeight - welcomeNote.Height) / 2);

            AttachNoteEvents(welcomeNote);
            MainInkCanvas.Children.Add(welcomeNote);

            var data = new StickyNoteData
            {
                Id = welcomeNote.NoteId,
                OwnerId = currentUser?.Id ?? "local",
                Left = welcomeNote.GetLeft(),
                Top = welcomeNote.GetTop(),
                Width = welcomeNote.Width,
                Height = welcomeNote.Height,
                Header = welcomeNote.GetHeader(),
                Text = welcomeNote.GetText(),
                BackgroundColor = "#FFF9E6",
                BorderColor = "#FFD700"
            };
            boardManager.ActiveBoard?.StickyNotes.Add(data);
        }

        private void AttachNoteEvents(StickyNoteControl note)
        {
            note.OnMoved += n =>
            {
                if (isMultiplayer)
                    SendStickyNoteMove(n);
                var data = boardManager.ActiveBoard?.StickyNotes.FirstOrDefault(s => s.Id == n.NoteId);
                if (data != null)
                {
                    data.Left = n.GetLeft();
                    data.Top = n.GetTop();
                }
            };

            note.OnEdited += n =>
            {
                if (isMultiplayer)
                    SendStickyNoteEdit(n);
                var data = boardManager.ActiveBoard?.StickyNotes.FirstOrDefault(s => s.Id == n.NoteId);
                if (data != null)
                {
                    data.Header = n.GetHeader();
                    data.Text = n.GetText();
                }
            };

            note.OnRemoved += n =>
            {
                if (isMultiplayer)
                    SendStickyNoteRemove(n);
                boardManager.ActiveBoard?.StickyNotes.RemoveAll(s => s.Id == n.NoteId);
            };
        }

        // ==================== Toolbar Handlers ====================

        private void SetMarkerColor(Color color)
        {
            currentColor = color;
            isDrawing = false;
            isErasing = false;
            MainInkCanvas.Cursor = Cursors.Pen;
        }

        private void BlackMarkerButton_Click(object sender, RoutedEventArgs e) => SetMarkerColor(Colors.Black);
        private void RedMarkerButton_Click(object sender, RoutedEventArgs e) => SetMarkerColor(Colors.Red);
        private void GreenMarkerButton_Click(object sender, RoutedEventArgs e) => SetMarkerColor(Colors.Green);
        private void BlueMarkerButton_Click(object sender, RoutedEventArgs e) => SetMarkerColor(Colors.Blue);

        private void EraseButton_Click(object sender, RoutedEventArgs e)
        {
            isDrawing = false;
            isErasing = true;
            MainInkCanvas.Cursor = Cursors.Cross;
        }

        private void AddNoteButton_Click(object sender, RoutedEventArgs e)
        {
            var note = new StickyNoteControl();
            note.Width = 200;
            note.Height = 150;
            note.OwnerId = currentUser?.Id ?? "local";
            note.SetHeader("Новая задача");

            var random = new Random();
            InkCanvas.SetLeft(note, 50 + random.Next(0, 400));
            InkCanvas.SetTop(note, 50 + random.Next(0, 300));

            AttachNoteEvents(note);
            MainInkCanvas.Children.Add(note);

            var data = new StickyNoteData
            {
                Id = note.NoteId,
                OwnerId = note.OwnerId,
                Left = note.GetLeft(),
                Top = note.GetTop(),
                Width = note.Width,
                Height = note.Height,
                Header = note.GetHeader(),
                Text = note.GetText(),
                BackgroundColor = "#FFF9E6",
                BorderColor = "#FFD700"
            };
            boardManager.ActiveBoard?.StickyNotes.Add(data);

            if (isMultiplayer)
            {
                var msg = new Message
                {
                    Type = MessageType.StickyNoteAdd,
                    StickyNoteData = data,
                    BoardId = boardManager.ActiveBoard?.Id,
                    SenderId = currentUser?.Id
                };
                client?.Send(msg);
                server?.Broadcast(msg, currentUser?.Id);
            }
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Очистить все свои объекты? Чужие объекты останутся.",
                                         "Подтверждение",
                                         MessageBoxButton.YesNo,
                                         MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                var currentBoard = boardManager.ActiveBoard;
                if (currentBoard == null) return;

                var localId = currentUser?.Id ?? "local";

                var indicesToRemove = new List<int>();
                for (int i = 0; i < currentBoard.Strokes.Count; i++)
                {
                    if (currentBoard.Strokes[i].OwnerId == localId)
                        indicesToRemove.Add(i);
                }

                foreach (var idx in indicesToRemove.OrderByDescending(i => i))
                {
                    if (idx < MainInkCanvas.Strokes.Count)
                        MainInkCanvas.Strokes.RemoveAt(idx);
                }

                currentBoard.Strokes.RemoveAll(s => s.OwnerId == localId);

                var notesToRemove = MainInkCanvas.Children
                    .OfType<StickyNoteControl>()
                    .Where(n => n.OwnerId == localId)
                    .ToList();

                foreach (var n in notesToRemove)
                    MainInkCanvas.Children.Remove(n);

                currentBoard.StickyNotes.RemoveAll(s => s.OwnerId == localId);

                if (isMultiplayer)
                {
                    var msg = new Message
                    {
                        Type = MessageType.ClearUserContent,
                        OwnerId = localId,
                        BoardId = currentBoard.Id,
                        SenderId = currentUser?.Id
                    };
                    client?.Send(msg);
                    server?.Broadcast(msg, currentUser?.Id);
                }
            }
        }

        // ==================== Save / Load ====================

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            BoardSerializer.SaveAll(boardManager.ActiveBoard);
        }

        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            var loaded = BoardSerializer.Load();
            if (loaded != null)
            {
                boardManager.Clear();
                MainInkCanvas.Strokes.Clear();
                MainInkCanvas.Children.Clear();
                boardManager.ActiveBoard = loaded;
                LoadBoard(loaded);
            }
        }

        // ==================== Board Loading ====================

        private void LoadBoard(BoardData board)
        {
            MainInkCanvas.Strokes.Clear();
            MainInkCanvas.Children.Clear();

            foreach (var strokeData in board.Strokes)
            {
                var points = strokeData.Points.Select(p => new StylusPoint(p[0], p[1])).ToArray();
                var stroke = new Stroke(new StylusPointCollection(points))
                {
                    DrawingAttributes = new DrawingAttributes
                    {
                        Color = (Color)ColorConverter.ConvertFromString(strokeData.Color),
                        Width = strokeData.Width,
                        Height = strokeData.Height,
                    }
                };
                MainInkCanvas.Strokes.Add(stroke);
            }

            foreach (var noteData in board.StickyNotes)
            {
                var note = new StickyNoteControl
                {
                    NoteId = noteData.Id,
                    OwnerId = noteData.OwnerId,
                    Width = noteData.Width,
                    Height = noteData.Height,
                };
                note.SetHeader(noteData.Header);
                note.SetText(noteData.Text);
                note.SetCustomColor(noteData.BackgroundColor, noteData.BorderColor);
                InkCanvas.SetLeft(note, noteData.Left);
                InkCanvas.SetTop(note, noteData.Top);

                AttachNoteEvents(note);
                MainInkCanvas.Children.Add(note);
            }
        }

        // ==================== Network ====================

        private async void NetworkButton_Click(object sender, RoutedEventArgs e)
        {
            var connectWindow = new ConnectWindow();
            if (connectWindow.ShowDialog() != true)
                return;

            var playerName = connectWindow.PlayerName;
            if (string.IsNullOrWhiteSpace(playerName))
                playerName = "Пользователь";

            isMultiplayer = true;

            if (connectWindow.IsHost)
            {
                server = new Server();
                server.OnUserJoined += Server_OnUserJoined;
                server.OnUserLeft += Server_OnUserLeft;
                server.OnMessageReceived += Server_OnMessageReceived;
                server.Start();

                currentUser = new UserInfo
                {
                    Name = playerName,
                    IsAdmin = true,
                    Id = Guid.NewGuid().ToString("N")
                };
                server.Users.Add(currentUser);

                NetworkStatus.Text = $"Хост: {server.LocalIP}";
                NetworkButton.Visibility = Visibility.Collapsed;
                DisconnectButton.Visibility = Visibility.Visible;
                SidebarPanel.Visibility = Visibility.Visible;
                KickButton.Visibility = Visibility.Visible;

                UserList.SetUsers(server.Users);
            }
            else
            {
                currentUser = new UserInfo
                {
                    Name = playerName,
                    IsAdmin = false
                };

                client = new Client();
                client.OnMessageReceived += Client_OnMessageReceived;
                client.OnDisconnected += Client_OnDisconnected;

                try
                {
                    await client.ConnectAsync(connectWindow.ServerIP);

                    client.Send(new Message
                    {
                        Type = MessageType.Join,
                        UserName = playerName
                    });

                    NetworkStatus.Text = $"Подключен к {connectWindow.ServerIP}";
                    NetworkButton.Visibility = Visibility.Collapsed;
                    DisconnectButton.Visibility = Visibility.Visible;
                    SidebarPanel.Visibility = Visibility.Visible;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    isMultiplayer = false;
                    currentUser = null;
                    client?.Dispose();
                    client = null;
                    return;
                }
            }
        }

        private void DisconnectButton_Click(object sender, RoutedEventArgs e)
        {
            Disconnect();
        }

        private void Disconnect()
        {
            server?.Dispose();
            server = null;
            client?.Dispose();
            client = null;
            isMultiplayer = false;
            currentUser = null;

            NetworkStatus.Text = "Локальный режим";
            NetworkButton.Visibility = Visibility.Visible;
            DisconnectButton.Visibility = Visibility.Collapsed;
            SidebarPanel.Visibility = Visibility.Collapsed;
            KickButton.Visibility = Visibility.Collapsed;
            CursorLayer.ClearAll();
        }

        // ==================== Network Events (Client) ====================

        private void Client_OnMessageReceived(Message msg)
        {
            switch (msg.Type)
            {
                case MessageType.JoinAccepted:
                    currentUser.Id = msg.UserId;
                    currentUser.IsAdmin = msg.IsAdmin;

                    if (msg.IsAdmin)
                        KickButton.Visibility = Visibility.Visible;

                    UserList.SetUsers(msg.Users);

                    boardManager.Clear();
                    MainInkCanvas.Strokes.Clear();
                    MainInkCanvas.Children.Clear();
                    if (msg.Boards != null && msg.Boards.Count > 0)
                    {
                        boardManager.ActiveBoard = msg.Boards[0];
                        LoadBoard(boardManager.ActiveBoard);
                    }
                    break;

                case MessageType.UserJoined:
                    if (server == null && msg.UserInfo != null)
                    {
                        var users = new List<UserInfo>();
                        if (currentUser != null) users.Add(currentUser);
                        users.Add(msg.UserInfo);
                        UserList.SetUsers(users);
                    }
                    break;

                case MessageType.UserLeft:
                    CursorLayer.RemoveCursor(msg.UserInfo?.Id);
                    break;

                case MessageType.Kick:
                    MessageBox.Show("Вас выгнал администратор.", "Отключение",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                    Disconnect();
                    break;

                case MessageType.StrokeAdd:
                    if (msg.SenderId == currentUser?.Id) break;
                    var points = msg.StrokeData.Points.Select(p => new StylusPoint(p[0], p[1])).ToArray();
                    var stroke = new Stroke(new StylusPointCollection(points))
                    {
                        DrawingAttributes = new DrawingAttributes
                        {
                            Color = (Color)ColorConverter.ConvertFromString(msg.StrokeData.Color),
                            Width = msg.StrokeData.Width,
                            Height = msg.StrokeData.Height,
                        }
                    };
                    MainInkCanvas.Strokes.Add(stroke);
                    boardManager.ActiveBoard?.Strokes.Add(msg.StrokeData);
                    break;

                case MessageType.StrokeRemove:
                    var board = boardManager.ActiveBoard;
                    var idx = board?.Strokes.FindIndex(s => s.Id == msg.StrokeId) ?? -1;
                    if (idx >= 0 && idx < MainInkCanvas.Strokes.Count)
                    {
                        MainInkCanvas.Strokes.RemoveAt(idx);
                        board?.Strokes.RemoveAt(idx);
                    }
                    break;

                case MessageType.StickyNoteAdd:
                    if (msg.SenderId == currentUser?.Id) break;
                    var nd = msg.StickyNoteData;
                    var newNote = new StickyNoteControl
                    {
                        NoteId = nd.Id,
                        OwnerId = nd.OwnerId,
                        Width = nd.Width,
                        Height = nd.Height,
                    };
                    newNote.SetHeader(nd.Header);
                    newNote.SetText(nd.Text);
                    newNote.SetCustomColor(nd.BackgroundColor, nd.BorderColor);
                    InkCanvas.SetLeft(newNote, nd.Left);
                    InkCanvas.SetTop(newNote, nd.Top);
                    AttachNoteEvents(newNote);
                    MainInkCanvas.Children.Add(newNote);
                    boardManager.ActiveBoard?.StickyNotes.Add(nd);
                    break;

                case MessageType.StickyNoteMove:
                    var moveNote = MainInkCanvas.Children.OfType<StickyNoteControl>()
                        .FirstOrDefault(n => n.NoteId == msg.NoteId);
                    if (moveNote != null)
                    {
                        InkCanvas.SetLeft(moveNote, msg.NoteLeft);
                        InkCanvas.SetTop(moveNote, msg.NoteTop);
                        var d = boardManager.ActiveBoard?.StickyNotes.FirstOrDefault(s => s.Id == msg.NoteId);
                        if (d != null) { d.Left = msg.NoteLeft; d.Top = msg.NoteTop; }
                    }
                    break;

                case MessageType.StickyNoteEdit:
                    var editNote = MainInkCanvas.Children.OfType<StickyNoteControl>()
                        .FirstOrDefault(n => n.NoteId == msg.NoteId);
                    if (editNote != null)
                    {
                        editNote.SetHeader(msg.NoteHeader);
                        editNote.SetText(msg.NoteText);
                        var d = boardManager.ActiveBoard?.StickyNotes.FirstOrDefault(s => s.Id == msg.NoteId);
                        if (d != null) { d.Header = msg.NoteHeader; d.Text = msg.NoteText; }
                    }
                    break;

                case MessageType.StickyNoteRemove:
                    var removeNote = MainInkCanvas.Children.OfType<StickyNoteControl>()
                        .FirstOrDefault(n => n.NoteId == msg.NoteId);
                    if (removeNote != null)
                    {
                        MainInkCanvas.Children.Remove(removeNote);
                        boardManager.ActiveBoard?.StickyNotes.RemoveAll(s => s.Id == msg.NoteId);
                    }
                    break;

                case MessageType.CursorMove:
                    CursorLayer.UpdateCursor(msg.SenderId, msg.UserInfo?.Name ?? "?", msg.CursorX, msg.CursorY);
                    break;

                case MessageType.ClearUserContent:
                    var clBoard = boardManager.ActiveBoard;
                    if (clBoard == null) break;
                    var owner = msg.OwnerId;

                    var strokesToRemove = MainInkCanvas.Strokes
                        .Cast<Stroke>()
                        .Select((s, i) => new { Stroke = s, Index = i })
                        .Where(x => x.Index < clBoard.Strokes.Count && clBoard.Strokes[x.Index].OwnerId == owner)
                        .ToList();

                    foreach (var s in strokesToRemove.OrderByDescending(x => x.Index))
                    {
                        MainInkCanvas.Strokes.RemoveAt(s.Index);
                        if (s.Index < clBoard.Strokes.Count)
                            clBoard.Strokes.RemoveAt(s.Index);
                    }

                    var notesToRemove = MainInkCanvas.Children
                        .OfType<StickyNoteControl>()
                        .Where(n => n.OwnerId == owner)
                        .ToList();

                    foreach (var n in notesToRemove)
                        MainInkCanvas.Children.Remove(n);

                    clBoard.StickyNotes.RemoveAll(s => s.OwnerId == owner);
                    break;


            }
        }

        private void Client_OnDisconnected()
        {
            if (isMultiplayer)
            {
                MessageBox.Show("Соединение с сервером потеряно.", "Отключение",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                Disconnect();
            }
        }

        // ==================== Network Events (Server) ====================

        private void Server_OnUserJoined(UserInfo user)
        {
            UserList.SetUsers(server.Users);
        }

        private void Server_OnUserLeft(string userId)
        {
            CursorLayer.RemoveCursor(userId);
            if (server != null)
                UserList.SetUsers(server.Users);
        }

        private void Server_OnMessageReceived(Message msg)
        {
            if (msg.Type == MessageType.CursorMove && msg.SenderId != currentUser?.Id)
            {
                CursorLayer.UpdateCursor(msg.SenderId, msg.UserInfo?.Name ?? "?", msg.CursorX, msg.CursorY);
            }
        }

        // ==================== Network Senders ====================

        private void SendStickyNoteMove(StickyNoteControl note)
        {
            if (!isMultiplayer) return;
            var msg = new Message
            {
                Type = MessageType.StickyNoteMove,
                NoteId = note.NoteId,
                NoteLeft = note.GetLeft(),
                NoteTop = note.GetTop(),
                BoardId = boardManager.ActiveBoard?.Id,
                SenderId = currentUser?.Id
            };
            client?.Send(msg);
            server?.Broadcast(msg, currentUser?.Id);
        }

        private void SendStickyNoteEdit(StickyNoteControl note)
        {
            if (!isMultiplayer) return;
            var msg = new Message
            {
                Type = MessageType.StickyNoteEdit,
                NoteId = note.NoteId,
                NoteHeader = note.GetHeader(),
                NoteText = note.GetText(),
                BoardId = boardManager.ActiveBoard?.Id,
                SenderId = currentUser?.Id
            };
            client?.Send(msg);
            server?.Broadcast(msg, currentUser?.Id);
        }

        private void SendStickyNoteRemove(StickyNoteControl note)
        {
            if (!isMultiplayer) return;
            var msg = new Message
            {
                Type = MessageType.StickyNoteRemove,
                NoteId = note.NoteId,
                BoardId = boardManager.ActiveBoard?.Id,
                SenderId = currentUser?.Id
            };
            client?.Send(msg);
            server?.Broadcast(msg, currentUser?.Id);
        }

        // ==================== Admin ====================

        private void KickButton_Click(object sender, RoutedEventArgs e)
        {
            List<UserInfo> users;
            if (server != null)
                users = server.Users;
            else
                return;

            if (users.Count <= 1) return;

            var nonAdmins = users.Where(u => !u.IsAdmin).ToList();
            if (nonAdmins.Count == 0) return;

            var user = nonAdmins[0];
            var result = MessageBox.Show($"Выгнать {user.Name}?", "Подтверждение",
                                         MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                server?.Broadcast(new Message
                {
                    Type = MessageType.Kick,
                    UserInfo = user,
                    SenderId = currentUser?.Id
                });
            }
        }

        // ==================== Window Management ====================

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
            Disconnect();
            this.Close();
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            var settingsWindow = new SettingsWindow();
            settingsWindow.Owner = this;
            settingsWindow.ShowDialog();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyboardDevice.Modifiers == ModifierKeys.Control)
            {
                switch (e.Key)
                {
                    case Key.D1:
                    case Key.NumPad1:
                        BlackMarkerButton_Click(null, null);
                        break;
                    case Key.D2:
                    case Key.NumPad2:
                        RedMarkerButton_Click(null, null);
                        break;
                    case Key.D3:
                    case Key.NumPad3:
                        GreenMarkerButton_Click(null, null);
                        break;
                    case Key.D4:
                    case Key.NumPad4:
                        BlueMarkerButton_Click(null, null);
                        break;
                    case Key.D5:
                    case Key.NumPad5:
                        EraseButton_Click(null, null);
                        break;
                    case Key.N:
                        AddNoteButton_Click(null, null);
                        break;
                    case Key.S:
                        SaveButton_Click(null, null);
                        break;
                }
            }

            if (e.KeyboardDevice.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.X)
            {
                ClearButton_Click(null, null);
            }

            if (e.Key == Key.F1)
            {
                SettingsButton_Click(null, null);
            }
        }
    }
}
