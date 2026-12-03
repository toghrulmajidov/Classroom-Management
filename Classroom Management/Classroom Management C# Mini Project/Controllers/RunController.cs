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

namespace Classroom_Management_C__Mini_Project.Controllers
{
    public class RunController
    {
        private readonly RoomController _roomController;
        private readonly GroupController _groupController;
        private readonly IRoomService _roomService;
        private readonly IGroupService _groupService;

        public RunController(
            RoomController roomController,
            GroupController groupController,
            IRoomService roomService,
            IGroupService groupService)
        {
            _roomController = roomController;
            _groupController = groupController;
            _roomService = roomService;
            _groupService = groupService;
        }

        public void RunMenu()
        {
            var menuItems = new List<(EnumRun Value, string Key, string Description)>
            {
                (EnumRun.Room, "1", "Room Menu"),
                (EnumRun.Group, "2", "Group Menu"),
                (EnumRun.Instructions, "3", "Instructions"),
                (EnumRun.SeedData, "4", "Load Pantheon Demo Data"),
                (EnumRun.Exit, "0", "Exit")
            };

            while (true)
            {
                ConsoleUI.ClearScreen();
                ConsoleUI.WriteHeader("CLASSROOM MANAGEMENT SYSTEM");

                EnumRun selectedOption = ConsoleUI.SelectFromTable(menuItems, showWave: true);
                ConsoleUI.WriteLine();

                switch (selectedOption)
                {
                    case EnumRun.Room:
                        ConsoleUI.ClearScreen();
                        _roomController.RoomMenu();
                        break;

                    case EnumRun.Group:
                        ConsoleUI.ClearScreen();
                        _groupController.GroupMenu();
                        break;

                    case EnumRun.Instructions:
                        ShowInstructions();
                        ConsoleUI.Pause();
                        break;

                    case EnumRun.SeedData:
                        ExecuteSeedData();
                        ConsoleUI.Pause();
                        break;

                    case EnumRun.Exit:
                        ConsoleUI.WriteLine("[green]Exiting application. Goodbye![/]");
                        return;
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

        private void ExecuteSeedData()
        {
            ConsoleUI.WriteHeader("LOAD PANTHEON DEMO DATA");

            var pantheons = new List<(string RoomName, int Capacity, int Floor, string Teacher, string[] Groups)>
            {
                ("Olympus", 35, 10, "Zeus", new[] { "Athena", "Apollo", "Artemis", "Ares", "Poseidon", "Hades", "Hermes" }),
                ("Asgard", 30, 9, "Odin", new[] { "Thor", "Loki", "Freyja", "Heimdall", "Baldur", "Tyr", "Frigg" }),
                ("The Ennead", 28, 3, "Ra", new[] { "Osiris", "Isis", "Horus", "Anubis", "Seth", "Thoth" }),
                ("Takamagahara", 25, 8, "Izanagi", new[] { "Amaterasu", "Susanoo", "Tsukuyomi", "Inari", "Raijin", "Fujin" }),
                ("Capitoline Hill", 32, 7, "Jupiter", new[] { "Mars", "Venus", "Minerva", "Neptune", "Mercury", "Vulcan" }),
                ("Svarga", 24, 5, "Rod", new[] { "Perun", "Veles", "Dazhbog", "Mokosh", "Stribog", "Lada" }),
                ("Ekur", 26, 1, "Anu", new[] { "Enlil", "Enki", "Inanna", "Marduk", "Shamash", "Nergal" })
            };

            int createdRoomsCount = 0;
            int createdGroupsCount = 0;

            try
            {
                List<Room> existingRooms = new List<Room>();
                try { existingRooms = _roomService.GetAllRooms() ?? new List<Room>(); }
                catch (NotFoundException) { }

                List<Group> existingGroups = new List<Group>();
                try { existingGroups = _groupService.GetAllGroups() ?? new List<Group>(); }
                catch (NotFoundException) { }

                foreach (var p in pantheons)
                {
                    var room = existingRooms.FirstOrDefault(r => r != null && r.RoomName.Equals(p.RoomName, StringComparison.OrdinalIgnoreCase));
                    if (room is null)
                    {
                        _roomService.CreateRoom(new Room
                        {
                            RoomName = p.RoomName,
                            Capacity = p.Capacity,
                            Floor = p.Floor
                        });
                        createdRoomsCount++;

                        existingRooms = _roomService.GetAllRooms() ?? new List<Room>();
                        room = existingRooms.FirstOrDefault(r => r != null && r.RoomName.Equals(p.RoomName, StringComparison.OrdinalIgnoreCase));
                    }

                    if (room is null) continue;

                    foreach (var groupName in p.Groups)
                    {
                        bool groupExists = existingGroups.Any(g => g != null && g.GroupName.Equals(groupName, StringComparison.OrdinalIgnoreCase));
                        if (!groupExists)
                        {
                            _groupService.CreateGroup(new Group
                            {
                                GroupName = groupName,
                                Teacher = p.Teacher,
                                RoomId = room.Id
                            });
                            createdGroupsCount++;
                        }
                    }

                    existingGroups = _groupService.GetAllGroups() ?? new List<Group>();
                }

                if (createdRoomsCount == 0 && createdGroupsCount == 0)
                {
                    ConsoleUI.WriteLine("[yellow]All Pantheon rooms and groups are already loaded in the system![/]");
                }
                else
                {
                    ConsoleUI.WriteSuccess($"Loaded {createdRoomsCount} Pantheon room(s) and {createdGroupsCount} group(s) successfully!");
                }
            }
            catch (Exception ex)
            {
                ConsoleUI.WriteError($"Error loading demo data: {ex.Message}");
            }

            ConsoleUI.WriteLine();
        }
    }
}