using Classroom_Management_C__Mini_Project.Helpers;
using Classroom_Management_C__Mini_Project.Helpers.Enums;
using Classroom_Management_C__Mini_Project.Helpers.Exceptions;
using Domain.Entity;
using Service.GroupService.Interfaces;
using Service.Helpers.Exceptions;
using Service.RoomService.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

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
                Console.WriteLine();
                Console.WriteLine("=== ROOM MENU ===");
                Console.WriteLine("1. Create Room");
                Console.WriteLine("2. Update Room");
                Console.WriteLine("3. Delete Room");
                Console.WriteLine("4. Get All Rooms");
                Console.WriteLine("5. Get Room By Id");
                Console.WriteLine("6. Get Rooms By Capacity");
                Console.WriteLine("7. Get Rooms By Floor");
                Console.WriteLine("8. Get Rooms By Name Or Floor");
                Console.WriteLine("9. Search Rooms By Name");
                Console.WriteLine("0. Back");
                Console.WriteLine();
                Console.Write("Choice: ");

                string choice = Console.ReadLine().Trim();
                Console.WriteLine();

                if (Enum.TryParse(choice, out Helpers.Enums.EnumRoom selectedOption))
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
                            ExecuteSearchByName();
                            break;
                        case EnumRoom.Exit:
                            Console.WriteLine("Going back...");
                            Console.WriteLine();
                            Console.WriteLine("Press any key to continue...");
                            Console.ReadKey();
                            Console.Clear();
                            return;
                        default:
                            Console.WriteLine("Invalid choice.");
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
            string inputName = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(inputName))
            {
                Console.WriteLine("Invalid input. Try again:");
                goto Name;
            }

            Console.WriteLine();
            Console.WriteLine("Enter Capacity:");
        Cap:
            string inputCap = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(inputCap) || !int.TryParse(inputCap, out int capacity))
            {
                Console.WriteLine("Enter a valid number:");
                goto Cap;
            }

            Console.WriteLine();
            Console.WriteLine("Enter Floor:");
        Fl:
            string inputFloor = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(inputFloor) || !int.TryParse(inputFloor, out int floor))
            {
                Console.WriteLine("Enter a valid number:");
                goto Fl;
            }

            Console.WriteLine();

            try
            {
                _roomService.CreateRoom(new Room
                {
                    RoomName = inputName.Trim(),
                    Capacity = capacity,
                    Floor = floor
                });

                Console.WriteLine("Room created.");
            }
            catch (Exception ex)
            {
                ShortErrorException shortEx = new ShortErrorException(ex.Message);
                Console.WriteLine(shortEx.Message);
            }

            Console.WriteLine();
        }

        private void ExecuteUpdate()
        {
            Console.WriteLine("Enter Room Id:");
        Id:
            string strId = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int roomId))
            {
                Console.WriteLine("Enter a valid number:");
                goto Id;
            }

            Console.WriteLine();

            Room existingRoom;
            try
            {
                existingRoom = _roomService.GetRoomById(roomId);
            }
            catch (ArgumentOutOfRangeException)
            {
                ShortErrorException shortEx = new ShortErrorException($"No room found with Id {roomId}.");
                Console.WriteLine(shortEx.Message);
                Console.WriteLine();
                return;
            }
            catch (Exception ex)
            {
                ShortErrorException shortEx = new ShortErrorException(ex.Message);
                Console.WriteLine(shortEx.Message);
                Console.WriteLine();
                return;
            }

            if (existingRoom is null)
            {
                Console.WriteLine($"No room found with Id {roomId}.");
                Console.WriteLine();
                return;
            }

            Console.WriteLine($"Enter Name (press enter to keep '{existingRoom.RoomName}'):");
            string inputName = Console.ReadLine();
            string finalName = string.IsNullOrWhiteSpace(inputName) ? existingRoom.RoomName : inputName.Trim();

            Console.WriteLine();
            Console.WriteLine($"Enter Capacity (press enter to keep '{existingRoom.Capacity}'):");
        Cap:
            string inputCap = Console.ReadLine().Trim();
            int finalCapacity;
            if (string.IsNullOrWhiteSpace(inputCap))
            {
                finalCapacity = existingRoom.Capacity;
            }
            else if (!int.TryParse(inputCap, out finalCapacity))
            {
                Console.WriteLine("Enter a number or press enter to keep:");
                goto Cap;
            }

            Console.WriteLine();
            Console.WriteLine($"Enter Floor (press enter to keep '{existingRoom.Floor}'):");
        Fl:
            string inputFloor = Console.ReadLine().Trim();
            int finalFloor;
            if (string.IsNullOrWhiteSpace(inputFloor))
            {
                finalFloor = existingRoom.Floor;
            }
            else if (!int.TryParse(inputFloor, out finalFloor))
            {
                Console.WriteLine("Enter a number or press enter to keep:");
                goto Fl;
            }

            Console.WriteLine();

            try
            {
                _roomService.UpdateRoom(new Room
                {
                    Id = roomId,
                    RoomName = finalName,
                    Capacity = finalCapacity,
                    Floor = finalFloor
                });

                Console.WriteLine("Room updated.");
            }
            catch (ArgumentOutOfRangeException)
            {
                ShortErrorException shortEx = new ShortErrorException($"No room found with Id {roomId}.");
                Console.WriteLine(shortEx.Message);
            }
            catch (Exception ex)
            {
                ShortErrorException shortEx = new ShortErrorException(ex.Message);
                Console.WriteLine(shortEx.Message);
            }

            Console.WriteLine();
        }

        private void ExecuteDelete()
        {
            Console.WriteLine("Enter Room Id to delete:");
        Id:
            string strId = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int roomId))
            {
                Console.WriteLine("Enter a valid number:");
                goto Id;
            }

            Console.WriteLine();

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
                    Console.WriteLine("Warning: A group is assigned to this room. Deleting the room will also delete the group.");
                    Console.WriteLine("Continue? (y/n):");

                Choice:
                    string choice = Console.ReadLine().Trim().ToLower();
                    Console.WriteLine();

                    if (choice == "y" || choice == "yes")
                    {
                        foreach (var group in assignedGroups)
                        {
                            _groupService.DeleteGroup(group.Id);
                        }

                        _roomService.DeleteRoom(roomId);
                        Console.WriteLine("Room and group(s) deleted.");
                    }
                    else if (choice == "n" || choice == "no")
                    {
                        Console.WriteLine("Cancelled. Back to menu.");
                        Console.WriteLine();
                        return;
                    }
                    else
                    {
                        Console.WriteLine("Enter 'y' or 'n':");
                        goto Choice;
                    }
                }
                else
                {
                    _roomService.DeleteRoom(roomId);
                    Console.WriteLine("Room deleted.");
                }
            }
            catch (ArgumentOutOfRangeException)
            {
                ShortErrorException shortEx = new ShortErrorException($"No room found with Id {roomId}.");
                Console.WriteLine(shortEx.Message);
            }
            catch (Exception ex)
            {
                ShortErrorException shortEx = new ShortErrorException(ex.Message);
                Console.WriteLine(shortEx.Message);
            }

            Console.WriteLine();
        }

        private void ExecuteGetAll()
        {
            try
            {
                List<Room> rooms = _roomService.GetAllRooms();
                PrintRooms(rooms, "No rooms found.");
            }
            catch (Exception ex)
            {
                ShortErrorException shortEx = new ShortErrorException(ex.Message);
                Console.WriteLine(shortEx.Message);
            }

            Console.WriteLine();
        }

        private void ExecuteGetById()
        {
            Console.WriteLine("Enter Room Id:");
        Id:
            string strId = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(strId) || !int.TryParse(strId, out int roomId))
            {
                Console.WriteLine("Enter a valid number:");
                goto Id;
            }

            Console.WriteLine();

            try
            {
                Room room = _roomService.GetRoomById(roomId);
                if (room is null)
                {
                    Console.WriteLine($"No room found with Id {roomId}.");
                    Console.WriteLine();
                    return;
                }

                PrintRoom(room);
            }
            catch (ArgumentOutOfRangeException)
            {
                ShortErrorException shortEx = new ShortErrorException($"No room found with Id {roomId}.");
                Console.WriteLine(shortEx.Message);
            }
            catch (Exception ex)
            {
                ShortErrorException shortEx = new ShortErrorException(ex.Message);
                Console.WriteLine(shortEx.Message);
            }

            Console.WriteLine();
        }

        private void ExecuteGetByCapacity()
        {
            Console.WriteLine("Enter Capacity:");
        Cap:
            string inputCap = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(inputCap) || !int.TryParse(inputCap, out int capacity))
            {
                Console.WriteLine("Enter a valid number:");
                goto Cap;
            }

            Console.WriteLine();

            try
            {
                List<Room> rooms = _roomService.GetRoomsByCapacity(capacity);
                PrintRooms(rooms, $"No rooms found for capacity {capacity}.");
            }
            catch (Exception ex)
            {
                ShortErrorException shortEx = new ShortErrorException(ex.Message);
                Console.WriteLine(shortEx.Message);
            }

            Console.WriteLine();
        }

        private void ExecuteGetByFloor()
        {
            Console.WriteLine("Enter Floor:");
        Fl:
            string inputFloor = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(inputFloor) || !int.TryParse(inputFloor, out int floor))
            {
                Console.WriteLine("Enter a valid number:");
                goto Fl;
            }

            Console.WriteLine();

            try
            {
                List<Room> rooms = _roomService.GetRoomsByFloor(floor);
                PrintRooms(rooms, $"No rooms found on floor {floor}.");
            }
            catch (Exception ex)
            {
                ShortErrorException shortEx = new ShortErrorException(ex.Message);
                Console.WriteLine(shortEx.Message);
            }

            Console.WriteLine();
        }

        private void ExecuteGetByNameOrFloor()
        {
            Console.WriteLine("Choose option (Name or Floor):");
        Cond:
            string cond = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(cond) ||
                (!string.Equals(cond, "Name", StringComparison.OrdinalIgnoreCase) &&
                 !string.Equals(cond, "Floor", StringComparison.OrdinalIgnoreCase)))
            {
                Console.WriteLine("That is not one of the options. Enter 'Name' or 'Floor':");
                goto Cond;
            }

            Console.WriteLine();

            if (string.Equals(cond, "Name", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Enter Name (no digits allowed):");
            NameInput:
                string roomName = Console.ReadLine().Trim();
                if (string.IsNullOrWhiteSpace(roomName) || roomName.Any(char.IsDigit))
                {
                    Console.WriteLine("Enter a valid name without digits:");
                    goto NameInput;
                }

                Console.WriteLine();

                try
                {
                    List<Room> rooms = _roomService.GetRoomsByNameOrFloor("Name", roomName);
                    PrintRooms(rooms, $"No rooms found with name '{roomName}'.");
                }
                catch (Exception ex)
                {
                    ShortErrorException shortEx = new ShortErrorException(ex.Message);
                    Console.WriteLine(shortEx.Message);
                }
            }
            else
            {
                Console.WriteLine("Enter Floor (number only):");
            FloorInput:
                string floorText = Console.ReadLine().Trim();
                if (string.IsNullOrWhiteSpace(floorText) || !int.TryParse(floorText, out int floor))
                {
                    Console.WriteLine("Enter a valid number for floor:");
                    goto FloorInput;
                }

                Console.WriteLine();

                try
                {
                    List<Room> rooms = _roomService.GetRoomsByNameOrFloor("Floor", floor.ToString());
                    PrintRooms(rooms, $"No rooms found on floor {floor}.");
                }
                catch (Exception ex)
                {
                    ShortErrorException shortEx = new ShortErrorException(ex.Message);
                    Console.WriteLine(shortEx.Message);
                }
            }

            Console.WriteLine();
        }

        private void ExecuteSearchByName()
        {
            Console.WriteLine("Enter Room Name:");
        Name:
            string name = Console.ReadLine().Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                Console.WriteLine("Invalid input. Try again:");
                goto Name;
            }

            Console.WriteLine();

            try
            {
                List<Room> rooms = _roomService.SearchRoomsByName(name);
                PrintRooms(rooms, $"No rooms found with name '{name}'.");
            }
            catch (Exception ex)
            {
                ShortErrorException shortEx = new ShortErrorException(ex.Message);
                Console.WriteLine(shortEx.Message);
            }

            Console.WriteLine();
        }

        private static void PrintRooms(List<Room> rooms, string emptyMessage)
        {
            if (rooms is null || rooms.Count == 0)
            {
                Console.WriteLine(emptyMessage);
                return;
            }

            foreach (var room in rooms)
            {
                PrintRoom(room);
            }
        }

        private static void PrintRoom(Room room)
        {
            Console.WriteLine($"Id: {room.Id} | Name: {room.RoomName} | Capacity: {room.Capacity} | Floor: {room.Floor}");
        }
    }
}