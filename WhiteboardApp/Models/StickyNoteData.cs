using System;

namespace WhiteboardApp.Models
{
    [Serializable]
    public class StickyNoteData
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string OwnerId { get; set; }
        public double Left { get; set; }
        public double Top { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public string Header { get; set; }
        public string Text { get; set; }
        public string BackgroundColor { get; set; }
        public string BorderColor { get; set; }
    }
}
