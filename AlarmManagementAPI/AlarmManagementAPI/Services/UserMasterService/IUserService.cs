using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Models;
using AlarmManagementAPI.Entity;
namespace AlarmManagementAPI.Services.UserMasterService.IUserService
{
    public interface IUserService
    {

       public (List<UserMaster> Users, int Total) GetAllUsers(string search, int page, int limit, string sortKey, string sortOrder);

       public UserMaster GenerateToken(string username, string password);

       public UserMaster GetUserByEmail(string email);

       public UserMaster SaveUser(UserDto userMaster);

       public IEnumerable<UserMaster> GetAll();

       public UserMaster GetById(int id);

       public void DeleteUser(int user_Id);

       public bool LogOut(int userId);
    }
}
