using Classroom_Management_C__Mini_Project.Helpers;
using Classroom_Management_C__Mini_Project.Helpers.Enums;
using Domain.Entity;
using Service.GroupService.Interfaces;
using Service.Helpers;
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
                        case EnumRoom.Create: ExecuteCreate(); break;
                        case EnumRoom.Update: ExecuteUpdate(); break;
                        case EnumRoom.Delete: ExecuteDelete(); break;
                        case EnumRoom.All: ExecuteGetAll(); break;
                        case EnumRoom.ById: ExecuteGetById(); break;
                        case EnumRoom.ByCapacity: ExecuteGetByCapacity(); break;
                        case EnumRoom.ByFloor: ExecuteGetByFloor(); break;
                        case EnumRoom.ByNameOrFloor: ExecuteGetByNameOrFloor(); break;
                        case EnumRoom.SearchName: ExecuteSearchRoomsByName(); break;
                        case EnumRoom.RoomWithGroups: ExecuteGetRoomWithGroups(); break;
                        case EnumRoom.DeleteAll: ExecuteDeleteAll(); break;
                        case EnumRoom.Sort: ExecuteSort(); break;
                        case EnumRoom.Exit:
                            ConsoleUI.WriteLine("[yellow]Going back...[/]");
                            ConsoleUI.Pause();
                            return;
                    }
                }
                catch (OperationCancelledException)
                {
                    // Return to menu on ESC
                }

                ConsoleUI.Pause();
            }
        }

        private void ExecuteCreate()
        {
            ConsoleUI.WriteHeader("CREATE ROOM", showCancelHint: true);

            string roomName = PromptUniqueRoomName("Enter Room Name: ", allowEmpty: false)!;
            ConsoleUI.WriteLine();

            int capacity = InputValidator.PromptInt(
                "Enter Room Capacity (1 - 100): ", 1, 100,
                "Invalid input. Capacity must be a number between 1 and 100.");
            ConsoleUI.WriteLine();

            int floor = InputValidator.PromptInt(
                "Enter Room Floor (-5 - 100): ", -5, 100,
                "Invalid input. Floor must be a number between -5 and 100.");
            ConsoleUI.WriteLine();

            try
            {
                _roomService.CreateRoom(new Room
                {
                    RoomName = roomName,
                    Capacity = capacity,
                    Floor = floor
                });

                ConsoleUI.WriteSuccess("Room created successfully!");
                ConsoleUI.WriteLine();

                var allRooms = TryGetAllRooms();
                int? createdId = allRooms.LastOrDefault()?.Id;
                PrintRooms(allRooms, "No rooms found.", highlightId: createdId);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteUpdate()
        {
            ConsoleUI.WriteHeader("UPDATE ROOM", showCancelHint: true);

            var currentRooms = TryGetAllRooms();
            if (currentRooms.Count == 0)
            {
                ConsoleUI.WriteError("No rooms available to update.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintRooms(currentRooms, string.Empty);
            ConsoleUI.WriteLine();

            int roomId = InputValidator.PromptInt(
                "Enter Room Id: ", 1, int.MaxValue,
                "Enter a valid number (1 or greater).");
            ConsoleUI.WriteLine();

            Room existingRoom;
            try
            {
                existingRoom = _roomService.GetRoomById(roomId);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
                return;
            }

            if (existingRoom is null)
            {
                ConsoleUI.WriteError($"No room found with Id {roomId}.");
                ConsoleUI.WriteLine();
                return;
            }

            string? newName = PromptUniqueRoomName(
                $"Enter Name [grey](Enter to keep '{Markup.Escape(existingRoom.RoomName)}')[/]: ",
                allowEmpty: true,
                excludeRoomId: roomId);
            string finalName = newName ?? existingRoom.RoomName;
            ConsoleUI.WriteLine();

            int? newCapacity = InputValidator.PromptOptionalInt(
                $"Enter new Capacity (1 - 100) [grey](Enter to keep '{existingRoom.Capacity}')[/]: ",
                1, 100,
                "Invalid input. Capacity must be a number between 1 and 100.");
            int finalCapacity = newCapacity ?? existingRoom.Capacity;
            ConsoleUI.WriteLine();

            int? newFloor = InputValidator.PromptOptionalInt(
                $"Enter new Floor (-5 - 100) [grey](Enter to keep '{existingRoom.Floor}')[/]: ",
                -5, 100,
                "Invalid input. Floor must be a number between -5 and 100.");
            int finalFloor = newFloor ?? existingRoom.Floor;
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

                PrintRooms(TryGetAllRooms(), "No rooms found.", highlightId: roomId);
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteDelete()
        {
            ConsoleUI.WriteHeader("DELETE ROOM", showCancelHint: true);

            var currentRooms = TryGetAllRooms();
            if (currentRooms.Count == 0)
            {
                ConsoleUI.WriteError("No rooms available to delete.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintRooms(currentRooms, string.Empty);
            ConsoleUI.WriteLine();

            int roomId = InputValidator.PromptInt(
                "Enter Room Id to delete: ", 1, int.MaxValue,
                "Enter a valid number (1 or greater).");
            ConsoleUI.WriteLine();

            try
            {
                var assignedGroups = TryGetGroupsByRoomId(roomId);

                if (assignedGroups.Count > 0)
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

                    bool confirmed = InputValidator.PromptYesNo("Continue? [yellow](y/n)[/]: ");
                    ConsoleUI.WriteLine();

                    if (!confirmed)
                    {
                        ConsoleUI.WriteLine("[yellow]Cancelled. Returning to menu.[/]");
                        ConsoleUI.WriteLine();
                        return;
                    }

                    foreach (var group in assignedGroups)
                    {
                        _groupService.DeleteGroup(group.Id);
                    }

                    _roomService.DeleteRoom(roomId);
                    ConsoleUI.WriteSuccess("Room and assigned group(s) deleted!");
                }
                else
                {
                    _roomService.DeleteRoom(roomId);
                    ConsoleUI.WriteSuccess("Room deleted successfully!");
                }

                ConsoleUI.WriteLine();
                PrintRooms(TryGetAllRooms(), "No rooms left.");
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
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
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetById()
        {
            ConsoleUI.WriteHeader("GET ROOM BY ID", showCancelHint: true);

            int roomId = InputValidator.PromptInt(
                "Enter Room Id: ", 1, int.MaxValue,
                "Enter a valid number (1 or greater).");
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
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetByCapacity()
        {
            ConsoleUI.WriteHeader("GET ROOMS BY CAPACITY", showCancelHint: true);

            int capacity = InputValidator.PromptInt(
                "Enter Capacity (1 - 100): ", 1, 100,
                "Invalid input. Capacity must be a number between 1 and 100.");
            ConsoleUI.WriteLine();

            try
            {
                List<Room> rooms = _roomService.GetRoomsByCapacity(capacity);
                PrintRooms(rooms, $"No rooms found for capacity {capacity}.");
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetByFloor()
        {
            ConsoleUI.WriteHeader("GET ROOMS BY FLOOR", showCancelHint: true);

            int floor = InputValidator.PromptInt(
                "Enter Floor (-5 - 100): ", -5, 100,
                "Invalid input. Floor must be a number between -5 and 100.");
            ConsoleUI.WriteLine();

            try
            {
                List<Room> rooms = _roomService.GetRoomsByFloor(floor);
                PrintRooms(rooms, $"No rooms found on floor {floor}.");
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteGetByNameOrFloor()
        {
            ConsoleUI.WriteHeader("GET ROOMS BY NAME OR FLOOR", showCancelHint: true);

            var (isFloor, floor, roomName) = InputValidator.PromptUntilValid(
                "Enter Room Name [grey](letters)[/] or Floor [grey](-5 - 100)[/]: ",
                input =>
                {
                    if (string.IsNullOrWhiteSpace(input))
                        return (false, (false, 0, string.Empty), "Input cannot be empty. Enter letters for Name or digits for Floor.");

                    string trimmed = input.Trim();

                    if (int.TryParse(trimmed, out int parsedFloor))
                    {
                        if (parsedFloor < -5 || parsedFloor > 100)
                            return (false, (true, 0, string.Empty), "Invalid input. Floor must be a number between -5 and 100.");

                        return (true, (true, parsedFloor, string.Empty), string.Empty);
                    }

                    if (InputValidator.IsValidAlphaName(trimmed))
                    {
                        return (true, (false, 0, InputValidator.NormalizeSpaces(trimmed)), string.Empty);
                    }

                    return (false, (false, 0, string.Empty), "Invalid input. Enter only letters/spaces for Name or a valid number for Floor.");
                });

            ConsoleUI.WriteLine();

            try
            {
                if (isFloor)
                {
                    List<Room> rooms = _roomService.GetRoomsByNameOrFloor("Floor", floor.ToString());
                    PrintRooms(rooms, $"No rooms found on floor {floor}.");
                }
                else
                {
                    List<Room> rooms = _roomService.GetRoomsByNameOrFloor("Name", roomName);
                    PrintRooms(rooms, $"No rooms found with name '{Markup.Escape(roomName)}'.");
                }
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
            }

            ConsoleUI.WriteLine();
        }

        private void ExecuteSearchRoomsByName()
        {
            ConsoleUI.WriteHeader("SEARCH ROOMS BY NAME", showCancelHint: true);

            string searchQuery = InputValidator.PromptUntilValid(
                "Enter Room Name to search [grey](or press Enter to show all)[/]: ",
                input =>
                {
                    if (string.IsNullOrWhiteSpace(input))
                        return (true, string.Empty, string.Empty);

                    if (!InputValidator.IsValidAlphaName(input))
                        return (false, string.Empty, "Invalid input. Only letters and spaces are allowed.");

                    return (true, InputValidator.NormalizeSpaces(input), string.Empty);
                });

            ConsoleUI.WriteLine();

            try
            {
                var results = _roomService.SearchRoomsByName(searchQuery);
                PrintRooms(results, string.IsNullOrEmpty(searchQuery)
                    ? "No rooms found in the system."
                    : $"No rooms found matching '{Markup.Escape(searchQuery)}'.");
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

            int roomId = InputValidator.PromptInt(
                "Enter Room Id: ", 1, int.MaxValue,
                "Enter a valid number (1 or greater).");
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

            var currentRooms = TryGetAllRooms();
            if (currentRooms.Count == 0)
            {
                ConsoleUI.WriteError("No rooms available to delete.");
                ConsoleUI.WriteLine();
                return;
            }

            PrintRooms(currentRooms, string.Empty);
            ConsoleUI.WriteLine();

            int linkedGroupsCount = TryGetAllGroupsCount();
            if (linkedGroupsCount > 0)
            {
                ConsoleUI.WriteLine($"[bold yellow]Warning:[/] Deleting all rooms will also delete [cyan]{linkedGroupsCount}[/] assigned group(s)!");
            }

            bool confirmed = InputValidator.PromptYesNo(
                $"Are you sure you want to delete ALL [cyan]{currentRooms.Count}[/] room(s)? (y/n): ");

            if (!confirmed)
            {
                ConsoleUI.WriteLine("[yellow]Deletion cancelled.[/]");
                ConsoleUI.WriteLine();
                return;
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
            catch (OperationCancelledException)
            {
                // Return to menu on ESC
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError(ex.Message);
                ConsoleUI.WriteLine();
            }
        }

        private string? PromptUniqueRoomName(string promptMarkup, bool allowEmpty, int? excludeRoomId = null)
        {
            return InputValidator.PromptUntilValid(promptMarkup, input =>
            {
                if (string.IsNullOrWhiteSpace(input))
                {
                    return allowEmpty
                        ? (true, (string?)null, string.Empty)
                        : (false, null, "Invalid input. Room Name can only contain letters and spaces (no digits).");
                }

                if (!InputValidator.IsValidAlphaName(input))
                {
                    return (false, null, "Invalid input. Room Name can only contain letters and spaces (no digits).");
                }

                string normalized = InputValidator.NormalizeSpaces(input);
                var existingRooms = TryGetAllRooms();

                bool isDuplicate = existingRooms.Any(r =>
                    r != null &&
                    (!excludeRoomId.HasValue || r.Id != excludeRoomId.Value) &&
                    r.RoomName.Equals(normalized, StringComparison.OrdinalIgnoreCase));

                if (isDuplicate)
                {
                    return (false, null, $"Room with name '{Markup.Escape(normalized)}' already exists. Please enter another name.");
                }

                return (true, (string?)normalized, string.Empty);
            });
        }

        private List<Room> TryGetAllRooms()
        {
            try
            {
                return _roomService.GetAllRooms() ?? new List<Room>();
            }
            catch (NotFoundException)
            {
                return new List<Room>();
            }
        }

        private List<Group> TryGetGroupsByRoomId(int roomId)
        {
            try
            {
                return _groupService.GetAllGroupsbyRoomId(roomId) ?? new List<Group>();
            }
            catch (NotFoundException)
            {
                return new List<Group>();
            }
        }

        private int TryGetAllGroupsCount()
        {
            try
            {
                return _groupService.GetAllGroups()?.Count ?? 0;
            }
            catch (NotFoundException)
            {
                return 0;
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