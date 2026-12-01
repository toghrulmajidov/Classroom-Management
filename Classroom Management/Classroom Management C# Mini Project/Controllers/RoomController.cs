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
            while (true)
            {
                Console.Clear();
                ConsoleUI.WriteHeader("ROOM MENU");

                var menuTable = new Table()
                    .Border(TableBorder.Rounded)
                    .BorderColor(Color.Grey)
                    .HideHeaders();

                menuTable.AddColumn("Option");
                menuTable.AddColumn("Description");

                menuTable.AddRow("[yellow]1[/]", "[cyan]Create Room[/]");
                menuTable.AddRow("[yellow]2[/]", "[cyan]Update Room[/]");
                menuTable.AddRow("[yellow]3[/]", "[cyan]Delete Room[/]");
                menuTable.AddRow("[yellow]4[/]", "[cyan]Get All Rooms[/]");
                menuTable.AddRow("[yellow]5[/]", "[cyan]Get Room By Id[/]");
                menuTable.AddRow("[yellow]6[/]", "[cyan]Get Rooms By Capacity[/]");
                menuTable.AddRow("[yellow]7[/]", "[cyan]Get Rooms By Floor[/]");
                menuTable.AddRow("[yellow]8[/]", "[cyan]Get Rooms By Name Or Floor[/]");
                menuTable.AddRow("[yellow]9[/]", "[cyan]Search Rooms By Name[/]");
                menuTable.AddRow("[red]0[/]", "Back");

                ConsoleUI.WriteWidget(menuTable);
                ConsoleUI.WriteLine();

                string choice = ConsoleUI.Ask("Select an option: ", allowCancel: false);
                ConsoleUI.WriteLine();

                if (Enum.TryParse(choice, out EnumRoom selectedOption))
                {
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
                            case EnumRoom.Exit:
                                ConsoleUI.WriteLine("[yellow]Going back...[/]");
                                ConsoleUI.Pause();
                                return;
                            default:
                                ConsoleUI.Pause("[red]Invalid choice![/] [grey]Press any key to try again.[/]");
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
            ConsoleUI.WriteHeader("CREATE ROOM");

        Name:
            string inputName = ConsoleUI.Ask("Enter Room Name: ");
            if (string.IsNullOrWhiteSpace(inputName) || inputName.Any(c => !char.IsLetter(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Room Name can only contain letters and spaces (no digits).");
                goto Name;
            }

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
                    RoomName = inputName,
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
            ConsoleUI.WriteHeader("UPDATE ROOM");

        Id:
            string strId = ConsoleUI.Ask("Enter Room Id: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int roomId) || roomId < 0)
            {
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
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
            else if (string.IsNullOrWhiteSpace(inputName) || inputName.Any(c => !char.IsLetter(c) && c != ' '))
            {
                ConsoleUI.WriteError("Invalid input. Try again.");
                goto NameInput;
            }
            else
            {
                finalName = inputName;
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
            ConsoleUI.WriteHeader("DELETE ROOM");

        Id:
            string strId = ConsoleUI.Ask("Enter Room Id to delete: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int roomId) || roomId < 0)
            {
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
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
            ConsoleUI.WriteHeader("GET ROOM BY ID");

        Id:
            string strId = ConsoleUI.Ask("Enter Room Id: ");
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int roomId) || roomId < 0)
            {
                ConsoleUI.WriteError("Enter a valid number (0 or greater).");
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
            ConsoleUI.WriteHeader("GET ROOMS BY CAPACITY");

        Cap:
            string inputCap = ConsoleUI.Ask("Enter Capacity: ");
            if (string.IsNullOrWhiteSpace(inputCap) || !int.TryParse(inputCap, out int capacity) || capacity <= 0)
            {
                ConsoleUI.WriteError("Enter a valid and positive number.");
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
            ConsoleUI.WriteHeader("GET ROOMS BY FLOOR");

        Fl:
            string inputFloor = ConsoleUI.Ask("Enter Floor: ");
            if (string.IsNullOrWhiteSpace(inputFloor) || !int.TryParse(inputFloor, out int floor))
            {
                ConsoleUI.WriteError("Enter a valid number.");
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
            ConsoleUI.WriteHeader("GET ROOMS BY NAME OR FLOOR");

        Input:
            string input = ConsoleUI.Ask("Enter Room Name [grey](letters)[/] or Floor [grey](digits)[/]: ");

            if (string.IsNullOrWhiteSpace(input))
            {
                ConsoleUI.WriteError("Input cannot be empty. Enter letters for Name or digits for Floor.");
                goto Input;
            }

            bool isAllDigits = input.All(char.IsDigit);
            bool isAllLetters = input.All(char.IsLetter);

            if (!isAllDigits && !isAllLetters)
            {
                ConsoleUI.WriteError("Invalid input. Enter only letters for Name or only digits for Floor.");
                goto Input;
            }
            ConsoleUI.WriteLine();

            try
            {
                if (isAllDigits)
                {
                    if (!int.TryParse(input, out int floor))
                    {
                        ConsoleUI.WriteError("Invalid floor number. Try again.");
                        goto Input;
                    }

                    List<Room> rooms = _roomService.GetRoomsByNameOrFloor("Floor", floor.ToString());
                    PrintRooms(rooms, $"No rooms found on floor {floor}.");
                }
                else
                {
                    List<Room> rooms = _roomService.GetRoomsByNameOrFloor("Name", input);
                    PrintRooms(rooms, $"No rooms found with name '{input}'.");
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
            if (!string.IsNullOrWhiteSpace(input) && input.Any(c => !char.IsLetterOrDigit(c) && c != ' ' && c != '-'))
            {
                ConsoleUI.WriteError("Invalid input. Only letters, digits, spaces, and '-' are allowed.");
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

        private static void PrintRooms(List<Room> rooms, string emptyMessage, int? highlightId = null)
        {
            if (rooms is null || rooms.Count == 0)
            {
                ConsoleUI.WriteError(emptyMessage);
                return;
            }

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

                bool isHighlighted = highlightId.HasValue && room.Id == highlightId.Value;

                if (isHighlighted)
                {
                    table.AddRow(
                        $"[bold green]★ {room.Id}[/]",
                        $"[bold green]{Markup.Escape(room.RoomName)}[/]",
                        $"[bold green]{room.Capacity}[/]",
                        $"[bold green]{room.Floor}[/]"
                    );
                }
                else
                {
                    table.AddRow(
                        $"[yellow]{room.Id}[/]",
                        $"[cyan]{Markup.Escape(room.RoomName)}[/]",
                        room.Capacity.ToString(),
                        room.Floor.ToString()
                    );
                }
            }

            ConsoleUI.WriteWidget(table);
        }

        private static void PrintRoom(Room room, int? highlightId = null)
        {
            if (room is null) return;
            PrintRooms(new List<Room> { room }, string.Empty, highlightId);
        }
    }
}