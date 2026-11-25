using Domain.Entity;
using Repository.Repos.Interface;
using Service.Helpers.Exceptions;
using Service.RoomService.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace Service.RoomService
{
    public class RoomServices : IRoomService
    {
        private readonly IRoomRepository _roomRepo;
        private static int _idCounter = 0;

        public RoomServices(IRoomRepository repo)
        {
            _roomRepo = repo;
        }

        public void CreateRoom(Room newRoom)
        {
            List<Room> rooms = _roomRepo.GetAll();

            bool nameExists = rooms.Any(r =>
                !string.IsNullOrWhiteSpace(r.RoomName) &&
                string.Equals(r.RoomName.Trim(), newRoom.RoomName.Trim(), StringComparison.OrdinalIgnoreCase));

            if (nameExists)
            {
                throw new NotFoundException($"Room with name '{newRoom.RoomName.Trim()}' already exists.");
            }

            newRoom.Id = _idCounter++;
            _roomRepo.Create(newRoom);
        }

        public void DeleteRoom(int id)
        {
            Room room = _roomRepo.GetById(id);
            if (room is null) throw new NotFoundException("Input Not Found");

            _roomRepo.Delete(room);
        }

        public List<Room> GetAllRooms()
        {
            return _roomRepo.GetAll();
        }

        public Room GetRoomById(int id)
        {
            return _roomRepo.GetById(id);
        }

        public List<Room> GetRoomsByCapacity(int cap)
        {
            return _roomRepo.SearchCondition(x => x.Capacity >= cap - 2 && x.Capacity <= cap + 2);
        }

        public List<Room> GetRoomsByFloor(int floor)
        {
            return _roomRepo.SearchCondition(x => x.Floor == floor);
        }

        public List<Room> GetRoomsByNameOrFloor(string cond, string input)
        {
            var normalizedCond = cond.Trim();

            if (string.Equals("Name", normalizedCond, StringComparison.OrdinalIgnoreCase))
            {
                var normalizedName = input.Trim();
                return _roomRepo.SearchCondition(x =>
                    x.RoomName != null &&
                    x.RoomName.Contains(normalizedName, StringComparison.OrdinalIgnoreCase));
            }
            else if (string.Equals("Floor", normalizedCond, StringComparison.OrdinalIgnoreCase))
            {
                bool res = int.TryParse(input.Trim(), out int floor);
                if (res)
                {
                    List<Room> list = _roomRepo.SearchCondition(x => x.Floor == floor);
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
            return _roomRepo.SearchCondition(x =>
                x.RoomName != null &&
                x.RoomName.Contains(normalized, StringComparison.OrdinalIgnoreCase));
        }

        public void UpdateRoom(Room updatedRoom)
        {
            List<Room> rooms = _roomRepo.GetAll();

            bool nameExists = rooms.Any(r =>
                r.Id != updatedRoom.Id &&
                !string.IsNullOrWhiteSpace(r.RoomName) &&
                string.Equals(r.RoomName.Trim(), updatedRoom.RoomName.Trim(), StringComparison.OrdinalIgnoreCase));

            if (nameExists)
            {
                throw new NotFoundException($"Room with name '{updatedRoom.RoomName.Trim()}' already exists.");
            }

            _roomRepo.Update(updatedRoom);
        }
    }
}