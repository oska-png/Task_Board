using System.Collections.Generic;
using WhiteboardApp.Models;

namespace WhiteboardApp.Network
{
    public enum MessageType
    {
        Join,
        JoinAccepted,
        UserJoined,
        UserLeft,
        Kick,
        StrokeAdd,
        StrokeRemove,
        StickyNoteAdd,
        StickyNoteMove,
        StickyNoteEdit,
        StickyNoteRemove,
        CursorMove,
        ClearUserContent,
    }

    public class Message
    {
        public MessageType Type { get; set; }

        // Join
        public string UserName { get; set; }

        // JoinAccepted
        public string UserId { get; set; }
        public bool IsAdmin { get; set; }
        public List<UserInfo> Users { get; set; }
        public List<BoardData> Boards { get; set; }

        // UserJoined / UserLeft / Kick
        public UserInfo UserInfo { get; set; }

        // StrokeAdd
        public StrokeData StrokeData { get; set; }
        public string BoardId { get; set; }

        // StrokeRemove
        public string StrokeId { get; set; }

        // StickyNoteAdd
        public StickyNoteData StickyNoteData { get; set; }

        // StickyNoteMove
        public string NoteId { get; set; }
        public double NoteLeft { get; set; }
        public double NoteTop { get; set; }

        // StickyNoteEdit
        public string NoteHeader { get; set; }
        public string NoteText { get; set; }

        // CursorMove
        public double CursorX { get; set; }
        public double CursorY { get; set; }

        // ClearUserContent
        public string OwnerId { get; set; }

        // General
        public string SenderId { get; set; }
    }
}
