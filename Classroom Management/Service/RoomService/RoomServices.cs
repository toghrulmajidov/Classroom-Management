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

        public Room GetRoomByGroup(Group group)
        {
            throw new NotImplementedException();
        }

        public Room GetRoomById(int id)
        {
            return _repo.GetById(id);
        }

        public List<Room> GetRoomsByCapacity(int cap)
        {
            return _repo.SearchCondition(x => x.Capacity == cap || x.Capacity > cap - 2 || x.Capacity < cap + 2);
        }

        public List<Room> GetRoomsByFloor(int floor)
        {
            return _repo.SearchCondition(x => x.Floor == floor);
        }

        public List<Room> GetRoomsByNameOrFloor(string cond, string input)
        {
            if (string.Equals("Name", cond.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return _repo.SearchCondition(x => x.RoomName.Equals(input.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            else if (string.Equals("Floor", cond.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                bool res = int.TryParse(input, out int floor);
                if (res)
                {
                    List<Room> list = _repo.SearchCondition(x => x.Floor == floor);
                    if (list is null) throw new NotFoundException("Input Not Found");
                    return list;
                }
                else
                {
                    return null;
                }
            }
            else
            {
                return null;
            }
        }

        public List<Room> SearchRoomsByName(string name)
        {
            return _repo.SearchCondition(x => x.RoomName.Contains(name.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public void UpdateRoom(Room entity)
        {
            Room room = _repo.GetById(entity.Id);
            if (room is null) throw new NotFoundException("Input not found");
            _repo.Update(room);
        }
    }
}
