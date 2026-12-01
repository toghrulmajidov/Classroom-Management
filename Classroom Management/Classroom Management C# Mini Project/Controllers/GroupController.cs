using Classroom_Management_C__Mini_Project.Helpers;
using Classroom_Management_C__Mini_Project.Helpers.Enums;
using Domain.Entity;
using Service.GroupService.Interfaces;
using Service.Helpers.Exceptions;
using Service.RoomService.Interfaces;
using Spectre.Console;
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

                string choice = ConsoleUI.Ask("Select an option: ", allowCancel: false);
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
                                ExecuteSearchGroupsByName();
                                break;
                            case EnumGroup.RoomWithGroups:
                                ExecuteGetRoomWithGroups();
                                break;
                            case EnumGroup.GroupsByRoomName:
                                ExecuteGetGroupsbyRoomName();
                                break;
                            case EnumGroup.GroupsByTeacherAndRoomId:
                                ExecuteGetGroupsByTeacherAndRoomId();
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
                        // if esc return to menu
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
            string inputName = ConsoleUI.Ask("Enter Group Name (e.g. PA-103 or Alpha): ");
            if (string.IsNullOrWhiteSpace(inputName) || !System.Text.RegularExpressions.Regex.IsMatch(inputName.Trim(), @"^[a-zA-Zа-яА-ЯёЁ]+(-[0-9]+)?$"))
            {
                ConsoleUI.WriteError("Invalid format. Use only letters, or letters followed by '-' and digits (e.g., PA-103).");
                goto Name;
            }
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
                ConsoleUI.WriteError(ex.Message);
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
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int groupId) || groupId < 0)
            {
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
                goto Id;
            }

            Group existingGroup = _groupService.GetGroupById(groupId);
            if (existingGroup is null)
            {
                ConsoleUI.WriteError($"Group with Id {groupId} not found.");
                ConsoleUI.WriteLine();
                return;
            }
            ConsoleUI.WriteLine();

        Name:
            string newName = ConsoleUI.Ask($"Enter new Group Name [grey](Enter to keep '{Markup.Escape(existingGroup.GroupName)}')[/]: ");
            if (!string.IsNullOrWhiteSpace(newName) && !System.Text.RegularExpressions.Regex.IsMatch(newName.Trim(), @"^[a-zA-Zа-яА-ЯёЁ]+(-[0-9]+)?$"))
            {
                ConsoleUI.WriteError("Invalid format. Use only letters, or letters followed by '-' and digits (e.g., PA-103).");
                goto Name;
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
                if (!int.TryParse(newRoomIdStr, out finalRoomId) || finalRoomId < 0)
                {
                    ConsoleUI.WriteError("Enter a valid number (0 or greater).");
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
                    Teacher = finalTeacher,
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
            if (string.IsNullOrWhiteSpace(inputTeacher) || inputTeacher.Any(c => !char.IsLetter(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Only letters and spaces are allowed.");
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

        private void ExecuteGetRoomWithGroups()
        {
            ConsoleUI.WriteHeader("ROOM & GROUPS BY GROUP ID", showCancelHint: true);

        GroupId:
            string strGroupId = ConsoleUI.Ask("Enter Group Id: ");
            if (string.IsNullOrWhiteSpace(strGroupId) || !int.TryParse(strGroupId, out int groupId) || groupId < 0)
            {
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
                goto GroupId;
            }
            ConsoleUI.WriteLine();

            List<Group> groups;
            Room room;

            try
            {
                groups = _groupService.GetRoomWithGroupsByGroupId(groupId);
                if (groups is null || groups.Count == 0)
                {
                    ConsoleUI.WriteError($"No data found for Group Id {groupId}.");
                    ConsoleUI.WriteLine();
                    return;
                }

                room = groups[0].GroupRoom ?? _roomService.GetRoomById(groups[0].RoomId);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            ConsoleUI.WriteLine("[bold yellow]Room Details:[/]");
            var roomTable = new Table()
                .Border(TableBorder.Rounded)
                .BorderColor(Color.Grey);

            roomTable.AddColumn("[bold yellow]Id[/]");
            roomTable.AddColumn("[bold yellow]Room Name[/]");
            roomTable.AddColumn("[bold yellow]Capacity[/]");
            roomTable.AddColumn("[bold yellow]Floor[/]");

            roomTable.AddRow(
                $"[yellow]{room.Id}[/]",
                $"[cyan]{Markup.Escape(room.RoomName)}[/]",
                room.Capacity.ToString(),
                room.Floor.ToString()
            );

            ConsoleUI.WriteWidget(roomTable);
            ConsoleUI.WriteLine();

            ConsoleUI.WriteLine($"[bold cyan]All Groups in '{Markup.Escape(room.RoomName)}':[/]");
            PrintGroups(groups, highlightId: groupId);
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
                if (!int.TryParse(roomIdInput, out int parsedRoomId) || parsedRoomId < 0)
                {
                    ConsoleUI.WriteError("Enter a valid number (0 or greater).");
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