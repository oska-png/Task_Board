using System;

namespace WhiteboardApp.Models
{
    [Serializable]
    public class StrokeData
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string OwnerId { get; set; }
        public double[][] Points { get; set; }
        public string Color { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
    }
}
