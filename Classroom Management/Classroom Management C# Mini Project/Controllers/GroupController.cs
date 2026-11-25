using Domain.Entity;
using Service.GroupService.Interfaces;
using Service.Helpers.Exceptions;
using Service.RoomService.Interfaces;
using System;
using System.Collections.Generic;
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

        public void RoomMenu()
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
                Console.WriteLine("0. Back");
                Console.Write("Select an option: ");

                string choice = Console.ReadLine()?.Trim();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        ExecuteCreate();
                        break;
                    case "2":
                        ExecuteUpdate();
                        break;
                    case "3":
                        ExecuteDelete();
                        break;
                    case "4":
                        ExecuteGetAll();
                        break;
                    case "5":
                        ExecuteGetGroupById();
                        break;
                    case "6":
                        ExecuteGetAllGroupsbyTeacher();
                        break;
                    case "0":
                        return;
                    default:
                        Console.WriteLine("Invalid option. Try again.");
                        Console.WriteLine();
                        break;
                }
            }
        }

        private void ExecuteCreate()
        {
            Console.WriteLine("Enter Name:");
        Name:
            string inputName = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(inputName) || inputName.Any(c => !char.IsLetterOrDigit(c)))
            {
                Console.WriteLine("Invalid input. Try again:");
                goto Name;
            }

            Console.WriteLine();
            Console.WriteLine("Enter Teacher Name:");
        Tc:
            string inputTeacher = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(inputTeacher) || inputTeacher.Any(c => !char.IsLetterOrDigit(c)))
            {
                Console.WriteLine("Invalid input. Try again:");
                goto Tc;
            }

            Console.WriteLine();
            Console.WriteLine("Enter Room Id:");
        Id:
            string inputId = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(inputId) || !int.TryParse(inputId, out int roomId) || roomId < 0)
            {
                Console.WriteLine("Enter a valid and positiv number:");
                goto Id;
            }

            Console.WriteLine();

            try
            {
                _groupService.CreateGroup(new Group
                {
                    GroupName = inputName,
                    Teacher = inputTeacher,
                    Id = roomId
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
            string strId = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId))
            {
                Console.WriteLine("Enter a valid number:");
                goto Id;
            }

            Console.WriteLine();

            try
            {
                _groupService.DeleteGroup(groupId);
                Console.WriteLine("Group deleted.");
            }
            catch (ArgumentOutOfRangeException)
            {
                NotFoundException shortEx = new NotFoundException($"No group found with Id {groupId}.");
                Console.WriteLine(shortEx.Message);
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                Console.WriteLine(shortEx.Message);
            }

            Console.WriteLine();
        }

        private void ExecuteUpdate()
        {
            Console.WriteLine("Enter Group Id:");
        Id:
            string strId = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId))
            {
                Console.WriteLine("Enter a valid number:");
                goto Id;
            }

            Console.WriteLine();

            Group existingGroup;
            try
            {
                existingGroup = _groupService.GetGroupById(groupId);
            }
            catch (ArgumentOutOfRangeException)
            {
                NotFoundException shortEx = new NotFoundException($"No group found with Id {groupId}.");
                Console.WriteLine(shortEx.Message);
                Console.WriteLine();
                return;
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                Console.WriteLine(shortEx.Message);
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
            string inputName = Console.ReadLine();
            string finalName = string.IsNullOrWhiteSpace(inputName) ? existingGroup.GroupName : inputName.Trim();
            Console.WriteLine();

            Console.WriteLine($"Enter Teacher (press enter to keep '{existingGroup.Teacher}'):");
            string inputTeacher = Console.ReadLine();
            string finalTeacher = string.IsNullOrWhiteSpace(inputTeacher) ? existingGroup.Teacher : inputTeacher.Trim();
            Console.WriteLine();

            int currentRoomId = existingGroup.RoomId;
            Console.WriteLine($"Enter Room Id (press enter to keep '{currentRoomId}'):");
        RoomId:
            string inputRoomId = Console.ReadLine();
            int finalRoomId;

            if (string.IsNullOrWhiteSpace(inputRoomId))
            {
                finalRoomId = currentRoomId;
            }
            else if (int.TryParse(inputRoomId.Trim(), out int parsedRoomId))
            {
                finalRoomId = parsedRoomId;
            }
            else
            {
                Console.WriteLine("Enter a valid number:");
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
            catch (ArgumentOutOfRangeException)
            {
                NotFoundException shortEx = new NotFoundException($"No group found with Id {groupId}.");
                Console.WriteLine(shortEx.Message);
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                Console.WriteLine(shortEx.Message);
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
            string strId = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId))
            {
                Console.WriteLine("Enter a valid number:");
                goto Id;
            }

            Console.WriteLine();

            Group existingGroup;
            try
            {
                existingGroup = _groupService.GetGroupById(groupId);
            }
            catch (ArgumentOutOfRangeException)
            {
                NotFoundException shortEx = new NotFoundException($"No group found with Id {groupId}.");
                Console.WriteLine(shortEx.Message);
                Console.WriteLine();
                return;
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                Console.WriteLine(shortEx.Message);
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
            var teachers = _groupService.GetAllGroups();
            Console.WriteLine($"Teachers:");
            Console.WriteLine();
            foreach (var item in teachers)
            {
                var dupl = item.Teacher;
                
                Console.Write($"{item.Teacher} | ");
            }


            Console.WriteLine();
            Console.WriteLine("Enter Teacher Name:");
        Tc:
            string inputTeacher = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(inputTeacher) || inputTeacher.Any(c => !char.IsLetterOrDigit(c)))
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
            catch (ArgumentOutOfRangeException)
            {
                NotFoundException shortEx = new NotFoundException($"No group found with Teacher {inputTeacher}.");
                Console.WriteLine(shortEx.Message);
                Console.WriteLine();
                return;
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                Console.WriteLine(shortEx.Message);
                Console.WriteLine();
                return;
            }

            if (existingGroup.Count == 0)
            {
                Console.WriteLine($"No group found with Teacher {inputTeacher}.");
                Console.WriteLine();
                return;
            }

            PrintGroups(existingGroup);
            Console.WriteLine();
        }

        private void ExecuteGetAllGroupsbyRoomId()
        {

        }

        private void ExecuteSearchGroupsbyName()
        {

        }

        private void ExecuteGetRoombyGroups()
        {

        }

        private void ExecuteGetGroupsbyRoomName()
        {

        }

        private void ExecuteGetGroupsbyTeacherandRoomId()
        {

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

            string roomInfo = group.GroupRoom is not null ? $"{group.GroupRoom.RoomName} (Id: {group.GroupRoom.Id})" : $"RoomId: {group.RoomId}";

            Console.WriteLine($"Id: {group.Id} | Name: {group.GroupName} | Teacher: {group.Teacher} | {roomInfo}");

        }
    }
}
