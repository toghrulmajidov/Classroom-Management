using Domain.Entity;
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
        private readonly IGroupRepository _repo;
        private readonly IRoomRepository _specificRoomRepo;
        private static int newId = 0;

        public GroupServices(IGroupRepository repo, IRoomRepository specificRoomRepo)
        {
            _repo = repo;
            _specificRoomRepo = specificRoomRepo;
        }

        public void CreateGroup(Group newGroup)
        {
            var room = _specificRoomRepo.GetById(newGroup.RoomId);
            if (room is null)
                throw new NotFoundException($"Room with id {newGroup.RoomId} not found.");

            newGroup.Id = newId++;
            newGroup.GroupRoom = room;
            _repo.Create(newGroup);
        }

        public void DeleteGroup(int id)
        {
            Group group = _repo.GetById(id);
            if (group is null) 
                throw new NotFoundException("Input Not Found");
            _repo.Delete(group);
        }

        public void UpdateGroup(Group entity)
        {
            Group group = _repo.GetById(entity.Id);
            if (group is null)
                throw new NotFoundException("Input not found");

            var room = _specificRoomRepo.GetById(entity.RoomId);
            if (room is null)
                throw new NotFoundException($"Room with id {entity.RoomId} not found.");

            group.GroupName = entity.GroupName;
            group.Teacher = entity.Teacher;
            group.RoomId = entity.RoomId;
            group.GroupRoom = room;

            _repo.Update(group);
        }

        public List<Group> GetAllGroups()
        {
            return _repo.GetAll();
        }

        public Group GetGroupById(int id)
        {
            return _repo.GetById(id);
        }

        public List<Group> GetAllGroupsbyTeacher(string teacher)
        {
            var normalized = teacher.Trim();
            return _repo.SearchCondition(x =>
                x.Teacher != null &&
                x.Teacher.Equals(normalized, StringComparison.OrdinalIgnoreCase));
        }

        public List<Group> GetAllGroupsbyRoomId(int roomId)
        {
            var groups = _repo.SearchCondition(x => x.RoomId == roomId);

            if (groups == null || groups.Count == 0)
                throw new NotFoundException($"Groups with room id {roomId} not found.");

            return groups;
        }

        public List<Group> SearchGroupsbyName(string name)
        {
            var normalized = name.Trim();
            return _repo.SearchCondition(x =>
                x.GroupName != null &&
                x.GroupName.Contains(normalized, StringComparison.OrdinalIgnoreCase));
        }

        public Room GetRoombyGroups(int groupId)
        {
            var groupSelect = _repo.GetById(groupId);
            if (groupSelect == null)
                throw new NotFoundException($"Group with id {groupId} not found.");

            var room = _specificRoomRepo.GetById(groupSelect.RoomId);
            if (room == null)
                throw new NotFoundException($"Room with id {groupSelect.RoomId} not found.");

            return room;
        }

        public List<Group> GetGroupsbyRoomName(string roomName)
        {
            var normalized = roomName.Trim();
            return _repo.SearchCondition(x =>
                x.GroupRoom != null &&
                x.GroupRoom.RoomName != null &&
                x.GroupRoom.RoomName.Equals(normalized, StringComparison.OrdinalIgnoreCase));
        }

        public List<Group> GetGroupsbyTeacherandRoomId(string teacher, int roomId)
        {
            var normalized = teacher.Trim();
            return _repo.SearchCondition(x =>
                x.Teacher != null &&
                x.Teacher.Equals(normalized, StringComparison.OrdinalIgnoreCase) &&
                x.RoomId == roomId);
        }
    }
}
