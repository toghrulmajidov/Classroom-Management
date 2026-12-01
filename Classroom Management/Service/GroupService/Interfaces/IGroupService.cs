using Domain.Entity;
using System;
using System.Collections.Generic;
using System.Text;

namespace Service.GroupService.Interfaces
{
    public interface IGroupService
    {
        void CreateGroup(Group newGroup);
        void DeleteGroup(int id);
        void UpdateGroup(Group entity);
        List<Group> GetAllGroups();
        Group GetGroupById(int id);
        List<Group> GetAllGroupsbyTeacher(string teacher);
        List<Group> GetAllGroupsbyRoomId(int roomId);
        List<Group> SearchGroupsbyName(string name);
        List<Group> GetRoomWithGroupsByGroupId(int groupId);
        List<Group> GetGroupsbyRoomName();
        List<Group> GetGroupsbyTeacherandRoomId(string? teacher, int? roomId);
    }
}
