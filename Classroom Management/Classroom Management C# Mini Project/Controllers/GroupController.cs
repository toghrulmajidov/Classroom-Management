using Classroom_Management_C__Mini_Project.Helpers;
using Classroom_Management_C__Mini_Project.Helpers.Enums;
using Service.Helpers;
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
            var menuItems = new List<(EnumGroup Value, string Key, string Description)>
            {
                (EnumGroup.Create, "1", "Create Group"),
                (EnumGroup.Update, "2", "Update Group"),
                (EnumGroup.Delete, "3", "Delete Group"),
                (EnumGroup.GetAll, "4", "Get All Groups"),
                (EnumGroup.ById, "5", "Get Group by Id"),
                (EnumGroup.ByTeacher, "6", "Get Groups by Teacher"),
                (EnumGroup.ByRoomId, "7", "Get Groups by Room Id"),
                (EnumGroup.ByName, "8", "Search Groups by Name"),
                (EnumGroup.GroupsByRoomName, "9", "Get Groups by Room Names"),
                (EnumGroup.GroupsByTeacherAndRoomId, "10", "Get Groups by Teacher and Room Id"),
                (EnumGroup.DeleteAll, "11", "Delete All Groups"),
                (EnumGroup.Sort, "12", "Sort Groups"),
                (EnumGroup.Exit, "0", "Back")
            };

            while (true)
            {
                ConsoleUI.ClearScreen();
                ConsoleUI.WriteHeader("GROUP MENU");

                EnumGroup selectedOption = ConsoleUI.SelectFromTable(menuItems);
                ConsoleUI.WriteLine();

                try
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
                            ExecuteSearchGroupsByName();
                            break;
                        case EnumGroup.GroupsByRoomName:
                            ExecuteGetGroupsbyRoomName();
                            break;
                        case EnumGroup.GroupsByTeacherAndRoomId:
                            ExecuteGetGroupsByTeacherAndRoomId();
                            break;
                        case EnumGroup.DeleteAll:
                            ExecuteDeleteAll();
                            break;
                        case EnumGroup.Sort:
                            ExecuteSort();
                            break;
                        case EnumGroup.Exit:
                            ConsoleUI.WriteLine("[yellow]Going back...[/]");
                            ConsoleUI.Pause();
                            return;
                    }
                }
                catch (OperationCancelledException)
                {
                    // if esc return to menu
                }

                ConsoleUI.Pause();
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
                    "[grey]Please return to the Main Menu (press ESC) and create a Room in 'Room Menu' first.[/]")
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
            string inputName = ConsoleUI.Ask("Enter Group Name (e.g. PA-103): ");
            if (string.IsNullOrWhiteSpace(inputName) || !System.Text.RegularExpressions.Regex.IsMatch(inputName.Trim(), @"^[a-zA-Zа-яА-ЯёЁ]+(-[0-9]+)?$"))
            {
                ConsoleUI.WriteError("Invalid format. Use only letters, or letters followed by '-' and digits (e.g., PA-103).");
                goto Name;
            }

            try
            {
                var existingGroups = _groupService.GetAllGroups();
                if (existingGroups != null && existingGroups.Any(g => g != null && g.GroupName.Equals(inputName.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    ConsoleUI.WriteError($"Group with name '{Markup.Escape(inputName.Trim())}' already exists. Please enter another name.");
                    goto Name;
                }
            }
            catch (NotFoundException) { }
            ConsoleUI.WriteLine();

        Tc:
            string inputTeacher = ConsoleUI.Ask("Enter Teacher Name: ");
            if (string.IsNullOrWhiteSpace(inputTeacher) || inputTeacher.Any(c => !char.IsLetter(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Only letters and spaces are allowed.");
                goto Tc;
            }
            ConsoleUI.WriteLine();

        Id:
            string inputId = ConsoleUI.Ask("Enter Room Id from the table above: ");
            if (string.IsNullOrWhiteSpace(inputId) || !int.TryParse(inputId, out int roomId) || roomId <= 0)
            {
                ConsoleUI.WriteError("Enter a valid number (greater than 0).");
                goto Id;
            }
            ConsoleUI.WriteLine();

            try
            {
                _groupService.CreateGroup(new Group
                {
                    GroupName = inputName.Trim(),
                    Teacher = FormatTeacherName(inputTeacher),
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
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteDelete()
        {
            ConsoleUI.WriteHeader("DELETE GROUP", showCancelHint: true);

            List<Group> currentGroups = null;
            try
            {
                currentGroups = _groupService.GetAllGroups();
            }
            catch (NotFoundException)
            {
            }

            if (currentGroups is null || currentGroups.Count == 0)
            {
                ConsoleUI.WriteError("No groups available to delete.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintGroups(currentGroups);
            ConsoleUI.WriteLine();
        Id:
            string strId = ConsoleUI.Ask("Enter Group Id to delete: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId) || groupId <= 0)
            {
                ConsoleUI.WriteError("Enter a valid number (greater than 0).");
                goto Id;
            }
            ConsoleUI.WriteLine();

            try
            {
                _groupService.DeleteGroup(groupId);
                ConsoleUI.WriteSuccess("Group deleted successfully!");
                ConsoleUI.WriteLine();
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
            ConsoleUI.WriteHeader("UPDATE GROUP", showCancelHint: true);

            List<Group> currentGroups = null;
            try
            {
                currentGroups = _groupService.GetAllGroups();
            }
            catch (NotFoundException)
            {
            }

            if (currentGroups is null || currentGroups.Count == 0)
            {
                ConsoleUI.WriteError("No groups available to update.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintGroups(currentGroups);
            ConsoleUI.WriteLine();

        Id:
            string strId = ConsoleUI.Ask("Enter Group Id to update: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId) || groupId <= 0)
            {
                ConsoleUI.WriteError("Enter a valid number (greater than 0).");
                goto Id;
            }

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
                ConsoleUI.WriteError($"Group with Id {groupId} not found.");
                ConsoleUI.WriteLine();
                return;
            }
            ConsoleUI.WriteLine();

        Name:
            string newName = ConsoleUI.Ask($"Enter new Group Name [grey](Enter to keep '{Markup.Escape(existingGroup.GroupName)}')[/]: ");
            if (!string.IsNullOrWhiteSpace(newName))
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(newName.Trim(), @"^[a-zA-Zа-яА-ЯёЁ]+(-[0-9]+)?$"))
                {
                    ConsoleUI.WriteError("Invalid format. Use only letters, or letters followed by '-' and digits (e.g., PA-103).");
                    goto Name;
                }

                try
                {
                    var existingGroups = _groupService.GetAllGroups();
                    if (existingGroups != null && existingGroups.Any(g => g != null && g.Id != groupId && g.GroupName.Equals(newName.Trim(), StringComparison.OrdinalIgnoreCase)))
                    {
                        ConsoleUI.WriteError($"Group with name '{Markup.Escape(newName.Trim())}' already exists. Please enter another name.");
                        goto Name;
                    }
                }
                catch (NotFoundException) { }
            }
            string finalName = string.IsNullOrWhiteSpace(newName) ? existingGroup.GroupName : newName.Trim();
            ConsoleUI.WriteLine();

        Tc:
            string newTeacher = ConsoleUI.Ask($"Enter new Teacher Name [grey](Enter to keep '{Markup.Escape(existingGroup.Teacher)}')[/]: ");
            if (!string.IsNullOrWhiteSpace(newTeacher) && newTeacher.Any(c => !char.IsLetter(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Only letters and spaces are allowed.");
                goto Tc;
            }
            string finalTeacher = string.IsNullOrWhiteSpace(newTeacher) ? existingGroup.Teacher : newTeacher.Trim();
            ConsoleUI.WriteLine();

            List<Room> availableRooms = null;
            try
            {
                availableRooms = _roomService.GetAllRooms();
            }
            catch (NotFoundException)
            {
            }

            if (availableRooms != null && availableRooms.Count > 0)
            {
                ConsoleUI.WriteLine("[bold yellow]Available Rooms:[/]");
                PrintAvailableRooms(availableRooms);
                ConsoleUI.WriteLine();
            }

        RoomId:
            string newRoomIdStr = ConsoleUI.Ask($"Enter new Room Id [grey](Enter to keep '{existingGroup.RoomId}')[/]: ");
            int finalRoomId = existingGroup.RoomId;
            if (!string.IsNullOrWhiteSpace(newRoomIdStr))
            {
                if (!int.TryParse(newRoomIdStr, out finalRoomId) || finalRoomId <= 0)
                {
                    ConsoleUI.WriteError("Enter a valid number (greater than 0).");
                    goto RoomId;
                }
            }
            ConsoleUI.WriteLine();

            try
            {
                _groupService.UpdateGroup(new Group
                {
                    Id = groupId,
                    GroupName = finalName,
                    Teacher = FormatTeacherName(finalTeacher),
                    RoomId = finalRoomId
                });

                ConsoleUI.WriteSuccess("Group updated successfully!");
                ConsoleUI.WriteLine();

                var updatedGroups = _groupService.GetAllGroups();
                if (updatedGroups != null && updatedGroups.Count > 0)
                {
                    PrintGroups(updatedGroups, highlightId: groupId);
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
            ConsoleUI.WriteHeader("GET GROUP BY ID", showCancelHint: true);

        Id:
            string strId = ConsoleUI.Ask("Enter Group Id: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId) || groupId <= 0)
            {
                ConsoleUI.WriteError("Enter a valid number (greater than 0).");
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
            ConsoleUI.WriteHeader("GROUPS BY TEACHER", showCancelHint: true);

            List<Group> groups = null;
            try
            {
                groups = _groupService.GetAllGroups();
            }
            catch (NotFoundException)
            {
            }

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
            if (string.IsNullOrWhiteSpace(inputTeacher) || inputTeacher.Any(c => !char.IsLetter(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Only letters and spaces are allowed.");
                goto Tc;
            }
            ConsoleUI.WriteLine();

            List<Group> existingGroup;
            try
            {
                existingGroup = _groupService.GetAllGroupsbyTeacher(inputTeacher.Trim());
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            if (existingGroup is null || existingGroup.Count == 0)
            {
                ConsoleUI.WriteError($"No group found with Teacher {Markup.Escape(inputTeacher.Trim())}.");
                ConsoleUI.WriteLine();
                return;
            }

            ConsoleUI.WriteLine($"[bold cyan]{Markup.Escape(inputTeacher.Trim())}'s groups:[/]");
            ConsoleUI.WriteLine();
            PrintGroups(existingGroup);
            ConsoleUI.WriteLine();
        }

        private void ExecuteGetAllGroupsbyRoomId()
        {
            ConsoleUI.WriteHeader("GROUPS BY ROOM ID", showCancelHint: true);

        Id:
            string strId = ConsoleUI.Ask("Enter Room Id: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int roomId) || roomId <= 0)
            {
                ConsoleUI.WriteError("Enter a valid number (greater than 0).");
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

        private void ExecuteSearchGroupsByName()
        {
            ConsoleUI.WriteHeader("SEARCH GROUPS BY NAME", showCancelHint: true);

        Search:
            string input = ConsoleUI.Ask("Enter Group Name to search [grey](or press Enter to show all)[/]: ");
            if (!string.IsNullOrWhiteSpace(input) && input.Any(c => !char.IsLetterOrDigit(c) && c != ' ' && c != '-'))
            {
                ConsoleUI.WriteError("Invalid input. Only letters, digits, spaces, and '-' are allowed.");
                goto Search;
            }
            ConsoleUI.WriteLine();

            try
            {
                var results = _groupService.SearchGroupsbyName(input);
                if (results is null || results.Count == 0)
                {
                    ConsoleUI.WriteError(string.IsNullOrWhiteSpace(input)
                        ? "No groups found in the system."
                        : $"No groups found matching '{Markup.Escape(input.Trim())}'.");
                    ConsoleUI.WriteLine();
                    return;
                }

                PrintGroups(results);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetGroupsbyRoomName()
        {
            ConsoleUI.WriteHeader("GET GROUPS BY ROOM NAME", showCancelHint: true);

        RoomName:
            string inputRoomName = ConsoleUI.Ask("Enter Room Name: ");
            if (string.IsNullOrWhiteSpace(inputRoomName) || inputRoomName.Any(c => !char.IsLetter(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Room Name can only contain letters and spaces.");
                goto RoomName;
            }
            ConsoleUI.WriteLine();

            List<Group> groups;
            try
            {
                groups = _groupService.GetGroupsbyRoomName(inputRoomName.Trim());
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            if (groups is null || groups.Count == 0)
            {
                ConsoleUI.WriteError($"No groups found in room '{Markup.Escape(inputRoomName.Trim())}'.");
                ConsoleUI.WriteLine();
                return;
            }

            ConsoleUI.WriteLine($"[bold cyan]Groups in '{Markup.Escape(groups[0].GroupRoom?.RoomName ?? inputRoomName.Trim())}':[/]");
            ConsoleUI.WriteLine();
            PrintGroups(groups);
            ConsoleUI.WriteLine();
        }

        private void ExecuteGetGroupsByTeacherAndRoomId()
        {
            ConsoleUI.WriteHeader("FILTER GROUPS BY TEACHER & ROOM ID", showCancelHint: true);

        SearchStart:
        Tc:
            string teacherInput = ConsoleUI.Ask("Enter Teacher Name [grey](or press Enter to search only by Room)[/]: ");
            if (!string.IsNullOrWhiteSpace(teacherInput) && teacherInput.Any(c => !char.IsLetter(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Teacher Name can only contain letters and spaces.");
                goto Tc;
            }
            string? teacher = string.IsNullOrWhiteSpace(teacherInput) ? null : teacherInput.Trim();
            ConsoleUI.WriteLine();

        RoomId:
            string roomIdInput = ConsoleUI.Ask("Enter Room Id [grey](or press Enter to search only by Teacher)[/]: ");
            int? roomId = null;
            if (!string.IsNullOrWhiteSpace(roomIdInput))
            {
                if (!int.TryParse(roomIdInput, out int parsedRoomId) || parsedRoomId <= 0)
                {
                    ConsoleUI.WriteError("Enter a valid number (greater than 0).");
                    goto RoomId;
                }
                roomId = parsedRoomId;
            }
            ConsoleUI.WriteLine();

            if (teacher is null && roomId is null)
            {
                ConsoleUI.WriteError("You must enter at least a Teacher Name or a Room Id!");
                ConsoleUI.WriteLine();
                goto SearchStart;
            }

            try
            {
                var results = _groupService.GetGroupsbyTeacherandRoomId(teacher, roomId);
                if (results is null || results.Count == 0)
                {
                    ConsoleUI.WriteError("No groups found matching your criteria.");
                    ConsoleUI.WriteLine();
                    return;
                }

                PrintGroups(results);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteDeleteAll()
        {
            ConsoleUI.WriteHeader("DELETE ALL GROUPS", showCancelHint: true);

            List<Group> currentGroups = null;
            try
            {
                currentGroups = _groupService.GetAllGroups();
            }
            catch (NotFoundException)
            {
            }

            if (currentGroups is null || currentGroups.Count == 0)
            {
                ConsoleUI.WriteError("No groups available to delete.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintGroups(currentGroups);
            ConsoleUI.WriteLine();

        Confirm:
            string confirm = ConsoleUI.Ask($"Are you sure you want to delete ALL [cyan]{currentGroups.Count}[/] group(s)? (y/n): ");
            if (confirm.Equals("n", StringComparison.OrdinalIgnoreCase))
            {
                ConsoleUI.WriteLine("[yellow]Deletion cancelled.[/]");
                ConsoleUI.WriteLine();
                return;
            }
            if (!confirm.Equals("y", StringComparison.OrdinalIgnoreCase))
            {
                ConsoleUI.WriteError("Please enter 'y' for yes or 'n' for no.");
                goto Confirm;
            }

            try
            {
                _groupService.DeleteAllGroups();
                ConsoleUI.WriteSuccess("All groups have been deleted successfully!");
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteSort()
        {
            ConsoleUI.WriteHeader("SORT GROUPS", showCancelHint: true);

            try
            {
                var fieldOptions = new List<(EnumGroupSortField Value, string Key, string Description)>
        {
            (EnumGroupSortField.GroupName, "1", "Sort by Group Name"),
            (EnumGroupSortField.Teacher, "2", "Sort by Teacher Name"),
            (EnumGroupSortField.RoomName, "3", "Sort by Room Name"),
            (EnumGroupSortField.RoomId, "4", "Sort by Room Id")
        };

                ConsoleUI.WriteLine("[bold yellow]Step 1: Choose field to sort by:[/]");
                ConsoleUI.WriteLine();
                EnumGroupSortField selectedField = ConsoleUI.SelectFromTable(fieldOptions, allowCancel: true);
                ConsoleUI.WriteLine();

                var directionOptions = new List<(EnumSortDirection Value, string Key, string Description)>
        {
            (EnumSortDirection.Ascending, "1", "Ascending (A-Z / Low to High)"),
            (EnumSortDirection.Descending, "2", "Descending (Z-A / High to Low)")
        };

                ConsoleUI.WriteLine("[bold yellow]Step 2: Choose sort direction:[/]");
                ConsoleUI.WriteLine();
                EnumSortDirection selectedDirection = ConsoleUI.SelectFromTable(directionOptions, allowCancel: true);
                ConsoleUI.WriteLine();

                List<Group> sortedGroups = _groupService.SortGroups(selectedField, selectedDirection);
                ConsoleUI.WriteLine($"[bold cyan]Sorted by {selectedField} ({selectedDirection})[/]");
                ConsoleUI.WriteLine();
                PrintGroups(sortedGroups);
                ConsoleUI.WriteLine();
            }
            catch (ConsoleUI.OperationCancelledException)
            {
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
            }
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

        private static string FormatTeacherName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            var words = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++)
            {
                words[i] = char.ToUpper(words[i][0]) + words[i].Substring(1).ToLower();
            }

            return string.Join(" ", words);
        }
    }
}