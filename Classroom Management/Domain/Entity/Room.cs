using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entity
{
    public class Room : BaseEntity
    {
        public string RoomName { get; set; }
        public int Capacity { get; set; }
        public int Floor { get; set; }

    }
}
