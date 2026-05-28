using System;

namespace WhiteboardApp.Models
{
    [Serializable]
    public class UserInfo
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; }
        public bool IsAdmin { get; set; }
    }
}
