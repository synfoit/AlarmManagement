using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;

namespace AlarmManagementAPI.Services.MasterConfiguration
{
    public interface IConsoleMasterService
    {
        
        public  ConsoleMaster CreateConsole(ConsoleDto console);

        public List<ConsoleMaster> GetAllConsoles();

        public List<ConsoleMaster> GetConsolesByAreaId(int areaId);
        public ConsoleMaster GetConsoleById(int consoleId);
        public bool DeleteConsole(int consoleId);

    }
}
