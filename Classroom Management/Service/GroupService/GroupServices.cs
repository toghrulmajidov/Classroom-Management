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
            newGroup.Id = newId++;
            _repo.Create(newGroup);
        }

        public void DeleteGroup(int id)
        {
            Group group = _repo.GetById(id);
            if (group is null) throw new NotFoundException("Input Not Found");
            _repo.Delete(group);
        }

        public void UpdateGroup(Group entity)
        {
            Group group = _repo.GetById(entity.Id);
            if (group is null) throw new NotFoundException("Input not found");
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
            return _repo.SearchCondition(x => x.Teacher.Equals(teacher.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public List<Group> GetAllGroupsbyRoomId(int groupId)
        {
            return _repo.SearchCondition(x => x.Id == groupId);
        }

        public List<Group> SearchGroupsbyName(string name)
        {
            return _repo.SearchCondition(x => x.GroupName.Contains(name.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public Room GetRoombyGroups(int groupId)
        {
            var groupSelect = _repo.GetById(groupId);
        }

        public List<Group> GetGroupsbyRoomName(string roomName)
        {
            throw new NotImplementedException();
        }

        public List<Group> GetGroupsbyTeacherandRoomId(string teacher, int roomId)
        {
            throw new NotImplementedException();
        }
    }
}
