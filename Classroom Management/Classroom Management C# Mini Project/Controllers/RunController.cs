using Classroom_Management_C__Mini_Project.Helpers;
using Classroom_Management_C__Mini_Project.Helpers.Enums;
using Spectre.Console;
using System;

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
                Console.Clear();
                ConsoleUI.WriteHeader("CLASSROOM MANAGEMENT SYSTEM");

                var menuTable = new Table()
                    .Border(TableBorder.Rounded)
                    .BorderColor(Color.Grey)
                    .HideHeaders();

                menuTable.AddColumn("Option");
                menuTable.AddColumn("Description");

                menuTable.AddRow("[yellow]1[/]", "[cyan]Room Menu[/]");
                menuTable.AddRow("[yellow]2[/]", "[cyan]Group Menu[/]");
                menuTable.AddRow("[yellow]3[/]", "[cyan]Instructions[/]");
                menuTable.AddRow("[red]0[/]", "Exit");

                ConsoleUI.WriteWidget(menuTable);
                ConsoleUI.WriteLine();

                string choice = ConsoleUI.Ask("Select an Option: ", allowCancel: false);
                ConsoleUI.WriteLine();

                if (Enum.TryParse(choice, out EnumRun selectedOption))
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
                            ConsoleUI.Pause();
                            break;
                        case EnumRun.Exit:
                            ConsoleUI.WriteLine("[green]Exiting application. Goodbye![/]");
                            return;
                        default:
                            ConsoleUI.Pause("[red]Invalid option![/] [grey]Press any key to try again.[/]");
                            break;
                    }
                }
                else
                {
                    ConsoleUI.Pause("[red]Invalid option![/] [grey]Press any key to try again.[/]");
                }
            }
        }

        private void ShowInstructions()
        {
            string instructionsText =
                "[yellow]1.[/] Create a Room first in [cyan]'Room Menu'[/] before assigning it to a Group.\n" +
                "[yellow]2.[/] Use [cyan]'Group Menu'[/] to create, update, delete, or search groups.\n" +
                "[yellow]3.[/] When updating a record, press [green]Enter[/] to keep the existing value.\n" +
                "[yellow]4.[/] Use the search options to filter groups by Teacher, Room Id, Name, or both.\n" +
                "[yellow]5.[/] Deleting a Group removes only the group and keeps the assigned Room intact.\n" +
                "[yellow]6.[/] Enter [yellow]'0'[/] in any submenu to return to the Main Menu.";

            var panel = new Panel(instructionsText)
                .Header("[bold cyan]System Instructions[/]")
                .Border(BoxBorder.Rounded)
                .BorderColor(Color.Cyan1)
                .Padding(2, 1);

            ConsoleUI.WriteWidget(panel);
            ConsoleUI.WriteLine();
        }
    }
}