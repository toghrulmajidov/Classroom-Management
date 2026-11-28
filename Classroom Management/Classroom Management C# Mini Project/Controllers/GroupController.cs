using Classroom_Management_C__Mini_Project.Helpers.Enums;
using Domain.Entity;
using Service.GroupService.Interfaces;
using Service.Helpers.Exceptions;
using Service.RoomService.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Classroom_Management_C__Mini_Project.Controllers
{
    public class GroupController
    {
        private readonly IRoomService _roomService;
        private readonly IGroupService _groupService;

        public GroupController(IGroupService groupService, IRoomService roomService)
        {
            _roomService = roomService;
            _groupService = groupService;
        }

        public void GroupMenu()
        {
            while (true)
            {
                Console.WriteLine("=== Group Menu ===");
                Console.WriteLine("1. Create Group");
                Console.WriteLine("2. Update Group");
                Console.WriteLine("3. Delete Group");
                Console.WriteLine("4. Get All Groups");
                Console.WriteLine("5. Get Group by Id");
                Console.WriteLine("6. Get Groups by Teacher");
                Console.WriteLine("7. Get Groups by Room Id");
                Console.WriteLine("8. Search Groups by Name");
                Console.WriteLine("9. Get Groups with Rooms");
                Console.WriteLine("10. Get Groups and Room Names");
                Console.WriteLine("11. Get Groups by Teacher and Room");
                Console.WriteLine("0. Back");
                Console.Write("Select an option: ");

                string choice = Console.ReadLine()?.Trim();
                Console.WriteLine();
                if (Enum.TryParse(choice, out EnumGroup selectedOption))
                {
                    switch (selectedOption)
                    {
                        case EnumGroup.Create:
                            ExecuteCreate();
                            break;
                        case EnumGroup.Update:
                            ExecuteUpdate();
                            break;
                        case EnumGroup.Delete:
                            ExecuteDelete();
                            break;
                        case EnumGroup.GetAll:
                            ExecuteGetAll();
                            break;
                        case EnumGroup.ById:
                            ExecuteGetGroupById();
                            break;
                        case EnumGroup.ByTeacher:
                            ExecuteGetAllGroupsbyTeacher();
                            break;
                        case EnumGroup.ByRoomId:
                            ExecuteGetAllGroupsbyRoomId();
                            break;
                        case EnumGroup.ByName:
                            ExecuteSearchGroupsbyName();
                            break;
                        case EnumGroup.RoomWithGroups:
                            ExecuteGetRoomWithGroups();
                            break;
                        case EnumGroup.GroupsByRoomName:
                            ExecuteGetGroupsbyRoomName();
                            break;
                        case EnumGroup.GroupsByTeacherAndRoomId:
                            ExecuteGetGroupsbyTeacherandRoomId();
                            break;
                        case EnumGroup.Exit:
                            Console.WriteLine("Going back...");
                            Console.WriteLine();
                            Console.WriteLine("Press any key to continue...");
                            Console.ReadKey();
                            Console.Clear();
                            return;
                        default:
                            Console.WriteLine("Invalid option. Try again.");
                            Console.WriteLine();
                            break;
                    }

                    Console.WriteLine("Press any key to continue...");
                    Console.ReadKey();
                    Console.Clear();
                }
                else
                {
                    Console.WriteLine("Invalid option! Press any key to try again.");
                    Console.ReadKey();
                    Console.Clear();
                }
            }
        }

        private void ExecuteCreate()
        {
            Console.WriteLine("Enter Name:");
        Name:
            string inputName = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(inputName) || inputName.Any(c => !char.IsLetterOrDigit(c) && c != ' ' && c != '-'))
            {
                Console.WriteLine("Invalid input. Try again:");
                goto Name;
            }

            Console.WriteLine();
            Console.WriteLine("Enter Teacher Name:");
        Tc:
            string inputTeacher = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(inputTeacher) || inputTeacher.Any(c => !char.IsLetterOrDigit(c) && c != ' '))
            {
                Console.WriteLine("Invalid input. Try again:");
                goto Tc;
            }

            Console.WriteLine();
            Console.WriteLine("Enter Room Id:");
        Id:
            string inputId = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(inputId) || !int.TryParse(inputId, out int roomId) || roomId < 0)
            {
                Console.WriteLine();
                Console.WriteLine("Enter a valid number (0 or greater):");
                goto Id;
            }

            Console.WriteLine();

            try
            {
                _groupService.CreateGroup(new Group
                {
                    GroupName = inputName,
                    Teacher = inputTeacher,
                    RoomId = roomId
                });

                Console.WriteLine("Group created.");
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                Console.WriteLine(shortEx.Message);
            }

            Console.WriteLine();
        }

        private void ExecuteDelete()
        {
            Console.WriteLine("Enter Group Id to delete:");
        Id:
            string strId = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId) || groupId < 0)
            {
                Console.WriteLine("Enter a valid number (0 or greater):");
                goto Id;
            }

            Console.WriteLine();

            try
            {
                _groupService.DeleteGroup(groupId);
                Console.WriteLine("Group deleted.");
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine(ex.Message);
            }
            catch (NotFoundException ex)
            {
                Console.WriteLine(ex.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            Console.WriteLine();
        }

        private void ExecuteUpdate()
        {
            Console.WriteLine("Enter Group Id:");
        Id:
            string strId = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId) || groupId < 0)
            {
                Console.WriteLine("Enter a valid number (0 or greater):");
                goto Id;
            }

            Console.WriteLine();

            Group existingGroup;
            try
            {
                existingGroup = _groupService.GetGroupById(groupId);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (NotFoundException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }

            if (existingGroup is null)
            {
                Console.WriteLine($"No group found with Id {groupId}.");
                Console.WriteLine();
                return;
            }

            Console.WriteLine($"Enter Name (press enter to keep '{existingGroup.GroupName}'):");
        NameInput:
            string inputName = Console.ReadLine()?.Trim();
            string finalName;
            if (string.IsNullOrWhiteSpace(inputName))
            {
                finalName = existingGroup.GroupName;
            }
            else if (inputName.Any(c => !char.IsLetterOrDigit(c) && c != ' ' && c != '-'))
            {
                Console.WriteLine("Invalid input. Try again:");
                goto NameInput;
            }
            else
            {
                finalName = inputName;
            }
            Console.WriteLine();

            Console.WriteLine($"Enter Teacher (press enter to keep '{existingGroup.Teacher}'):");
        TeacherInput:
            string inputTeacher = Console.ReadLine()?.Trim();
            string finalTeacher;
            if (string.IsNullOrWhiteSpace(inputTeacher))
            {
                finalTeacher = existingGroup.Teacher;
            }
            else if (inputTeacher.Any(c => !char.IsLetterOrDigit(c) && c != ' '))
            {
                Console.WriteLine("Invalid input. Try again:");
                goto TeacherInput;
            }
            else
            {
                finalTeacher = inputTeacher;
            }
            Console.WriteLine();

            int currentRoomId = existingGroup.RoomId;
            Console.WriteLine($"Enter Room Id (press enter to keep '{currentRoomId}'):");
        RoomId:
            string inputRoomId = Console.ReadLine()?.Trim();
            int finalRoomId;

            if (string.IsNullOrWhiteSpace(inputRoomId))
            {
                finalRoomId = currentRoomId;
            }
            else if (int.TryParse(inputRoomId, out int parsedRoomId) && parsedRoomId >= 0)
            {
                finalRoomId = parsedRoomId;
            }
            else
            {
                Console.WriteLine("Enter a valid number (0 or greater):");
                goto RoomId;
            }
            Console.WriteLine();

            try
            {
                Group updatedGroup = new Group
                {
                    Id = groupId,
                    GroupName = finalName,
                    Teacher = finalTeacher,
                    RoomId = finalRoomId
                };

                _groupService.UpdateGroup(updatedGroup);
                Console.WriteLine("Group updated.");
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine(ex.Message);
            }
            catch (NotFoundException ex)
            {
                Console.WriteLine(ex.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            Console.WriteLine();
        }

        private void ExecuteGetAll()
        {
            try
            {
                List<Group> groups = _groupService.GetAllGroups();
                if (groups is null || groups.Count == 0)
                {
                    Console.WriteLine("No groups found.");
                    Console.WriteLine();
                    return;
                }

                PrintGroups(groups);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            Console.WriteLine();
        }

        private void ExecuteGetGroupById()
        {
            Console.WriteLine("Enter Group Id:");
        Id:
            string strId = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId) || groupId < 0)
            {
                Console.WriteLine("Enter a valid number (0 or greater):");
                goto Id;
            }

            Console.WriteLine();

            Group existingGroup;
            try
            {
                existingGroup = _groupService.GetGroupById(groupId);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (NotFoundException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }

            if (existingGroup is null)
            {
                Console.WriteLine($"No group found with Id {groupId}.");
                Console.WriteLine();
                return;
            }

            PrintGroup(existingGroup);
            Console.WriteLine();
        }

        private void ExecuteGetAllGroupsbyTeacher()
        {
            var groups = _groupService.GetAllGroups();
            Console.WriteLine("Teachers:");
            Console.WriteLine();

            if (groups is not null && groups.Count > 0)
            {
                var teacherCounts = groups
                    .Where(g => !string.IsNullOrWhiteSpace(g.Teacher))
                    .GroupBy(g => g.Teacher.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Select(g => new
                    {
                        Teacher = g.First().Teacher.Trim(),
                        Count = g.Count()
                    })
                    .ToList();

                if (teacherCounts.Count > 0)
                {
                    Console.WriteLine(string.Join(" | ", teacherCounts.Select(t => $"{t.Teacher} ({t.Count})")));
                }
                else
                {
                    Console.WriteLine("No teachers found.");
                }
            }
            else
            {
                Console.WriteLine("No teachers found.");
            }

            Console.WriteLine();
            Console.WriteLine("Enter Teacher Name:");
        Tc:
            string inputTeacher = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(inputTeacher) || inputTeacher.Any(c => !char.IsLetterOrDigit(c) && c != ' '))
            {
                Console.WriteLine("Invalid input. Try again:");
                goto Tc;
            }

            List<Group> existingGroup;
            Console.WriteLine();
            try
            {
                existingGroup = _groupService.GetAllGroupsbyTeacher(inputTeacher);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (NotFoundException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }

            if (existingGroup is null || existingGroup.Count == 0)
            {
                Console.WriteLine($"No group found with Teacher {inputTeacher}.");
                Console.WriteLine();
                return;
            }

            Console.WriteLine($"{inputTeacher}'s groups:");
            Console.WriteLine();
            PrintGroups(existingGroup);
            Console.WriteLine();
        }

        private void ExecuteGetAllGroupsbyRoomId()
        {
            Console.WriteLine("Enter Room Id:");
        Id:
            string strId = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int roomId) || roomId < 0)
            {
                Console.WriteLine("Enter a valid number (0 or greater):");
                goto Id;
            }

            Console.WriteLine();

            List<Group> existingGroups;
            try
            {
                existingGroups = _groupService.GetAllGroupsbyRoomId(roomId);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (NotFoundException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }

            if (existingGroups is null || existingGroups.Count == 0)
            {
                Console.WriteLine($"No Groups found with Room Id {roomId}.");
                Console.WriteLine();
                return;
            }

            Console.WriteLine($"Groups with room id {roomId}:");
            Console.WriteLine();
            PrintGroups(existingGroups);
            Console.WriteLine();
        }

        private void ExecuteSearchGroupsbyName()
        {
            Console.WriteLine("Enter Name:");
        Name:
            string inputName = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(inputName) || inputName.Any(c => !char.IsLetterOrDigit(c) && c != ' ' && c != '-'))
            {
                Console.WriteLine("Invalid input. Try again:");
                goto Name;
            }

            List<Group> existingGroups;
            Console.WriteLine();

            try
            {
                existingGroups = _groupService.SearchGroupsbyName(inputName);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (NotFoundException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }

            if (existingGroups is null || existingGroups.Count == 0)
            {
                Console.WriteLine($"No group found with Name {inputName}.");
                Console.WriteLine();
                return;
            }

            PrintGroups(existingGroups);
            Console.WriteLine();
        }

        private void ExecuteGetRoomWithGroups()
        {
            Console.WriteLine("Enter Room Id:");
        RoomId:
            string strRoomId = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(strRoomId) || !int.TryParse(strRoomId, out int roomId) || roomId < 0)
            {
                Console.WriteLine("Enter a valid number (0 or greater):");
                goto RoomId;
            }

            Console.WriteLine();

            Room room;
            List<Group> groups;

            try
            {
                room = _roomService.GetRoomById(roomId);
                if (room is null)
                {
                    Console.WriteLine($"No Rooms found with Id {roomId}.");
                    Console.WriteLine();
                    return;
                }

                groups = _groupService.GetRoomWithGroups(roomId);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (NotFoundException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }

            Console.WriteLine($"Groups in {room.RoomName}:");
            Console.WriteLine();

            if (groups is null || groups.Count == 0)
            {
                Console.WriteLine($"No Groups found in Room '{room.RoomName}'.");
                Console.WriteLine();
                return;
            }

            PrintGroups(groups);
            Console.WriteLine();
        }

        private void ExecuteGetGroupsbyRoomName()
        {
            Console.WriteLine();

            List<Group> groups;
            try
            {
                groups = _groupService.GetGroupsbyRoomName();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }

            if (groups is null || groups.Count == 0)
            {
                Console.WriteLine("No groups found.");
                Console.WriteLine();
                return;
            }

            foreach (var group in groups)
            {
                string roomName = group.GroupRoom?.RoomName ?? "No Room";
                Console.WriteLine($"Group: {group.GroupName} | Room: {roomName}");
            }

            Console.WriteLine();
        }

        private void ExecuteGetGroupsbyTeacherandRoomId()
        {
            Console.WriteLine("Enter Teacher Name:");
        Teacher:
            string inputTeacher = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(inputTeacher) || inputTeacher.Any(c => !char.IsLetterOrDigit(c) && c != ' '))
            {
                Console.WriteLine("Invalid input. Try again:");
                goto Teacher;
            }

            Console.WriteLine();
            Console.WriteLine("Enter Room Id:");
        RoomId:
            string strRoomId = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(strRoomId) || !int.TryParse(strRoomId, out int roomId) || roomId < 0)
            {
                Console.WriteLine("Enter a valid number (0 or greater):");
                goto RoomId;
            }

            Console.WriteLine();

            List<Group> groups;
            try
            {
                groups = _groupService.GetGroupsbyTeacherandRoomId(inputTeacher, roomId);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (NotFoundException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine();
                return;
            }

            if (groups is null || groups.Count == 0)
            {
                Console.WriteLine($"No groups found for Teacher '{inputTeacher}' and Room Id {roomId}.");
                Console.WriteLine();
                return;
            }

            PrintGroups(groups);
            Console.WriteLine();
        }

        private void PrintGroups(List<Group> groups)
        {
            foreach (Group group in groups)
            {
                PrintGroup(group);
            }
        }

        private void PrintGroup(Group group)
        {
            if (group is null)
            {
                return;
            }

            string roomInfo = group.GroupRoom is not null
                ? $"{group.GroupRoom.RoomName} (Id: {group.GroupRoom.Id})"
                : $"RoomId: {group.RoomId}";

            Console.WriteLine($"Id: {group.Id} | Name: {group.GroupName} | Teacher: {group.Teacher} | {roomInfo}");
        }
    }
}