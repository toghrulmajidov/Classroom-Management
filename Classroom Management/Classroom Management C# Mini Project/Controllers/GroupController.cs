using Classroom_Management_C__Mini_Project.Helpers;
using Classroom_Management_C__Mini_Project.Helpers.Enums;
using Domain.Entity;
using Service.GroupService.Interfaces;
using Service.Helpers.Exceptions;
using Service.RoomService.Interfaces;
using Spectre.Console;
using System;
using System.Collections.Generic;
using System.Linq;
using static Classroom_Management_C__Mini_Project.Helpers.ConsoleUI;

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
                Console.Clear();
                ConsoleUI.WriteHeader("GROUP MENU");

                var menuTable = new Table()
                    .Border(TableBorder.Rounded)
                    .BorderColor(Color.Grey)
                    .HideHeaders();

                menuTable.AddColumn("Option");
                menuTable.AddColumn("Description");

                menuTable.AddRow("[yellow]1[/]", "[cyan]Create Group[/]");
                menuTable.AddRow("[yellow]2[/]", "[cyan]Update Group[/]");
                menuTable.AddRow("[yellow]3[/]", "[cyan]Delete Group[/]");
                menuTable.AddRow("[yellow]4[/]", "[cyan]Get All Groups[/]");
                menuTable.AddRow("[yellow]5[/]", "[cyan]Get Group by Id[/]");
                menuTable.AddRow("[yellow]6[/]", "[cyan]Get Groups by Teacher[/]");
                menuTable.AddRow("[yellow]7[/]", "[cyan]Get Groups by Room Id[/]");
                menuTable.AddRow("[yellow]8[/]", "[cyan]Search Groups by Name[/]");
                menuTable.AddRow("[yellow]9[/]", "[cyan]Get Groups with Rooms[/]");
                menuTable.AddRow("[yellow]10[/]", "[cyan]Get Groups and Room Names[/]");
                menuTable.AddRow("[yellow]11[/]", "[cyan]Get Groups by Teacher and Room[/]");
                menuTable.AddRow("[red]0[/]", "Back");

                ConsoleUI.WriteWidget(menuTable);
                ConsoleUI.WriteLine();

                string choice = ConsoleUI.Ask("Select an option: ");
                ConsoleUI.WriteLine();

                if (Enum.TryParse(choice, out EnumGroup selectedOption))
                {
                    try {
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
                                ConsoleUI.WriteLine("[yellow]Going back...[/]");
                                ConsoleUI.Pause();
                                return;
                            default:
                                ConsoleUI.Pause("[red]Invalid option![/] [grey]Press any key to try again.[/]");
                                continue;
                        }

                        
                        }
                    catch (OperationCancelledException)
                    {
                        // Пользователь нажал ESC — сразу идём на Pause() и возвращаемся в меню
                    }

                    ConsoleUI.Pause();
                }
                else
                {
                    ConsoleUI.Pause("[red]Invalid option![/] [grey]Press any key to try again.[/]");
                }

            }
        }

        private void ExecuteCreate()
        {
            ConsoleUI.WriteHeader("CREATE GROUP", showCancelHint: true);

            List<Room> availableRooms = null;
            try
            {
                availableRooms = _roomService.GetAllRooms();
            }
            catch (NotFoundException)
            {
            }

            if (availableRooms is null || availableRooms.Count == 0)
            {
                var warningPanel = new Panel(
                    "[yellow]No rooms exist in the system yet![/]\n" +
                    "[grey]Please return to the Main Menu (press 0) and create a Room in '1. Room Menu' first.[/]")
                    .Header("[bold red]Action Required[/]")
                    .Border(BoxBorder.Rounded)
                    .BorderColor(Color.Yellow)
                    .Padding(2, 1);

                ConsoleUI.WriteWidget(warningPanel);
                ConsoleUI.WriteLine();
                return;
            }

            ConsoleUI.WriteLine("[bold yellow]Available Rooms:[/]");
            PrintAvailableRooms(availableRooms);
            ConsoleUI.WriteLine();

        Name:
            string inputName = ConsoleUI.Ask("Enter Group Name: ");
            if (string.IsNullOrWhiteSpace(inputName) || inputName.Any(c => !char.IsLetterOrDigit(c) && c != ' ' && c != '-'))
            {
                ConsoleUI.WriteError("Invalid input. Only letters, digits, spaces, and '-' are allowed.");
                goto Name;
            }
            ConsoleUI.WriteLine();

        Tc:
            string inputTeacher = ConsoleUI.Ask("Enter Teacher Name: ");
            if (string.IsNullOrWhiteSpace(inputTeacher) || inputTeacher.Any(c => !char.IsLetterOrDigit(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Only letters, digits, and spaces are allowed.");
                goto Tc;
            }
            ConsoleUI.WriteLine();

        Id:
            string inputId = ConsoleUI.Ask("Enter Room Id from the table above: ");
            if (string.IsNullOrWhiteSpace(inputId) || !int.TryParse(inputId, out int roomId) || roomId < 0)
            {
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
                goto Id;
            }
            ConsoleUI.WriteLine();

            try
            {
                _groupService.CreateGroup(new Group
                {
                    GroupName = inputName,
                    Teacher = inputTeacher,
                    RoomId = roomId
                });

                ConsoleUI.WriteSuccess("Group created successfully!");
                ConsoleUI.WriteLine();

                var allGroups = _groupService.GetAllGroups();
                int? createdId = allGroups?.LastOrDefault()?.Id;
                if (allGroups != null && allGroups.Count > 0)
                {
                    PrintGroups(allGroups, highlightId: createdId);
                }
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                ConsoleUI.WriteError(shortEx.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteDelete()
        {
            ConsoleUI.WriteHeader("DELETE GROUP");

        Id:
            string strId = ConsoleUI.Ask("Enter Group Id to delete: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId) || groupId < 0)
            {
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
                goto Id;
            }
            ConsoleUI.WriteLine();

            try
            {
                _groupService.DeleteGroup(groupId);
                ConsoleUI.WriteSuccess("Group deleted successfully!");
                try
                {
                    var remainingGroups = _groupService.GetAllGroups();
                    if (remainingGroups != null && remainingGroups.Count > 0)
                    {
                        PrintGroups(remainingGroups);
                    }
                    else
                    {
                        ConsoleUI.WriteLine("[grey]No groups left.[/]");
                    }
                }
                catch (NotFoundException)
                {
                    ConsoleUI.WriteLine("[grey]No groups left.[/]");
                }
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteUpdate()
        {
            ConsoleUI.WriteHeader("UPDATE GROUP");

        Id:
            string strId = ConsoleUI.Ask("Enter Group Id: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId) || groupId < 0)
            {
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
                goto Id;
            }
            ConsoleUI.WriteLine();

            Group existingGroup;
            try
            {
                existingGroup = _groupService.GetGroupById(groupId);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            if (existingGroup is null)
            {
                ConsoleUI.WriteError($"No group found with Id {groupId}.");
                ConsoleUI.WriteLine();
                return;
            }

        NameInput:
            string inputName = ConsoleUI.Ask($"Enter Name [grey](Enter to keep '{Markup.Escape(existingGroup.GroupName)}')[/]: ");
            string finalName;
            if (string.IsNullOrWhiteSpace(inputName))
            {
                finalName = existingGroup.GroupName;
            }
            else if (inputName.Any(c => !char.IsLetterOrDigit(c) && c != ' ' && c != '-'))
            {
                ConsoleUI.WriteError("Invalid input. Try again.");
                goto NameInput;
            }
            else
            {
                finalName = inputName;
            }
            ConsoleUI.WriteLine();

        TeacherInput:
            string inputTeacher = ConsoleUI.Ask($"Enter Teacher [grey](Enter to keep '{Markup.Escape(existingGroup.Teacher)}')[/]: ");
            string finalTeacher;
            if (string.IsNullOrWhiteSpace(inputTeacher))
            {
                finalTeacher = existingGroup.Teacher;
            }
            else if (inputTeacher.Any(c => !char.IsLetterOrDigit(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Try again.");
                goto TeacherInput;
            }
            else
            {
                finalTeacher = inputTeacher;
            }
            ConsoleUI.WriteLine();

            int currentRoomId = existingGroup.RoomId;
        RoomId:
            string inputRoomId = ConsoleUI.Ask($"Enter Room Id [grey](Enter to keep '{currentRoomId}')[/]: ");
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
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
                goto RoomId;
            }
            ConsoleUI.WriteLine();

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
                ConsoleUI.WriteSuccess("Group updated successfully!");
                ConsoleUI.WriteLine();

                var allGroups = _groupService.GetAllGroups();
                if (allGroups != null && allGroups.Count > 0)
                {
                    PrintGroups(allGroups, highlightId: groupId);
                }
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetAll()
        {
            ConsoleUI.WriteHeader("ALL GROUPS");

            try
            {
                List<Group> groups = _groupService.GetAllGroups();
                if (groups is null || groups.Count == 0)
                {
                    ConsoleUI.WriteError("No groups found.");
                    ConsoleUI.WriteLine();
                    return;
                }

                PrintGroups(groups);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetGroupById()
        {
            ConsoleUI.WriteHeader("GET GROUP BY ID");

        Id:
            string strId = ConsoleUI.Ask("Enter Group Id: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId) || groupId < 0)
            {
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
                goto Id;
            }
            ConsoleUI.WriteLine();

            Group existingGroup;
            try
            {
                existingGroup = _groupService.GetGroupById(groupId);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            if (existingGroup is null)
            {
                ConsoleUI.WriteError($"No group found with Id {groupId}.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintGroup(existingGroup);
            ConsoleUI.WriteLine();
        }

        private void ExecuteGetAllGroupsbyTeacher()
        {
            ConsoleUI.WriteHeader("GROUPS BY TEACHER");

            var groups = _groupService.GetAllGroups();
            if (groups is not null && groups.Count > 0)
            {
                var teacherCounts = groups
                    .Where(g => !string.IsNullOrWhiteSpace(g.Teacher))
                    .GroupBy(g => g.Teacher.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Select(g => $"[cyan]{Markup.Escape(g.First().Teacher.Trim())}[/] [grey]({g.Count()})[/]")
                    .ToList();

                if (teacherCounts.Count > 0)
                {
                    var panel = new Panel(string.Join(" [grey]|[/] ", teacherCounts))
                        .Header("[bold yellow]Available Teachers[/]")
                        .Border(BoxBorder.Rounded)
                        .BorderColor(Color.Grey)
                        .Padding(1, 0);

                    ConsoleUI.WriteWidget(panel);
                    ConsoleUI.WriteLine();
                }
            }

        Tc:
            string inputTeacher = ConsoleUI.Ask("Enter Teacher Name: ");
            if (string.IsNullOrWhiteSpace(inputTeacher) || inputTeacher.Any(c => !char.IsLetterOrDigit(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Try again.");
                goto Tc;
            }
            ConsoleUI.WriteLine();

            List<Group> existingGroup;
            try
            {
                existingGroup = _groupService.GetAllGroupsbyTeacher(inputTeacher);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            if (existingGroup is null || existingGroup.Count == 0)
            {
                ConsoleUI.WriteError($"No group found with Teacher {inputTeacher}.");
                ConsoleUI.WriteLine();
                return;
            }

            ConsoleUI.WriteLine($"[bold cyan]{Markup.Escape(inputTeacher)}'s groups:[/]");
            ConsoleUI.WriteLine();
            PrintGroups(existingGroup);
            ConsoleUI.WriteLine();
        }

        private void ExecuteGetAllGroupsbyRoomId()
        {
            ConsoleUI.WriteHeader("GROUPS BY ROOM ID");

        Id:
            string strId = ConsoleUI.Ask("Enter Room Id: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int roomId) || roomId < 0)
            {
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
                goto Id;
            }
            ConsoleUI.WriteLine();

            List<Group> existingGroups;
            try
            {
                existingGroups = _groupService.GetAllGroupsbyRoomId(roomId);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            if (existingGroups is null || existingGroups.Count == 0)
            {
                ConsoleUI.WriteError($"No Groups found with Room Id {roomId}.");
                ConsoleUI.WriteLine();
                return;
            }

            ConsoleUI.WriteLine($"[bold cyan]Groups with Room Id {roomId}:[/]");
            ConsoleUI.WriteLine();
            PrintGroups(existingGroups);
            ConsoleUI.WriteLine();
        }

        private void ExecuteSearchGroupsbyName()
        {
            ConsoleUI.WriteHeader("SEARCH GROUPS BY NAME");

        Name:
            string inputName = ConsoleUI.Ask("Enter Name: ");
            if (string.IsNullOrWhiteSpace(inputName) || inputName.Any(c => !char.IsLetterOrDigit(c) && c != ' ' && c != '-'))
            {
                ConsoleUI.WriteError("Invalid input. Try again.");
                goto Name;
            }
            ConsoleUI.WriteLine();

            List<Group> existingGroups;
            try
            {
                existingGroups = _groupService.SearchGroupsbyName(inputName);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            if (existingGroups is null || existingGroups.Count == 0)
            {
                ConsoleUI.WriteError($"No group found with Name {inputName}.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintGroups(existingGroups);
            ConsoleUI.WriteLine();
        }

        private void ExecuteGetRoomWithGroups()
        {
            ConsoleUI.WriteHeader("ROOM WITH GROUPS");

        RoomId:
            string strRoomId = ConsoleUI.Ask("Enter Room Id: ");
            if (string.IsNullOrWhiteSpace(strRoomId) || !int.TryParse(strRoomId, out int roomId) || roomId < 0)
            {
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
                goto RoomId;
            }
            ConsoleUI.WriteLine();

            Room room;
            List<Group> groups;

            try
            {
                room = _roomService.GetRoomById(roomId);
                if (room is null)
                {
                    ConsoleUI.WriteError($"No Rooms found with Id {roomId}.");
                    ConsoleUI.WriteLine();
                    return;
                }

                groups = _groupService.GetRoomWithGroups(roomId);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            ConsoleUI.WriteLine($"[bold cyan]Groups in {Markup.Escape(room.RoomName)}:[/]");
            ConsoleUI.WriteLine();

            if (groups is null || groups.Count == 0)
            {
                ConsoleUI.WriteError($"No Groups found in Room '{room.RoomName}'.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintGroups(groups);
            ConsoleUI.WriteLine();
        }

        private void ExecuteGetGroupsbyRoomName()
        {
            ConsoleUI.WriteHeader("GROUPS AND ROOM NAMES");

            List<Group> groups;
            try
            {
                groups = _groupService.GetGroupsbyRoomName();
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            if (groups is null || groups.Count == 0)
            {
                ConsoleUI.WriteError("No groups found.");
                ConsoleUI.WriteLine();
                return;
            }

            var table = new Table()
                .Border(TableBorder.Rounded)
                .BorderColor(Color.Grey);

            table.AddColumn("[bold yellow]Group Name[/]");
            table.AddColumn("[bold yellow]Room Name[/]");

            foreach (var group in groups)
            {
                string roomName = group.GroupRoom?.RoomName is not null
                    ? $"[cyan]{Markup.Escape(group.GroupRoom.RoomName)}[/]"
                    : "[grey]No Room[/]";

                table.AddRow(Markup.Escape(group.GroupName), roomName);
            }

            ConsoleUI.WriteWidget(table);
            ConsoleUI.WriteLine();
        }

        private void ExecuteGetGroupsbyTeacherandRoomId()
        {
            ConsoleUI.WriteHeader("GROUPS BY TEACHER AND ROOM");

        Teacher:
            string inputTeacher = ConsoleUI.Ask("Enter Teacher Name: ");
            if (string.IsNullOrWhiteSpace(inputTeacher) || inputTeacher.Any(c => !char.IsLetterOrDigit(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Try again.");
                goto Teacher;
            }
            ConsoleUI.WriteLine();

        RoomId:
            string strRoomId = ConsoleUI.Ask("Enter Room Id: ");
            if (string.IsNullOrWhiteSpace(strRoomId) || !int.TryParse(strRoomId, out int roomId) || roomId < 0)
            {
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
                goto RoomId;
            }
            ConsoleUI.WriteLine();

            List<Group> groups;
            try
            {
                groups = _groupService.GetGroupsbyTeacherandRoomId(inputTeacher, roomId);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            if (groups is null || groups.Count == 0)
            {
                ConsoleUI.WriteError($"No groups found for Teacher '{inputTeacher}' and Room Id {roomId}.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintGroups(groups);
            ConsoleUI.WriteLine();
        }

        private void PrintGroups(List<Group> groups, int? highlightId = null)
        {
            var table = new Table()
                .Border(TableBorder.Rounded)
                .BorderColor(Color.Grey);

            table.AddColumn("[bold yellow]Id[/]");
            table.AddColumn("[bold yellow]Group Name[/]");
            table.AddColumn("[bold yellow]Teacher[/]");
            table.AddColumn("[bold yellow]Room[/]");

            foreach (Group group in groups)
            {
                if (group is null) continue;

                bool isHighlighted = highlightId.HasValue && group.Id == highlightId.Value;

                if (isHighlighted)
                {
                    string roomInfo = group.GroupRoom is not null
                        ? $"{Markup.Escape(group.GroupRoom.RoomName)} (Id: {group.GroupRoom.Id})"
                        : $"RoomId: {group.RoomId}";

                    table.AddRow(
                        $"[bold green]★ {group.Id}[/]",
                        $"[bold green]{Markup.Escape(group.GroupName)}[/]",
                        $"[bold green]{Markup.Escape(group.Teacher)}[/]",
                        $"[bold green]{roomInfo}[/]"
                    );
                }
                else
                {
                    string roomInfo = group.GroupRoom is not null
                        ? $"[cyan]{Markup.Escape(group.GroupRoom.RoomName)}[/] [grey](Id: {group.GroupRoom.Id})[/]"
                        : $"[grey]RoomId: {group.RoomId}[/]";

                    table.AddRow(
                        $"[yellow]{group.Id}[/]",
                        Markup.Escape(group.GroupName),
                        Markup.Escape(group.Teacher),
                        roomInfo
                    );
                }
            }

            ConsoleUI.WriteWidget(table);
        }

        private void PrintGroup(Group group, int? highlightId = null)
        {
            if (group is null) return;
            PrintGroups(new List<Group> { group }, highlightId);
        }

        private static void PrintAvailableRooms(List<Room> rooms)
        {
            var table = new Table()
                .Border(TableBorder.Rounded)
                .BorderColor(Color.Grey);

            table.AddColumn("[bold yellow]Id[/]");
            table.AddColumn("[bold yellow]Room Name[/]");
            table.AddColumn("[bold yellow]Capacity[/]");
            table.AddColumn("[bold yellow]Floor[/]");

            foreach (var room in rooms)
            {
                if (room is null) continue;
                table.AddRow(
                    $"[yellow]{room.Id}[/]",
                    $"[cyan]{Markup.Escape(room.RoomName)}[/]",
                    room.Capacity.ToString(),
                    room.Floor.ToString()
                );
            }

            ConsoleUI.WriteWidget(table);
        }
    }
}