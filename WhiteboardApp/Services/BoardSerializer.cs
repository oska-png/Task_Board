using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using WhiteboardApp.Models;

namespace WhiteboardApp.Services
{
    public static class BoardSerializer
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        public static void SaveAll(BoardData board)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "Whiteboard files (*.json)|*.json",
                DefaultExt = ".json",
                FileName = "whiteboard.json"
            };

            if (dialog.ShowDialog() == true)
            {
                var json = Json.Serialize(board);
                File.WriteAllText(dialog.FileName, json);
            }
        }

        public static BoardData Load()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Whiteboard files (*.json)|*.json",
                DefaultExt = ".json"
            };

            if (dialog.ShowDialog() == true)
            {
                var json = File.ReadAllText(dialog.FileName);
                return Json.Deserialize<BoardData>(json);
            }

            return null;
        }
    }
}
