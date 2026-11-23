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
        List<Group> GetAllGroupsbyRoomId(int groupId);
        List<Group> SearchGroupsbyName(string name);
        Room GetRoombyGroups(int groupId);
        List<Group> GetGroupsbyRoomName(string groupName);
        List<Group> GetGroupsbyTeacherandRoomId(string teacher, int groupId);
    }
}
