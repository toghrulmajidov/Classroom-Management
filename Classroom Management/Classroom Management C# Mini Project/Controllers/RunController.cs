using System;
using System.Collections.Generic;
using System.Text;

namespace Classroom_Management_C__Mini_Project.Controllers
{
    public class RunController
    {
        private readonly RoomController _roomController;
        private readonly GroupController _groupController;

        public RunController(RoomController roomController, GroupController groupController)
        {
            _roomController = roomController;
            _groupController = groupController;
        }

        public void RunMenu()
        {
            while (true)
            {
                Console.WriteLine("=== Classroom Management System ===");
                Console.WriteLine("1. Room Menu");
                Console.WriteLine("2. Group Menu");
                Console.WriteLine("3. Instructions");
                Console.WriteLine("0. Exit");
                Console.WriteLine("Select an Option:");

            Option:
                string choice = Console.ReadLine().Trim();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        _roomController.RoomMenu();
                        break;
                    case "2":
                        _groupController.GroupMenu();
                        break;
                    case "3":
                        ShowInstructions();
                        break;
                    case "0":
                        Console.WriteLine("Exiting application. Goodbye!");
                        return;
                    default:
                        Console.Write("Invalid option. Try again: ");
                        goto Option;
                }
            }
        }

        private void ShowInstructions()
        {
            Console.WriteLine("=== System Instructions ===");
            Console.WriteLine("1. Create a Room first in 'Room Menu' before assigning it to a Group.");
            Console.WriteLine("2. Use 'Group Menu' to create, update, delete, or search groups.");
            Console.WriteLine("3. When updating a record, press Enter to keep the existing value.");
            Console.WriteLine("4. Use the search options to filter groups by Teacher, Room Id, Name, or both.");
            Console.WriteLine("5. Deleting a Group removes only the group and keeps the assigned Room intact.");
            Console.WriteLine("6. Enter '0' in any submenu to return to the Main Menu.");
            Console.WriteLine();
        }
    }
}
