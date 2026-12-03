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
    public class RoomController
    {
        private readonly IRoomService _roomService;
        private readonly IGroupService _groupService;

        public RoomController(IRoomService roomService, IGroupService groupService)
        {
            _roomService = roomService;
            _groupService = groupService;
        }

        public void RoomMenu()
        {
            var menuItems = new List<(EnumRoom Value, string Key, string Description)>
            {
                (EnumRoom.Create, "1", "Create Room"),
                (EnumRoom.Update, "2", "Update Room"),
                (EnumRoom.Delete, "3", "Delete Room"),
                (EnumRoom.All, "4", "Get All Rooms"),
                (EnumRoom.ById, "5", "Get Room By Id"),
                (EnumRoom.ByCapacity, "6", "Get Rooms By Capacity"),
                (EnumRoom.ByFloor, "7", "Get Rooms By Floor"),
                (EnumRoom.ByNameOrFloor, "8", "Get Rooms By Name Or Floor"),
                (EnumRoom.SearchName, "9", "Search Rooms By Name"),
                (EnumRoom.RoomWithGroups, "10", "Get Room with its Groups"),
                (EnumRoom.DeleteAll, "11", "Delete All Rooms"),
                (EnumRoom.Sort, "12", "Sort Rooms"),
                (EnumRoom.Exit, "0", "Back")
            };

            while (true)
            {
                ConsoleUI.ClearScreen();
                ConsoleUI.WriteHeader("ROOM MENU");

                EnumRoom selectedOption = ConsoleUI.SelectFromTable(menuItems);
                ConsoleUI.WriteLine();

                try
                {
                    switch (selectedOption)
                    {
                        case EnumRoom.Create:
                            ExecuteCreate();
                            break;
                        case EnumRoom.Update:
                            ExecuteUpdate();
                            break;
                        case EnumRoom.Delete:
                            ExecuteDelete();
                            break;
                        case EnumRoom.All:
                            ExecuteGetAll();
                            break;
                        case EnumRoom.ById:
                            ExecuteGetById();
                            break;
                        case EnumRoom.ByCapacity:
                            ExecuteGetByCapacity();
                            break;
                        case EnumRoom.ByFloor:
                            ExecuteGetByFloor();
                            break;
                        case EnumRoom.ByNameOrFloor:
                            ExecuteGetByNameOrFloor();
                            break;
                        case EnumRoom.SearchName:
                            ExecuteSearchRoomsByName();
                            break;
                        case EnumRoom.RoomWithGroups:
                            ExecuteGetRoomWithGroups();
                            break;
                        case EnumRoom.DeleteAll:
                            ExecuteDeleteAll();
                            break;
                        case EnumRoom.Sort:
                            ExecuteSort();
                            break;
                        case EnumRoom.Exit:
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
            ConsoleUI.WriteHeader("CREATE ROOM", showCancelHint: true);

        Name:
            string inputName = ConsoleUI.Ask("Enter Room Name: ");
            if (string.IsNullOrWhiteSpace(inputName) || inputName.Any(c => !char.IsLetter(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Room Name can only contain letters and spaces (no digits).");
                goto Name;
            }

            try
            {
                var existingRooms = _roomService.GetAllRooms();
                if (existingRooms != null && existingRooms.Any(r => r != null && r.RoomName.Equals(inputName.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    ConsoleUI.WriteError($"Room with name '{Markup.Escape(inputName.Trim())}' already exists. Please enter another name.");
                    goto Name;
                }
            }
            catch (NotFoundException) { }
            ConsoleUI.WriteLine();

        Capacity:
            string strCapacity = ConsoleUI.Ask("Enter Room Capacity (1 - 100): ");
            if (string.IsNullOrWhiteSpace(strCapacity) || !int.TryParse(strCapacity, out int capacity) || capacity < 1 || capacity > 100)
            {
                ConsoleUI.WriteError("Invalid input. Capacity must be a number between 1 and 100.");
                goto Capacity;
            }
            ConsoleUI.WriteLine();

        Floor:
            string strFloor = ConsoleUI.Ask("Enter Room Floor (-5 - 100): ");
            if (string.IsNullOrWhiteSpace(strFloor) || !int.TryParse(strFloor, out int floor) || floor < -5 || floor > 100)
            {
                ConsoleUI.WriteError("Invalid input. Floor must be a number between -5 and 100.");
                goto Floor;
            }
            ConsoleUI.WriteLine();

            try
            {
                _roomService.CreateRoom(new Room
                {
                    RoomName = inputName.Trim(),
                    Capacity = capacity,
                    Floor = floor
                });

                ConsoleUI.WriteSuccess("Room created successfully!");
                ConsoleUI.WriteLine();

                var allRooms = _roomService.GetAllRooms();
                int? createdId = allRooms?.LastOrDefault()?.Id;
                PrintRooms(allRooms, "No rooms found.", highlightId: createdId);
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                ConsoleUI.WriteError(shortEx.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteUpdate()
        {
            ConsoleUI.WriteHeader("UPDATE ROOM", showCancelHint: true);

            List<Room> currentRooms = null;
            try
            {
                currentRooms = _roomService.GetAllRooms();
            }
            catch (NotFoundException)
            {
            }

            if (currentRooms is null || currentRooms.Count == 0)
            {
                ConsoleUI.WriteError("No rooms available to update.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintRooms(currentRooms, string.Empty);
            ConsoleUI.WriteLine();

        Id:
            string strId = ConsoleUI.Ask("Enter Room Id: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int roomId) || roomId <= 0)
            {
                ConsoleUI.WriteError("Enter a valid number (1 or greater).");
                goto Id;
            }
            ConsoleUI.WriteLine();

            Room existingRoom;
            try
            {
                existingRoom = _roomService.GetRoomById(roomId);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                ConsoleUI.WriteError(shortEx.Message);
                ConsoleUI.WriteLine();
                return;
            }

            if (existingRoom is null)
            {
                ConsoleUI.WriteError($"No room found with Id {roomId}.");
                ConsoleUI.WriteLine();
                return;
            }

        NameInput:
            string inputName = ConsoleUI.Ask($"Enter Name [grey](Enter to keep '{Markup.Escape(existingRoom.RoomName)}')[/]: ");
            string finalName;
            if (string.IsNullOrWhiteSpace(inputName))
            {
                finalName = existingRoom.RoomName;
            }
            else if (inputName.Any(c => !char.IsLetter(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Room Name can only contain letters and spaces.");
                goto NameInput;
            }
            else
            {
                try
                {
                    var existingRooms = _roomService.GetAllRooms();
                    if (existingRooms != null && existingRooms.Any(r => r != null && r.Id != roomId && r.RoomName.Equals(inputName.Trim(), StringComparison.OrdinalIgnoreCase)))
                    {
                        ConsoleUI.WriteError($"Room with name '{Markup.Escape(inputName.Trim())}' already exists. Please enter another name.");
                        goto NameInput;
                    }
                }
                catch (NotFoundException) { }

                finalName = inputName.Trim();
            }
            ConsoleUI.WriteLine();

        Capacity:
            string newCapacityStr = ConsoleUI.Ask($"Enter new Capacity (1 - 100) [grey](Enter to keep '{existingRoom.Capacity}')[/]: ");
            int finalCapacity = existingRoom.Capacity;
            if (!string.IsNullOrWhiteSpace(newCapacityStr))
            {
                if (!int.TryParse(newCapacityStr, out finalCapacity) || finalCapacity < 1 || finalCapacity > 100)
                {
                    ConsoleUI.WriteError("Invalid input. Capacity must be a number between 1 and 100.");
                    goto Capacity;
                }
            }
            ConsoleUI.WriteLine();

        Floor:
            string newFloorStr = ConsoleUI.Ask($"Enter new Floor (-5 - 100) [grey](Enter to keep '{existingRoom.Floor}')[/]: ");
            int finalFloor = existingRoom.Floor;
            if (!string.IsNullOrWhiteSpace(newFloorStr))
            {
                if (!int.TryParse(newFloorStr, out finalFloor) || finalFloor < -5 || finalFloor > 100)
                {
                    ConsoleUI.WriteError("Invalid input. Floor must be a number between -5 and 100.");
                    goto Floor;
                }
            }
            ConsoleUI.WriteLine();

            try
            {
                _roomService.UpdateRoom(new Room
                {
                    Id = roomId,
                    RoomName = finalName,
                    Capacity = finalCapacity,
                    Floor = finalFloor
                });

                ConsoleUI.WriteSuccess("Room updated successfully!");
                ConsoleUI.WriteLine();

                var allRooms = _roomService.GetAllRooms();
                PrintRooms(allRooms, "No rooms found.", highlightId: roomId);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                ConsoleUI.WriteError(ex.Message);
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
            ConsoleUI.WriteHeader("DELETE ROOM", showCancelHint: true);

            List<Room> currentRooms = null;
            try
            {
                currentRooms = _roomService.GetAllRooms();
            }
            catch (NotFoundException)
            {
            }

            if (currentRooms is null || currentRooms.Count == 0)
            {
                ConsoleUI.WriteError("No rooms available to delete.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintRooms(currentRooms, string.Empty);
            ConsoleUI.WriteLine();
        Id:
            string strId = ConsoleUI.Ask("Enter Room Id to delete: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int roomId) || roomId <= 0)
            {
                ConsoleUI.WriteError("Enter a valid number (1 or greater).");
                goto Id;
            }
            ConsoleUI.WriteLine();

            try
            {
                List<Group> assignedGroups = new List<Group>();
                try
                {
                    assignedGroups = _groupService.GetAllGroupsbyRoomId(roomId);
                }
                catch (NotFoundException)
                {
                    // No groups assigned to this room
                }

                if (assignedGroups != null && assignedGroups.Count > 0)
                {
                    var warningPanel = new Panel(
                        $"[yellow]A group ({assignedGroups.Count}) is assigned to this room.\n" +
                        "Deleting the room will also delete the assigned group(s).[/]")
                        .Header("[bold red]Warning[/]")
                        .Border(BoxBorder.Rounded)
                        .BorderColor(Color.Yellow)
                        .Padding(2, 1);

                    ConsoleUI.WriteWidget(warningPanel);
                    ConsoleUI.WriteLine();

                Choice:
                    string choice = ConsoleUI.Ask("Continue? [yellow](y/n)[/]: ").ToLower();
                    ConsoleUI.WriteLine();

                    if (choice == "y" || choice == "yes")
                    {
                        foreach (var group in assignedGroups)
                        {
                            _groupService.DeleteGroup(group.Id);
                        }

                        _roomService.DeleteRoom(roomId);
                        ConsoleUI.WriteSuccess("Room and assigned group(s) deleted!");
                        ConsoleUI.WriteLine();

                        var remainingRooms = _roomService.GetAllRooms();
                        PrintRooms(remainingRooms, "No rooms left.");
                    }
                    else if (choice == "n" || choice == "no")
                    {
                        ConsoleUI.WriteLine("[yellow]Cancelled. Returning to menu.[/]");
                        ConsoleUI.WriteLine();
                        return;
                    }
                    else
                    {
                        ConsoleUI.WriteError("Please enter 'y' or 'n'.");
                        goto Choice;
                    }
                }
                else
                {
                    _roomService.DeleteRoom(roomId);
                    ConsoleUI.WriteSuccess("Room deleted successfully!");
                    ConsoleUI.WriteLine();

                    var remainingRooms = _roomService.GetAllRooms();
                    PrintRooms(remainingRooms, "No rooms left.");
                }
            }
            catch (ArgumentOutOfRangeException ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                ConsoleUI.WriteError(shortEx.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetAll()
        {
            ConsoleUI.WriteHeader("ALL ROOMS");

            try
            {
                List<Room> rooms = _roomService.GetAllRooms();
                PrintRooms(rooms, "No rooms found.");
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                ConsoleUI.WriteError(shortEx.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetById()
        {
            ConsoleUI.WriteHeader("GET ROOM BY ID", showCancelHint: true);

        Id:
            string strId = ConsoleUI.Ask("Enter Room Id: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int roomId) || roomId <= 0)
            {
                ConsoleUI.WriteError("Enter a valid number (1 or greater).");
                goto Id;
            }
            ConsoleUI.WriteLine();

            try
            {
                Room room = _roomService.GetRoomById(roomId);
                if (room is null)
                {
                    ConsoleUI.WriteError($"No room found with Id {roomId}.");
                    ConsoleUI.WriteLine();
                    return;
                }

                PrintRoom(room);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                ConsoleUI.WriteError(shortEx.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetByCapacity()
        {
            ConsoleUI.WriteHeader("GET ROOMS BY CAPACITY", showCancelHint: true);

        Cap:
            string inputCap = ConsoleUI.Ask("Enter Capacity (1 - 100): ");
            if (string.IsNullOrWhiteSpace(inputCap) || !int.TryParse(inputCap, out int capacity) || capacity < 1 || capacity > 100)
            {
                ConsoleUI.WriteError("Invalid input. Capacity must be a number between 1 and 100.");
                goto Cap;
            }
            ConsoleUI.WriteLine();

            try
            {
                List<Room> rooms = _roomService.GetRoomsByCapacity(capacity);
                PrintRooms(rooms, $"No rooms found for capacity {capacity}.");
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                ConsoleUI.WriteError(shortEx.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetByFloor()
        {
            ConsoleUI.WriteHeader("GET ROOMS BY FLOOR", showCancelHint: true);

        Fl:
            string inputFloor = ConsoleUI.Ask("Enter Floor (-5 - 100): ");
            if (string.IsNullOrWhiteSpace(inputFloor) || !int.TryParse(inputFloor, out int floor) || floor < -5 || floor > 100)
            {
                ConsoleUI.WriteError("Invalid input. Floor must be a number between -5 and 100.");
                goto Fl;
            }
            ConsoleUI.WriteLine();

            try
            {
                List<Room> rooms = _roomService.GetRoomsByFloor(floor);
                PrintRooms(rooms, $"No rooms found on floor {floor}.");
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                ConsoleUI.WriteError(shortEx.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetByNameOrFloor()
        {
            ConsoleUI.WriteHeader("GET ROOMS BY NAME OR FLOOR", showCancelHint: true);

        Input:
            string input = ConsoleUI.Ask("Enter Room Name [grey](letters)[/] or Floor [grey](-5 - 100)[/]: ");

            if (string.IsNullOrWhiteSpace(input))
            {
                ConsoleUI.WriteError("Input cannot be empty. Enter letters for Name or digits for Floor.");
                goto Input;
            }

            string trimmed = input.Trim();
            bool isFloor = int.TryParse(trimmed, out int floor);
            bool isName = trimmed.All(c => char.IsLetter(c) || c == ' ');

            if (!isFloor && !isName)
            {
                ConsoleUI.WriteError("Invalid input. Enter only letters/spaces for Name or a valid number for Floor.");
                goto Input;
            }
            ConsoleUI.WriteLine();

            try
            {
                if (isFloor)
                {
                    if (floor < -5 || floor > 100)
                    {
                        ConsoleUI.WriteError("Invalid input. Floor must be a number between -5 and 100.");
                        goto Input;
                    }

                    List<Room> rooms = _roomService.GetRoomsByNameOrFloor("Floor", floor.ToString());
                    PrintRooms(rooms, $"No rooms found on floor {floor}.");
                }
                else
                {
                    List<Room> rooms = _roomService.GetRoomsByNameOrFloor("Name", trimmed);
                    PrintRooms(rooms, $"No rooms found with name '{Markup.Escape(trimmed)}'.");
                }
            }
            catch (Exception ex)
            {
                NotFoundException shortEx = new NotFoundException(ex.Message);
                ConsoleUI.WriteError(shortEx.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteSearchRoomsByName()
        {
            ConsoleUI.WriteHeader("SEARCH ROOMS BY NAME", showCancelHint: true);

        Search:
            string input = ConsoleUI.Ask("Enter Room Name to search [grey](or press Enter to show all)[/]: ");
            if (!string.IsNullOrWhiteSpace(input) && input.Any(c => !char.IsLetter(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Only letters and spaces are allowed.");
                goto Search;
            }
            ConsoleUI.WriteLine();

            try
            {
                var results = _roomService.SearchRoomsByName(input);
                PrintRooms(results, string.IsNullOrWhiteSpace(input)
                    ? "No rooms found in the system."
                    : $"No rooms found matching '{Markup.Escape(input.Trim())}'.");
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetRoomWithGroups()
        {
            ConsoleUI.WriteHeader("ROOM WITH ITS GROUPS", showCancelHint: true);

        RoomId:
            string strRoomId = ConsoleUI.Ask("Enter Room Id: ");
            if (string.IsNullOrWhiteSpace(strRoomId) || !int.TryParse(strRoomId, out int roomId) || roomId <= 0)
            {
                ConsoleUI.WriteError("Enter a valid number (1 or greater).");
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
                    ConsoleUI.WriteError($"No room found with Id {roomId}.");
                    ConsoleUI.WriteLine();
                    return;
                }

                groups = _roomService.GetRoomWithGroupsByRoomId(roomId);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            ConsoleUI.WriteLine("[bold yellow]Room Details:[/]");
            PrintRoom(room);
            ConsoleUI.WriteLine();

            ConsoleUI.WriteLine($"[bold cyan]Groups in '{Markup.Escape(room.RoomName)}':[/]");
            if (groups is null || groups.Count == 0)
            {
                ConsoleUI.WriteLine("[grey]No groups assigned to this room yet.[/]");
            }
            else
            {
                PrintRoomGroups(groups);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteDeleteAll()
        {
            ConsoleUI.WriteHeader("DELETE ALL ROOMS", showCancelHint: true);

            List<Room> currentRooms = null;
            try
            {
                currentRooms = _roomService.GetAllRooms();
            }
            catch (NotFoundException)
            {
            }

            if (currentRooms is null || currentRooms.Count == 0)
            {
                ConsoleUI.WriteError("No rooms available to delete.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintRooms(currentRooms, string.Empty);
            ConsoleUI.WriteLine();

            int linkedGroupsCount = 0;
            try
            {
                var allGroups = _groupService.GetAllGroups();
                if (allGroups != null)
                    linkedGroupsCount = allGroups.Count;
            }
            catch (NotFoundException)
            {
            }

            if (linkedGroupsCount > 0)
            {
                ConsoleUI.WriteLine($"[bold yellow]Warning:[/] Deleting all rooms will also delete [cyan]{linkedGroupsCount}[/] assigned group(s)!");
            }

        Confirm:
            string confirm = ConsoleUI.Ask($"Are you sure you want to delete ALL [cyan]{currentRooms.Count}[/] room(s)? (y/n): ");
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
                _roomService.DeleteAllRooms();
                ConsoleUI.WriteSuccess("All rooms have been deleted successfully!");
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteSort()
        {
            ConsoleUI.WriteHeader("SORT ROOMS", showCancelHint: true);

            try
            {
                var fieldOptions = new List<(EnumRoomSortField Value, string Key, string Description)>
        {
            (EnumRoomSortField.RoomName, "1", "Sort by Room Name"),
            (EnumRoomSortField.Capacity, "2", "Sort by Capacity"),
            (EnumRoomSortField.Floor, "3", "Sort by Floor"),
            (EnumRoomSortField.GroupCount, "4", "Sort by Group Count")
        };

                ConsoleUI.WriteLine("[bold yellow]Step 1: Choose field to sort by:[/]");
                ConsoleUI.WriteLine();
                EnumRoomSortField selectedField = ConsoleUI.SelectFromTable(fieldOptions, allowCancel: true);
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

                List<Room> sortedRooms = _roomService.SortRooms(selectedField, selectedDirection);
                bool showGroupCount = selectedField == EnumRoomSortField.GroupCount;

                ConsoleUI.WriteLine($"[bold cyan]Sorted by {selectedField} ({selectedDirection})[/]");
                ConsoleUI.WriteLine();
                PrintRooms(sortedRooms, "No rooms found.", showGroupCount: showGroupCount);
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

        private static void PrintRoomGroups(List<Group> groups)
        {
            var table = new Table()
                .Border(TableBorder.Rounded)
                .BorderColor(Color.Grey);

            table.AddColumn("[bold yellow]Id[/]");
            table.AddColumn("[bold yellow]Group Name[/]");
            table.AddColumn("[bold yellow]Teacher[/]");

            foreach (var group in groups)
            {
                if (group is null) continue;
                table.AddRow(
                    $"[yellow]{group.Id}[/]",
                    $"[cyan]{Markup.Escape(group.GroupName)}[/]",
                    Markup.Escape(group.Teacher)
                );
            }

            ConsoleUI.WriteWidget(table);
        }

        private void PrintRooms(List<Room> rooms, string emptyMessage, int? highlightId = null, bool showGroupCount = false)
        {
            if (rooms is null || rooms.Count == 0)
            {
                ConsoleUI.WriteError(string.IsNullOrWhiteSpace(emptyMessage) ? "No rooms found." : emptyMessage);
                return;
            }

            List<Group> allGroups = new List<Group>();
            if (showGroupCount)
            {
                try
                {
                    allGroups = _groupService.GetAllGroups() ?? new List<Group>();
                }
                catch (NotFoundException)
                {
                }
            }

            var table = new Table()
                .Border(TableBorder.Rounded)
                .BorderColor(Color.Grey);

            table.AddColumn("[bold yellow]Id[/]");
            table.AddColumn("[bold yellow]Room Name[/]");
            table.AddColumn("[bold yellow]Capacity[/]");
            table.AddColumn("[bold yellow]Floor[/]");

            if (showGroupCount)
            {
                table.AddColumn("[bold yellow]Group Count[/]");
            }

            foreach (var room in rooms)
            {
                if (room is null) continue;

                bool isHighlighted = highlightId.HasValue && room.Id == highlightId.Value;

                string idText = isHighlighted ? $"[bold green]{room.Id}[/]" : $"[yellow]{room.Id}[/]";
                string nameText = isHighlighted ? $"[bold green]{Markup.Escape(room.RoomName)}[/]" : $"[cyan]{Markup.Escape(room.RoomName)}[/]";
                string capText = isHighlighted ? $"[bold green]{room.Capacity}[/]" : room.Capacity.ToString();
                string floorText = isHighlighted ? $"[bold green]{room.Floor}[/]" : room.Floor.ToString();

                if (showGroupCount)
                {
                    int count = allGroups.Count(g => g != null && g.RoomId == room.Id);
                    string countText = count > 0 ? $"[green]{count}[/]" : "[grey]0[/]";

                    table.AddRow(idText, nameText, capText, floorText, countText);
                }
                else
                {
                    table.AddRow(idText, nameText, capText, floorText);
                }
            }

            ConsoleUI.WriteWidget(table);
        }

        private void PrintRoom(Room room, int? highlightId = null)
        {
            if (room is null) return;
            PrintRooms(new List<Room> { room }, "No room found.", highlightId);
        }
    }
}