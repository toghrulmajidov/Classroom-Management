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

            var normalizedGroupName = newGroup.GroupName.Trim();
            var existingGroups = _groupRepo.GetAll();
            if (existingGroups != null && existingGroups.Any(g =>
                g != null &&
                !string.IsNullOrWhiteSpace(g.GroupName) &&
                g.GroupName.Trim().Equals(normalizedGroupName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"Group with name '{normalizedGroupName}' already exists.");
            }


            newGroup.GroupName = newGroup.GroupName.Trim();
            newGroup.Teacher = newGroup.Teacher.Trim();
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

            var normalizedGroupName = entity.GroupName.Trim();
            var existingGroups = _groupRepo.GetAll();
            if (existingGroups != null && existingGroups.Any(g =>
                g != null &&
                g.Id != entity.Id &&
                !string.IsNullOrWhiteSpace(g.GroupName) &&
                g.GroupName.Trim().Equals(normalizedGroupName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"Group with name '{normalizedGroupName}' already exists.");
            }

            group.GroupName = entity.GroupName.Trim();
            group.Teacher = entity.Teacher.Trim();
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

            var normalized = teacher.Trim();
            return _groupRepo.SearchCondition(x =>
                x != null &&
                !string.IsNullOrWhiteSpace(x.Teacher) &&
                x.Teacher.Trim().Equals(normalized, StringComparison.OrdinalIgnoreCase)) ?? new List<Group>();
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

            var normalized = name.Trim();
            return _groupRepo.SearchCondition(x =>
                x != null &&
                !string.IsNullOrWhiteSpace(x.GroupName) &&
                x.GroupName.Trim().Contains(normalized, StringComparison.OrdinalIgnoreCase)) ?? new List<Group>();
        }


        public List<Group> GetGroupsbyRoomName(string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName))
                throw new ArgumentException("Room name cannot be empty.", nameof(roomName));

            var allRooms = _specificRoomRepo.GetAll();
            var matchedRooms = allRooms?
                .Where(r => r != null && r.RoomName.Equals(roomName.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (matchedRooms is null || matchedRooms.Count == 0)
                throw new NotFoundException($"No room found with name '{roomName.Trim()}'.");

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

            var allGroups = _groupRepo.GetAll();
            if (allGroups is null || allGroups.Count == 0)
            {
                return new List<Group>();
            }

            IEnumerable<Group> query = allGroups.Where(g => g != null);

            if (hasTeacher)
            {
                string normalizedTeacher = teacher!.Trim();
                query = query.Where(g =>
                    !string.IsNullOrWhiteSpace(g.Teacher) &&
                    g.Teacher.Trim().Equals(normalizedTeacher, StringComparison.OrdinalIgnoreCase));
            }

            if (hasRoomId)
            {
                query = query.Where(g => g.RoomId == roomId!.Value);
            }

            return query.ToList();
        }
        public void DeleteAllGroups()
        {
            var groups = _groupRepo.GetAll();
            if (groups is null || groups.Count == 0)
                throw new NotFoundException("No groups found to delete.");

            _groupRepo.DeleteAll();
        }
    }
}