using Domain.Entity;
using Repository.Repos.Interface;
using Service.Helpers.Exceptions;
using Service.RoomService.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;
using System.Xml.Linq;

namespace Service.RoomService
{
    public class RoomServices : IRoomService
    {
        private readonly IRoomRepository _repo;
        private static int newId = 0;

        public RoomServices(IRoomRepository repo)
        {
            _repo = repo;
        }

        public void CreateRoom(Room newRoom)
        {
            newRoom.Id = newId++;
            _repo.Create(newRoom);
        }

        public void DeleteRoom(int id)
        {
            Room room = _repo.GetById(id);
            if (room is null) throw new NotFoundException("Input Not Found");
            _repo.Delete(room);
        }

        public List<Room> GetAllRooms()
        {
            return _repo.GetAll();
        }

        public Room GetRoomById(int id)
        {
            return _repo.GetById(id);
        }

        public List<Room> GetRoomsByCapacity(int cap)
        {
            return _repo.SearchCondition(x => x.Capacity >= cap - 2 && x.Capacity <= cap + 2);
        }

        public List<Room> GetRoomsByFloor(int floor)
        {
            return _repo.SearchCondition(x => x.Floor == floor);
        }

        public List<Room> GetRoomsByNameOrFloor(string cond, string input)
        {
            var normalizedCond = cond.Trim();

            if (string.Equals("Name", normalizedCond, StringComparison.OrdinalIgnoreCase))
            {
                var normalizedName = input.Trim();
                return _repo.SearchCondition(x =>
                    x.RoomName != null &&
                    x.RoomName.Contains(normalizedName, StringComparison.OrdinalIgnoreCase));
            }
            else if (string.Equals("Floor", normalizedCond, StringComparison.OrdinalIgnoreCase))
            {
                bool res = int.TryParse(input.Trim(), out int floor);
                if (res)
                {
                    List<Room> list = _repo.SearchCondition(x => x.Floor == floor);
                    if (list is null) throw new NotFoundException("Input Not Found");
                    return list;
                }
                else
                {
                    return new List<Room>();
                }
            }
            else
            {
                return new List<Room>();
            }
        }

        public List<Room> SearchRoomsByName(string name)
        {
            var normalized = name.Trim();
            return _repo.SearchCondition(x =>
                x.RoomName != null &&
                x.RoomName.Contains(normalized, StringComparison.OrdinalIgnoreCase));
        }

        public void UpdateRoom(Room entity)
        {
            Room room = _repo.GetById(entity.Id);
            if (room is null) throw new NotFoundException("Input not found");

            room.RoomName = entity.RoomName;
            room.Capacity = entity.Capacity;
            room.Floor = entity.Floor;

            _repo.Update(room);
        }
    }
}
