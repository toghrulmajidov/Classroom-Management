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

        public RoomServices(IRoomRepository repo)
        {
            _repo = repo;
        }

        public void CreateRoom(Room newRoom)
        {
            List<Room> rooms = _repo.GetAll();

            bool nameExists = rooms.Any(r =>
                !string.IsNullOrWhiteSpace(r.RoomName) &&
                string.Equals(r.RoomName.Trim(), newRoom.RoomName.Trim(), StringComparison.OrdinalIgnoreCase));

            if (nameExists)
            {
                throw new NotFoundException($"Room with name '{newRoom.RoomName.Trim()}' already exists.");
            }

            int nextId = 0;
            foreach (var item in rooms)
            {
                if (item.Id >= nextId)
                {
                    nextId = item.Id + 1;
                }
            }

            newRoom.Id = nextId;
            _repo.Create(newRoom);
        }

        public void DeleteRoom(int id)
        {
            Room room = _repo.GetById(id);
            if (room is null) throw new NotFoundException("Input Not Found");

            _repo.Delete(room);

            List<Room> rooms = _repo.GetAll();
            for (int i = 0; i < rooms.Count; i++)
            {
                rooms[i].Id = i;
                _repo.Update(rooms[i]);
            }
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

        public void UpdateRoom(Room updatedRoom)
        {
            List<Room> rooms = _repo.GetAll();

            bool nameExists = rooms.Any(r =>
                r.Id != updatedRoom.Id &&
                !string.IsNullOrWhiteSpace(r.RoomName) &&
                string.Equals(r.RoomName.Trim(), updatedRoom.RoomName.Trim(), StringComparison.OrdinalIgnoreCase));

            if (nameExists)
            {
                throw new NotFoundException($"Room with name '{updatedRoom.RoomName.Trim()}' already exists.");
            }

            _repo.Update(updatedRoom);
        }
    }
}