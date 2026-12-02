using Service.Helpers;
using Domain.Entity;
using Repository.Repos.Interface;
using Service.GroupService.Interfaces;
using Service.Helpers.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.GroupService
{
    public class GroupServices : IGroupService
    {
        private readonly IGroupRepository _groupRepo;
        private readonly IRoomRepository _specificRoomRepo;
        private static int newId = 1;

        public GroupServices(IGroupRepository repo, IRoomRepository specificRoomRepo)
        {
            _groupRepo = repo ?? throw new ArgumentNullException(nameof(repo));
            _specificRoomRepo = specificRoomRepo ?? throw new ArgumentNullException(nameof(specificRoomRepo));
        }

        public void CreateGroup(Group newGroup)
        {
            if (newGroup is null)
            {
                throw new ArgumentNullException(nameof(newGroup));
            }

            if (newGroup.RoomId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(newGroup.RoomId), "Room Id cannot be negative or zero.");
            }

            if (string.IsNullOrWhiteSpace(newGroup.GroupName))
            {
                throw new ArgumentException("Group name cannot be empty.", nameof(newGroup));
            }

            if (string.IsNullOrWhiteSpace(newGroup.Teacher))
            {
                throw new ArgumentException("Teacher name cannot be empty.", nameof(newGroup));
            }

            if (newGroup.Teacher.Trim().Any(c => !char.IsLetter(c) && c != ' '))
            {
                throw new ArgumentException("Teacher name can only contain letters and spaces.", nameof(newGroup));
            }

            var room = _specificRoomRepo.GetById(newGroup.RoomId);
            if (room is null)
            {
                throw new NotFoundException($"Room with id {newGroup.RoomId} not found.");
            }

            var normalizedGroupName = NormalizeSpaces(newGroup.GroupName);
            var existingGroups = _groupRepo.GetAll();
            if (existingGroups != null && existingGroups.Any(g =>
                g != null &&
                !string.IsNullOrWhiteSpace(g.GroupName) &&
                NormalizeSpaces(g.GroupName).Equals(normalizedGroupName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"Group with name '{normalizedGroupName}' already exists.");
            }

            newGroup.GroupName = normalizedGroupName;
            newGroup.Teacher = NormalizeSpaces(newGroup.Teacher);
            newGroup.Id = newId++;
            newGroup.GroupRoom = room;
            _groupRepo.Create(newGroup);
        }

        public void DeleteGroup(int id)
        {
            if (id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id), "Group Id cannot be negative or zero.");
            }

            Group group = _groupRepo.GetById(id);
            if (group is null)
            {
                throw new NotFoundException($"Group with id {id} not found");
            }

            _groupRepo.Delete(group);
        }

        public void UpdateGroup(Group entity)
        {
            if (entity is null)
            {
                throw new ArgumentNullException(nameof(entity));
            }

            if (entity.Id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(entity.Id), "Group Id cannot be negative or zero.");
            }

            if (entity.RoomId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(entity.RoomId), "Room Id cannot be negative or zero.");
            }

            if (string.IsNullOrWhiteSpace(entity.GroupName))
            {
                throw new ArgumentException("Group name cannot be empty.", nameof(entity));
            }

            if (string.IsNullOrWhiteSpace(entity.Teacher))
            {
                throw new ArgumentException("Teacher name cannot be empty.", nameof(entity));
            }

            if (entity.Teacher.Trim().Any(c => !char.IsLetter(c) && c != ' '))
            {
                throw new ArgumentException("Teacher name can only contain letters and spaces.", nameof(entity));
            }

            Group group = _groupRepo.GetById(entity.Id);
            if (group is null)
            {
                throw new NotFoundException("Input not found");
            }

            var room = _specificRoomRepo.GetById(entity.RoomId);
            if (room is null)
            {
                throw new NotFoundException($"Room with id {entity.RoomId} not found.");
            }

            var normalizedGroupName = NormalizeSpaces(entity.GroupName);
            var existingGroups = _groupRepo.GetAll();
            if (existingGroups != null && existingGroups.Any(g =>
                g != null &&
                g.Id != entity.Id &&
                !string.IsNullOrWhiteSpace(g.GroupName) &&
                NormalizeSpaces(g.GroupName).Equals(normalizedGroupName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"Group with name '{normalizedGroupName}' already exists.");
            }

            group.GroupName = normalizedGroupName;
            group.Teacher = NormalizeSpaces(entity.Teacher);
            group.RoomId = entity.RoomId;
            group.GroupRoom = room;

            _groupRepo.Update(group);
        }

        public List<Group> GetAllGroups()
        {
            return _groupRepo.GetAll() ?? new List<Group>();
        }

        public Group GetGroupById(int id)
        {
            if (id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id), "Group Id cannot be negative or zero.");
            }

            return _groupRepo.GetById(id);
        }

        public List<Group> GetAllGroupsbyTeacher(string teacher)
        {
            if (string.IsNullOrWhiteSpace(teacher))
            {
                return new List<Group>();
            }

            var normalized = NormalizeSpaces(teacher);
            return _groupRepo.SearchCondition(x =>
                x != null &&
                !string.IsNullOrWhiteSpace(x.Teacher) &&
                NormalizeSpaces(x.Teacher).Equals(normalized, StringComparison.OrdinalIgnoreCase)) ?? new List<Group>();
        }

        public List<Group> GetAllGroupsbyRoomId(int roomId)
        {
            if (roomId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room Id cannot be negative or zero.");
            }

            var blRoom = _specificRoomRepo.GetById(roomId);
            if (blRoom is null)
            {
                throw new NotFoundException($"Room with room id {roomId} not found.");
            }

            var groups = _groupRepo.SearchCondition(x => x != null && x.RoomId == roomId);

            if (groups == null || groups.Count == 0)
            {
                throw new NotFoundException($"Groups with room id {roomId} not found.");
            }

            return groups;
        }

        public List<Group> SearchGroupsbyName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return GetAllGroups();
            }

            var normalized = NormalizeSpaces(name);
            return _groupRepo.SearchCondition(x =>
                x != null &&
                !string.IsNullOrWhiteSpace(x.GroupName) &&
                NormalizeSpaces(x.GroupName).Contains(normalized, StringComparison.OrdinalIgnoreCase)) ?? new List<Group>();
        }

        public List<Group> GetGroupsbyRoomName(string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName))
                throw new ArgumentException("Room name cannot be empty.", nameof(roomName));

            string normalizedRoomName = NormalizeSpaces(roomName);
            var allRooms = _specificRoomRepo.GetAll();
            var matchedRooms = allRooms?
                .Where(r => r != null && NormalizeSpaces(r.RoomName).Equals(normalizedRoomName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (matchedRooms is null || matchedRooms.Count == 0)
                throw new NotFoundException($"No room found with name '{normalizedRoomName}'.");

            var matchedRoom = matchedRooms.First();

            var allGroups = _groupRepo.GetAll();
            var filteredGroups = allGroups?
                .Where(g => g != null && g.RoomId == matchedRoom.Id)
                .ToList() ?? new List<Group>();

            if (filteredGroups.Count == 0)
                throw new NotFoundException($"No groups found in room '{matchedRoom.RoomName}'.");

            foreach (var group in filteredGroups)
            {
                group.GroupRoom = matchedRoom;
            }

            return filteredGroups;
        }

        public List<Group> GetGroupsbyTeacherandRoomId(string? teacher, int? roomId)
        {
            bool hasTeacher = !string.IsNullOrWhiteSpace(teacher);
            bool hasRoomId = roomId.HasValue;

            if (!hasTeacher && !hasRoomId)
            {
                throw new ArgumentException("At least Teacher Name or Room Id must be provided.");
            }

            if (hasTeacher && teacher!.Trim().Any(c => !char.IsLetter(c) && c != ' '))
            {
                throw new ArgumentException("Teacher name can only contain letters and spaces.", nameof(teacher));
            }

            if (hasRoomId)
            {
                if (roomId!.Value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(roomId), "Room Id cannot be negative or zero.");
                }

                Room room = _specificRoomRepo.GetById(roomId.Value);
                if (room is null)
                {
                    throw new NotFoundException($"No Room found with Id {roomId.Value}.");
                }
            }

            List<Group> allGroups = _groupRepo.GetAll();
            if (allGroups is null || allGroups.Count == 0)
            {
                return new List<Group>();
            }

            List<Group> result = new List<Group>();
            string normalizedTeacher = hasTeacher ? NormalizeSpaces(teacher!) : string.Empty;

            foreach (Group group in allGroups)
            {
                if (group is null)
                    continue;

                if (hasTeacher)
                {
                    if (string.IsNullOrWhiteSpace(group.Teacher) ||
                        !NormalizeSpaces(group.Teacher).Equals(normalizedTeacher, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }

                if (hasRoomId)
                {
                    if (group.RoomId != roomId!.Value)
                    {
                        continue;
                    }
                }

                result.Add(group);
            }

            return result;
        }

        public void DeleteAllGroups()
        {
            var groups = _groupRepo.GetAll();
            if (groups is null || groups.Count == 0)
                throw new NotFoundException("No groups found to delete.");

            _groupRepo.DeleteAll();
            newId = 1;
        }

        public List<Group> SortGroups(EnumGroupSortField sortField, EnumSortDirection direction)
        {
            List<Group> groups = _groupRepo.GetAll();
            if (groups is null || groups.Count == 0)
                throw new NotFoundException("No groups found to sort.");

            List<Room> allRooms = new List<Room>();
            try
            {
                allRooms = _specificRoomRepo.GetAll() ?? new List<Room>();
            }
            catch (NotFoundException)
            {
            }

            foreach (Group group in groups)
            {
                foreach (Room room in allRooms)
                {
                    if (room.Id == group.RoomId)
                    {
                        group.GroupRoom = room;
                        break;
                    }
                }
            }

            if (sortField == EnumGroupSortField.GroupName)
            {
                if (direction == EnumSortDirection.Ascending)
                    return groups.OrderBy(g => g.GroupName).ToList();
                else
                    return groups.OrderByDescending(g => g.GroupName).ToList();
            }
            else if (sortField == EnumGroupSortField.Teacher)
            {
                if (direction == EnumSortDirection.Ascending)
                    return groups.OrderBy(g => g.Teacher).ToList();
                else
                    return groups.OrderByDescending(g => g.Teacher).ToList();
            }
            else if (sortField == EnumGroupSortField.RoomName)
            {
                if (direction == EnumSortDirection.Ascending)
                    return groups.OrderBy(g => g.GroupRoom?.RoomName).ToList();
                else
                    return groups.OrderByDescending(g => g.GroupRoom?.RoomName).ToList();
            }
            else if (sortField == EnumGroupSortField.RoomId)
            {
                if (direction == EnumSortDirection.Ascending)
                    return groups.OrderBy(g => g.RoomId).ToList();
                else
                    return groups.OrderByDescending(g => g.RoomId).ToList();
            }

            return groups;
        }

        private static string NormalizeSpaces(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            return string.Join(" ", input.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}