using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using WhiteboardApp.Models;

namespace WhiteboardApp.Network
{
    public class Client : IDisposable
    {
        private TcpClient tcpClient;
        private NetworkStream stream;
        private bool connected;
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        public string UserId { get; private set; }
        public bool IsAdmin { get; private set; }

        public event Action<Message> OnMessageReceived;
        public event Action OnDisconnected;

        public async Task ConnectAsync(string ip)
        {
            try
            {
                tcpClient = new TcpClient();
                await tcpClient.ConnectAsync(ip, 9999);
                stream = tcpClient.GetStream();
                connected = true;

                _ = ReceiveLoopAsync();
            }
            catch (Exception ex)
            {
                throw new Exception($"Не удалось подключиться к {ip}:9999 — {ex.Message}");
            }
        }

        public void Send(Message msg)
        {
            if (!connected) return;
            try
            {
                var json = Json.Serialize(msg);
                var data = Encoding.UTF8.GetBytes(json + "\n");
                stream.Write(data, 0, data.Length);
            }
            catch { }
        }

        private async Task ReceiveLoopAsync()
        {
            try
            {
                var reader = new StreamReader(stream, Encoding.UTF8);
                while (connected)
                {
                    var line = await reader.ReadLineAsync();
                    if (line == null) break;

                    var msg = Json.Deserialize<Message>(line);

                    await Application.Current.Dispatcher.InvokeAsync(() =>
                    {
                        OnMessageReceived?.Invoke(msg);
                    });
                }
            }
            catch { }
            finally
            {
                connected = false;
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    OnDisconnected?.Invoke();
                });
            }
        }

        public void Dispose()
        {
            connected = false;
            stream?.Dispose();
            tcpClient?.Dispose();
        }
    }
}
