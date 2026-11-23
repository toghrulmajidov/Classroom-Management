using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entity
{
    public class Group : BaseEntity
    {
        public string GroupName { get; set; }
        public string Teacher { get; set; }
        public int RoomId { get; set; }
        public Room GroupRoom { get; set; }
    }
}
