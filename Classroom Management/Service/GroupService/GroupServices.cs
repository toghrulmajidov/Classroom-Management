using Domain.Entity;
using Repository.Repos;
using Repository.Repos.Interface;
using Service.GroupService.Interfaces;
using Service.Helpers.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;


namespace Service.GroupService
{
    public class GroupServices : IGroupService
    {
        private readonly IGroupRepository _groupRepo;
        private readonly IRoomRepository _specificRoomRepo;
        private static int newId = 0;

        public GroupServices(IGroupRepository repo, IRoomRepository specificRoomRepo)
        {
            _groupRepo = repo;
            _specificRoomRepo = specificRoomRepo;
        }

        public void CreateGroup(Group newGroup)
        {
            var room = _specificRoomRepo.GetById(newGroup.RoomId);
            if (room is null)
                throw new NotFoundException($"Room with id {newGroup.RoomId} not found.");

            newGroup.Id = newId++;
            newGroup.GroupRoom = room;
            _groupRepo.Create(newGroup);
        }

        public void DeleteGroup(int id)
        {
            Group group = _groupRepo.GetById(id);
            if (group is null) 
                throw new NotFoundException("Input Not Found");
            _groupRepo.Delete(group);
        }

        public void UpdateGroup(Group entity)
        {
            Group group = _groupRepo.GetById(entity.Id);
            if (group is null)
                throw new NotFoundException("Input not found");

            var room = _specificRoomRepo.GetById(entity.RoomId);
            if (room is null)
                throw new NotFoundException($"Room with id {entity.RoomId} not found.");

            group.GroupName = entity.GroupName;
            group.Teacher = entity.Teacher;
            group.RoomId = entity.RoomId;
            group.GroupRoom = room;

            _groupRepo.Update(group);
        }

        public List<Group> GetAllGroups()
        {
            return _groupRepo.GetAll();
        }

        public Group GetGroupById(int id)
        {
            return _groupRepo.GetById(id);
        }

        public List<Group> GetAllGroupsbyTeacher(string teacher)
        {
            var normalized = teacher.Trim();
            return _groupRepo.SearchCondition(x =>
                x.Teacher != null &&
                x.Teacher.Equals(normalized, StringComparison.OrdinalIgnoreCase));
        }

        public List<Group> GetAllGroupsbyRoomId(int roomId)
        {
            var blRoom = _specificRoomRepo.GetById(roomId);
            if(blRoom is null)
                throw new NotFoundException($"Room with room id {roomId} not found.");

            var groups = _groupRepo.SearchCondition(x => x.RoomId == roomId);

            if (groups == null || groups.Count == 0)
                throw new NotFoundException($"Groups with room id {roomId} not found.");

            return groups;
        }

        public List<Group> SearchGroupsbyName(string name)
        {
            var normalized = name.Trim();
            return _groupRepo.SearchCondition(x =>
                x.GroupName != null &&
                x.GroupName.Contains(normalized, StringComparison.OrdinalIgnoreCase));
        }

        public List<Group> GetRoomWithGroups(int roomId)
        {
            if (roomId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(roomId), "Room Id must be greater than zero.");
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
                .Where(g => g.RoomId == roomId)
                .ToList();

            return groupsInRoom;
        }

        public List<Group> GetGroupsbyRoomName(string roomName)
        {
            var normalized = roomName.Trim();
            return _groupRepo.SearchCondition(x =>
                x.GroupRoom != null &&
                x.GroupRoom.RoomName != null &&
                x.GroupRoom.RoomName.Equals(normalized, StringComparison.OrdinalIgnoreCase));
        }

        public List<Group> GetGroupsbyTeacherandRoomId(string teacher, int roomId)
        {
            var normalized = teacher.Trim();
            return _groupRepo.SearchCondition(x =>
                x.Teacher != null &&
                x.Teacher.Equals(normalized, StringComparison.OrdinalIgnoreCase) &&
                x.RoomId == roomId);
        }
    }
}
