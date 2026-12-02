using System;
using System.Collections.Generic;
using System.Text;

namespace Classroom_Management_C__Mini_Project.Helpers.Enums
{
    public enum EnumGroup
    {
        Exit,
        Create,
        Update,
        Delete,
        GetAll,
        ById,
        ByTeacher,
        ByRoomId,
        ByName,
        GroupsByRoomName,
        GroupsByTeacherAndRoomId,
        DeleteAll = 11,
        Sort = 12,
    }
}
