using System;
using System.Collections.Generic;

namespace WhiteboardApp.Models
{
    [Serializable]
    public class BoardData
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = "Новая доска";
        public List<StrokeData> Strokes { get; set; } = new List<StrokeData>();
        public List<StickyNoteData> StickyNotes { get; set; } = new List<StickyNoteData>();
    }
}
