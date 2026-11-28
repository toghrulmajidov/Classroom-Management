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
        private static int newId = 0;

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

            if (newGroup.RoomId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(newGroup.RoomId), "Room Id cannot be negative.");
            }

            if (string.IsNullOrWhiteSpace(newGroup.GroupName))
            {
                throw new ArgumentException("Group name cannot be empty.", nameof(newGroup));
            }

            if (string.IsNullOrWhiteSpace(newGroup.Teacher))
            {
                throw new ArgumentException("Teacher name cannot be empty.", nameof(newGroup));
            }

            var room = _specificRoomRepo.GetById(newGroup.RoomId);
            if (room is null)
            {
                throw new NotFoundException($"Room with id {newGroup.RoomId} not found.");
            }

            newGroup.GroupName = newGroup.GroupName.Trim();
            newGroup.Teacher = newGroup.Teacher.Trim();
            newGroup.Id = newId++;
            newGroup.GroupRoom = room;
            _groupRepo.Create(newGroup);
        }

        public void DeleteGroup(int id)
        {
            if (id < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id), "Group Id cannot be negative.");
            }

            Group group = _groupRepo.GetById(id);
            if (group is null)
            {
                throw new NotFoundException("Input Not Found");
            }

            _groupRepo.Delete(group);
        }

        public void UpdateGroup(Group entity)
        {
            if (entity is null)
            {
                throw new ArgumentNullException(nameof(entity));
            }

            if (entity.Id < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(entity.Id), "Group Id cannot be negative.");
            }

            if (entity.RoomId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(entity.RoomId), "Room Id cannot be negative.");
            }

            if (string.IsNullOrWhiteSpace(entity.GroupName))
            {
                throw new ArgumentException("Group name cannot be empty.", nameof(entity));
            }

            if (string.IsNullOrWhiteSpace(entity.Teacher))
            {
                throw new ArgumentException("Teacher name cannot be empty.", nameof(entity));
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
            if (id < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id), "Group Id cannot be negative.");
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
            if (roomId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room Id cannot be negative.");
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
                return new List<Group>();
            }

            var normalized = name.Trim();
            return _groupRepo.SearchCondition(x =>
                x != null &&
                !string.IsNullOrWhiteSpace(x.GroupName) &&
                x.GroupName.Trim().Contains(normalized, StringComparison.OrdinalIgnoreCase)) ?? new List<Group>();
        }

        public List<Group> GetRoomWithGroups(int roomId)
        {
            if (roomId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room Id cannot be negative.");
            }

            Room room = _specificRoomRepo.GetById(roomId);
            if (room is null)
            {
                throw new NotFoundException($"No Room found with Id {roomId}.");
            }

            List<Group> allGroups = _groupRepo.GetAll();
            if (allGroups is null || allGroups.Count == 0)
            {
                return new List<Group>();
            }

            List<Group> groupsInRoom = allGroups
                .Where(g => g != null && g.RoomId == roomId)
                .ToList();

            return groupsInRoom;
        }

        public List<Group> GetGroupsbyRoomName()
        {
            var groups = _groupRepo.GetAll();
            return groups?.Where(g => g != null).ToList() ?? new List<Group>();
        }

        public List<Group> GetGroupsbyTeacherandRoomId(string teacher, int roomId)
        {
            if (roomId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room Id cannot be negative.");
            }

            if (string.IsNullOrWhiteSpace(teacher))
            {
                return new List<Group>();
            }

            var normalized = teacher.Trim();
            return _groupRepo.SearchCondition(x =>
                x != null &&
                !string.IsNullOrWhiteSpace(x.Teacher) &&
                x.Teacher.Trim().Equals(normalized, StringComparison.OrdinalIgnoreCase) &&
                x.RoomId == roomId) ?? new List<Group>();
        }
    }
}