using Service.Helpers;
using Domain.Entity;
using Repository.Repos;
using Repository.Repos.Interface;
using Service.Helpers.Exceptions;
using Service.RoomService.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.RoomService
{
    public class RoomServices : IRoomService
    {
        private readonly IRoomRepository _roomRepo;
        private readonly IGroupRepository _groupRepo;
        private static int _idCounter = 1;

        public RoomServices(IRoomRepository repo, IGroupRepository groupRepo)
        {
            _roomRepo = repo ?? throw new ArgumentNullException(nameof(repo));
            _groupRepo = groupRepo ?? throw new ArgumentNullException(nameof(groupRepo));
        }

        public void CreateRoom(Room newRoom)
        {
            if (newRoom is null)
            {
                throw new ArgumentNullException(nameof(newRoom));
            }

            if (string.IsNullOrWhiteSpace(newRoom.RoomName))
            {
                throw new ArgumentException("Room name cannot be empty.", nameof(newRoom));
            }

            if (newRoom.RoomName.Trim().Any(c => !char.IsLetter(c) && c != ' '))
            {
                throw new ArgumentException("Room name can only contain letters and spaces.");
            }

            if (newRoom.Capacity < 1 || newRoom.Capacity > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(newRoom.Capacity), "Capacity must be between 1 and 100.");
            }

            if (newRoom.Floor < -5 || newRoom.Floor > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(newRoom.Floor), "Floor must be between -5 and 100.");
            }

            string normalizedName = NormalizeSpaces(newRoom.RoomName);
            List<Room> rooms = _roomRepo.GetAll() ?? new List<Room>();

            bool nameExists = rooms.Any(r =>
                r != null &&
                !string.IsNullOrWhiteSpace(r.RoomName) &&
                string.Equals(NormalizeSpaces(r.RoomName), normalizedName, StringComparison.OrdinalIgnoreCase));

            if (nameExists)
            {
                throw new NotFoundException($"Room with name '{normalizedName}' already exists.");
            }

            newRoom.RoomName = normalizedName;
            newRoom.Id = _idCounter++;
            _roomRepo.Create(newRoom);
        }

        public void DeleteRoom(int id)
        {
            if (id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id), "Room Id cannot be negative or zero.");
            }

            Room room = _roomRepo.GetById(id);
            if (room is null)
            {
                throw new NotFoundException($"No room found with Id {id}.");
            }

            _roomRepo.Delete(room);
        }

        public List<Room> GetAllRooms()
        {
            return _roomRepo.GetAll() ?? new List<Room>();
        }

        public Room GetRoomById(int id)
        {
            if (id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id), "Room Id cannot be negative or zero.");
            }

            return _roomRepo.GetById(id);
        }

        public List<Room> GetRoomsByCapacity(int cap)
        {
            if (cap <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cap), "Capacity must be greater than zero.");
            }

            return _roomRepo.SearchCondition(x =>
                x != null &&
                x.Capacity == cap) ?? new List<Room>();
        }

        public List<Room> GetRoomsByFloor(int floor)
        {
            return _roomRepo.SearchCondition(x =>
                x != null &&
                x.Floor == floor) ?? new List<Room>();
        }

        public List<Room> GetRoomsByNameOrFloor(string cond, string input)
        {
            if (string.IsNullOrWhiteSpace(cond) || string.IsNullOrWhiteSpace(input))
            {
                return new List<Room>();
            }

            string normalizedCond = cond.Trim();
            string normalizedInput = NormalizeSpaces(input);

            if (string.Equals("Name", normalizedCond, StringComparison.OrdinalIgnoreCase))
            {
                return _roomRepo.SearchCondition(x =>
                    x != null &&
                    x.RoomName != null &&
                    NormalizeSpaces(x.RoomName).Contains(normalizedInput, StringComparison.OrdinalIgnoreCase)) ?? new List<Room>();
            }

            if (string.Equals("Floor", normalizedCond, StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(normalizedInput, out int floor))
                {
                    List<Room> list = _roomRepo.SearchCondition(x =>
                        x != null &&
                        x.Floor == floor);

                    if (list is null)
                    {
                        throw new NotFoundException("Input Not Found");
                    }

                    return list;
                }

                return new List<Room>();
            }

            return new List<Room>();
        }

        public List<Room> SearchRoomsByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return GetAllRooms();
            }

            string normalized = NormalizeSpaces(name);

            return _roomRepo.SearchCondition(x =>
                x != null &&
                x.RoomName != null &&
                NormalizeSpaces(x.RoomName).Contains(normalized, StringComparison.OrdinalIgnoreCase)) ?? new List<Room>();
        }

        public void UpdateRoom(Room updatedRoom)
        {
            if (updatedRoom is null)
            {
                throw new ArgumentNullException(nameof(updatedRoom));
            }

            if (updatedRoom.Id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(updatedRoom.Id), "Room Id cannot be negative or zero.");
            }

            if (updatedRoom.Capacity < 1 || updatedRoom.Capacity > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(updatedRoom.Capacity), "Capacity must be between 1 and 100.");
            }

            if (updatedRoom.Floor < -5 || updatedRoom.Floor > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(updatedRoom.Floor), "Floor must be between -5 and 100.");
            }

            Room existingRoom = _roomRepo.GetById(updatedRoom.Id);
            if (existingRoom is null)
            {
                throw new NotFoundException($"No room found with Id {updatedRoom.Id}.");
            }

            if (string.IsNullOrWhiteSpace(updatedRoom.RoomName))
            {
                throw new ArgumentException("Room name cannot be empty.", nameof(updatedRoom));
            }

            if (updatedRoom.RoomName.Trim().Any(c => !char.IsLetter(c) && c != ' '))
            {
                throw new ArgumentException("Room name can only contain letters and spaces.");
            }

            string normalizedName = NormalizeSpaces(updatedRoom.RoomName);
            List<Room> rooms = _roomRepo.GetAll() ?? new List<Room>();

            bool nameExists = rooms.Any(r =>
                r != null &&
                r.Id != updatedRoom.Id &&
                !string.IsNullOrWhiteSpace(r.RoomName) &&
                string.Equals(NormalizeSpaces(r.RoomName), normalizedName, StringComparison.OrdinalIgnoreCase));

            if (nameExists)
            {
                throw new NotFoundException($"Room with name '{normalizedName}' already exists.");
            }

            updatedRoom.RoomName = normalizedName;
            _roomRepo.Update(updatedRoom);
        }

        public List<Group> GetRoomWithGroupsByRoomId(int roomId)
        {
            if (roomId <= 0)
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room Id must be greater than 0.");

            Room room = GetRoomById(roomId);
            if (room is null)
                throw new NotFoundException($"No room found with Id {roomId}.");

            List<Group> groups = new List<Group>();
            try
            {
                var allGroups = _groupRepo.GetAll();
                if (allGroups != null)
                {
                    groups = allGroups.Where(g => g != null && g.RoomId == roomId).ToList();
                }
            }
            catch (NotFoundException)
            {
                // No groups in room
            }

            foreach (var group in groups)
            {
                group.GroupRoom = room;
            }

            return groups;
        }

        public void DeleteAllRooms()
        {
            var rooms = _roomRepo.GetAll();
            if (rooms is null || rooms.Count == 0)
                throw new NotFoundException("No rooms found to delete.");

            try
            {
                var groups = _groupRepo.GetAll();
                if (groups != null && groups.Count > 0)
                {
                    _groupRepo.DeleteAll();
                }
            }
            catch (NotFoundException)
            {
            }

            _roomRepo.DeleteAll();
            _idCounter = 1;
        }

        public List<Room> SortRooms(EnumRoomSortField sortField, EnumSortDirection direction)
        {
            List<Room> rooms = _roomRepo.GetAll();
            if (rooms is null || rooms.Count == 0)
                throw new NotFoundException("No rooms found to sort.");

            List<Group> allGroups = new List<Group>();
            if (sortField == EnumRoomSortField.GroupCount)
            {
                try
                {
                    allGroups = _groupRepo.GetAll() ?? new List<Group>();
                }
                catch (NotFoundException)
                {
                    // If there is no groups , Room 0
                }
            }

            if (sortField == EnumRoomSortField.RoomName)
            {
                if (direction == EnumSortDirection.Ascending)
                    return rooms.OrderBy(r => r.RoomName).ToList();
                else
                    return rooms.OrderByDescending(r => r.RoomName).ToList();
            }
            else if (sortField == EnumRoomSortField.Capacity)
            {
                if (direction == EnumSortDirection.Ascending)
                    return rooms.OrderBy(r => r.Capacity).ToList();
                else
                    return rooms.OrderByDescending(r => r.Capacity).ToList();
            }
            else if (sortField == EnumRoomSortField.Floor)
            {
                if (direction == EnumSortDirection.Ascending)
                    return rooms.OrderBy(r => r.Floor).ToList();
                else
                    return rooms.OrderByDescending(r => r.Floor).ToList();
            }
            else if (sortField == EnumRoomSortField.GroupCount)
            {
                if (direction == EnumSortDirection.Ascending)
                    return rooms.OrderBy(r => allGroups.Count(g => g != null && g.RoomId == r.Id)).ToList();
                else
                    return rooms.OrderByDescending(r => allGroups.Count(g => g != null && g.RoomId == r.Id)).ToList();
            }

            return rooms;
        }

        private static string NormalizeSpaces(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            return string.Join(" ", input.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}