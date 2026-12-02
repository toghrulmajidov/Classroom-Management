using Service.Helpers;
using Domain.Entity;
using System;
using System.Collections.Generic;
using System.Text;

namespace Service.RoomService.Interfaces
{
    public interface IRoomService
    {
        void CreateRoom(Room newRoom);
        void DeleteRoom(int id);
        void UpdateRoom(Room entity);
        List<Room> GetAllRooms();
        Room GetRoomById(int id);
        List<Room> GetRoomsByFloor(int floor);
        List<Room> GetRoomsByCapacity(int cap);
        List<Room> SearchRoomsByName(string name);
        List<Room> GetRoomsByNameOrFloor(string cond , string input);
        List<Group> GetRoomWithGroupsByRoomId(int roomId);
        void DeleteAllRooms();
        List<Room> SortRooms(EnumRoomSortField sortField, EnumSortDirection direction);
    }
}
