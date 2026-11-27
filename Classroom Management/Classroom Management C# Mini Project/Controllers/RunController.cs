using Classroom_Management_C__Mini_Project.Helpers.Enums;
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

                if (Enum.TryParse(choice, out Helpers.Enums.EnumRun selectedOption))
                {

                    switch (selectedOption)
                    {
                        case EnumRun.Room:
                            Console.Clear();
                            _roomController.RoomMenu();
                            break;
                        case EnumRun.Group:
                            Console.Clear();
                            _groupController.GroupMenu();
                            break;
                        case EnumRun.Instructions:
                            ShowInstructions();
                            Console.WriteLine("Press any key to continue...");
                            Console.ReadKey();
                            Console.Clear();
                            break;
                        case EnumRun.Exit:
                            Console.WriteLine("Exiting application. Goodbye!");
                            return;
                        default:
                            Console.Write("Invalid option. Try again: ");
                            goto Option;
                    }
                }
                else
                {
                    Console.WriteLine("Invalid option! Press any key to try again.");
                    Console.ReadKey();
                    Console.Clear();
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
