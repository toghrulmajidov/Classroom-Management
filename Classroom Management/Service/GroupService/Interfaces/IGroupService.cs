using Service.Helpers;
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
        List<Group> GetGroupsbyRoomName(string name);
        List<Group> GetGroupsbyTeacherandRoomId(string? teacher, int? roomId);
        void DeleteAllGroups();
        List<Group> SortGroups(EnumGroupSortField sortField, EnumSortDirection direction);
    }
}
