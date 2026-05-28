using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using WhiteboardApp.Models;

namespace WhiteboardApp.Network
{
    public class Server : IDisposable
    {
        private TcpListener listener;
        private readonly List<ClientHandler> clients = new List<ClientHandler>();
        private bool running;
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        public List<UserInfo> Users { get; } = new List<UserInfo>();
        public BoardData Board { get; private set; }
        public string LocalIP { get; private set; }

        public event Action<UserInfo> OnUserJoined;
        public event Action<string> OnUserLeft;
        public event Action<Message> OnMessageReceived;

        public void Start()
        {
            LocalIP = GetLocalIP();
            listener = new TcpListener(IPAddress.Any, 9999);
            listener.Start();
            running = true;

            Board = new BoardData { Name = "Доска 1" };

            Task.Run(() => AcceptClients());
        }

        private string GetLocalIP()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                    return ip.ToString();
            return "127.0.0.1";
        }

        private async Task AcceptClients()
        {
            while (running)
            {
                try
                {
                    var tcpClient = await listener.AcceptTcpClientAsync();
                    var handler = new ClientHandler(tcpClient, this);
                    lock (clients)
                        clients.Add(handler);
                    _ = handler.HandleAsync();
                }
                catch { }
            }
        }

        public void Broadcast(Message msg, string excludeId = null)
        {
            var json = Json.Serialize(msg);
            var data = Encoding.UTF8.GetBytes(json + "\n");

            lock (clients)
            {
                foreach (var c in clients)
                {
                    if (c.UserId != excludeId)
                        c.Send(data);
                }
            }
        }

        public void SendTo(string userId, Message msg)
        {
            var json = Json.Serialize(msg);
            var data = Encoding.UTF8.GetBytes(json + "\n");

            lock (clients)
            {
                foreach (var c in clients)
                {
                    if (c.UserId == userId)
                    {
                        c.Send(data);
                        break;
                    }
                }
            }
        }

        public void RemoveClient(string userId)
        {
            lock (clients)
                clients.RemoveAll(c => c.UserId == userId);
            lock (Users)
                Users.RemoveAll(u => u.Id == userId);
        }

        public void Dispose()
        {
            running = false;
            listener?.Stop();
            lock (clients)
            {
                foreach (var c in clients)
                    c.Dispose();
                clients.Clear();
            }
        }

        private class ClientHandler : IDisposable
        {
            private readonly TcpClient tcpClient;
            private readonly Server server;
            private NetworkStream stream;
            public string UserId { get; private set; }

            public ClientHandler(TcpClient client, Server srv)
            {
                tcpClient = client;
                server = srv;
            }

            public async Task HandleAsync()
            {
                try
                {
                    stream = tcpClient.GetStream();
                    var reader = new StreamReader(stream, Encoding.UTF8);

                    while (true)
                    {
                        var line = await reader.ReadLineAsync();
                        if (line == null) break;

                        var msg = Json.Deserialize<Message>(line);

                        await Application.Current.Dispatcher.InvokeAsync(() => ProcessMessage(msg));
                    }
                }
                catch { }
                finally
                {
                    if (UserId != null)
                    {
                        server.RemoveClient(UserId);
                        server.OnUserLeft?.Invoke(UserId);
                        server.Broadcast(new Message
                        {
                            Type = MessageType.UserLeft,
                            UserInfo = new UserInfo { Id = UserId }
                        });
                    }
                    Dispose();
                }
            }

            private void ProcessMessage(Message msg)
            {
                switch (msg.Type)
                {
                    case MessageType.Join:
                        var user = new UserInfo { Name = msg.UserName };
                        lock (server.Users)
                        {
                            user.IsAdmin = server.Users.Count == 0;
                            server.Users.Add(user);
                        }
                        UserId = user.Id;

                        server.SendTo(user.Id, new Message
                        {
                            Type = MessageType.JoinAccepted,
                            UserId = user.Id,
                            IsAdmin = user.IsAdmin,
                            Users = new List<UserInfo>(server.Users),
                            Boards = new List<BoardData> { server.Board }
                        });

                        server.Broadcast(new Message
                        {
                            Type = MessageType.UserJoined,
                            UserInfo = user
                        }, user.Id);

                        server.OnUserJoined?.Invoke(user);
                        break;

                    default:
                        msg.SenderId = UserId;

                        if (msg.Type == MessageType.Kick && msg.UserInfo != null)
                        {
                            server.SendTo(msg.UserInfo.Id, msg);
                            server.Broadcast(new Message
                            {
                                Type = MessageType.UserLeft,
                                UserInfo = new UserInfo { Id = msg.UserInfo.Id }
                            });
                            server.RemoveClient(msg.UserInfo.Id);
                            break;
                        }

                        if (msg.Type == MessageType.ClearUserContent)
                            msg.OwnerId = UserId;

                        server.Broadcast(msg, UserId);
                        break;
                }

                server.OnMessageReceived?.Invoke(msg);
            }

            public void Send(byte[] data)
            {
                try { stream?.Write(data, 0, data.Length); }
                catch { }
            }

            public void Dispose()
            {
                stream?.Dispose();
                tcpClient?.Dispose();
            }
        }
    }
}
