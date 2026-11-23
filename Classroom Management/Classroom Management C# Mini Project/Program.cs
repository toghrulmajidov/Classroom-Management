using Classroom_Management_C__Mini_Project.Controllers;
using Repository.Repos;
using Repository.Repos.Interface;
using Service.GroupService;
using Service.GroupService.Interfaces;
using Service.RoomService;
using Service.RoomService.Interfaces;

// Initialize repositories 
IRoomRepository roomRepository = new RoomRepository();
IGroupRepository groupRepository = new GroupRepository();

// Initialize services
IRoomService roomService = new RoomServices(roomRepository);
IGroupService groupService = new GroupServices(groupRepository, roomRepository);

// Run only RoomController
RoomController roomController = new RoomController(roomService, groupService);
roomController.RoomMenu();