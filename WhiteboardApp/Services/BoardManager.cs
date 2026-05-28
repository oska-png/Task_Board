using WhiteboardApp.Models;

namespace WhiteboardApp.Services
{
    public class BoardManager
    {
        public BoardData ActiveBoard { get; set; }

        public void CreateBoard(string name = null)
        {
            ActiveBoard = new BoardData
            {
                Name = name ?? "WhiteBoard"
            };
        }

        public void Clear()
        {
            ActiveBoard = null;
        }
    }
}
