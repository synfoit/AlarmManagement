using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Dapper;
using AlarmManagementAPI.Dtos;
using AutoMapper;
using AlarmManagementAPI.Entity;
using AlarmManagementAPI.DbContext;
using AlarmManagementAPI.Configuration;
using AlarmManagementAPI.Services.UserMasterService.IUserService;
using AlarmManagementAPI.Helpers;


namespace AlarmManagementAPI.Services.UserMasterService.UserService
{
    public class UserService : IUserService.IUserService
    {
        private readonly DbSession _session;
        private readonly IConfiguration configuration;
        private readonly ApplicationDbContext _appliationDbContext;
        private readonly IMapper _mapper;
        public UserService(DbSession session, IConfiguration iConfig, ApplicationDbContext appliationDbContext, IMapper mapper)
        {
            _session = session;
            configuration = iConfig;
            _mapper = mapper;
            _appliationDbContext = appliationDbContext;

        }
        public (List<UserMaster> Users, int Total) GetAllUsers(string search, int page, int limit, string sortKey, string sortOrder)
        {
            if (string.IsNullOrWhiteSpace(sortKey))
                sortKey = "CreatedAt";

            if (string.IsNullOrWhiteSpace(sortOrder) || sortOrder != "asc" && sortOrder != "desc")
                sortOrder = "desc";

            var offset = (page - 1) * limit;

            var baseQuery = @"SELECT * FROM [UserMaster] WHERE 
                      (@search IS NULL OR 
                      FirstName LIKE '%' + @search + '%' OR 
                      LastName LIKE '%' + @search + '%' OR 
                      Email LIKE '%' + @search + '%' OR 
                      Username LIKE '%' + @search + '%' OR 
                      Role LIKE '%' + @search + '%')";

            var totalQuery = $"SELECT COUNT(1) FROM ({baseQuery}) AS CountTable";

            var paginatedQuery = $@"
                {baseQuery}
                ORDER BY {sortKey} {sortOrder}
                OFFSET @offset ROWS FETCH NEXT @limit ROWS ONLY";

            var parameters = new
            {
                search = string.IsNullOrWhiteSpace(search) ? null : search,
                offset,
                limit
            };

            var users = _session.Connection.Query<UserMaster>(paginatedQuery, parameters).ToList();
            var total = _session.Connection.ExecuteScalar<int>(totalQuery, parameters);

            return (users, total);
        }
        public UserMaster GenerateToken(string username, string password)
        {
            var user = _appliationDbContext.UserMaster.SingleOrDefault(x => x.Email.ToLower() == username.ToLower()
            && x.IsActive == true
            );

            // return null if user not found
            if (user == null)
                return null;
            else
            {
                var decryptedPass = password.ToMD5Hash();
                if (user.Password == decryptedPass)
                {

                    var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration.GetSection("JwtConfig:Key").Value));
                    var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

                    var claims = new[] {
                    new Claim(JwtRegisteredClaimNames.Sub, user.Username),
                    new Claim(JwtRegisteredClaimNames.Email, user.Email),
                    new Claim("UserId", user.Id.ToString()),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
                      };
                    var token = new JwtSecurityToken("", "",
                    claims,
                    expires: DateTime.Now.AddDays(2),
                    signingCredentials: credentials);
                    string tokenvalue = new JwtSecurityTokenHandler().WriteToken(token);

                    user.Token = tokenvalue;

                    _appliationDbContext.UserMaster.Update(user);
                    _appliationDbContext.SaveChanges();


                    return user;
                }
                else
                    return null;
            }
        }

        public UserMaster GetUserByEmail(string email)
        {
            var query = "SELECT * FROM [UserMaster] WHERE Email = @Email";
            return _session.Connection.QueryFirstOrDefault<UserMaster>(query, new { Email = email });
        }

        public UserMaster SaveUser(UserDto userMaster)
        {
            try
            {
                if (userMaster.Id == 0)
                {
                    var duplicateUser = _appliationDbContext.UserMaster.FirstOrDefault(x => x.Email.ToLower() == userMaster.Email.ToLower());
                    if (duplicateUser != null)
                    {
                        return null;
                    }
                    var encryptedPassword = userMaster.Password.ToMD5Hash();
                    var user = _mapper.Map<UserMaster>(userMaster);
                    user.Password = encryptedPassword;
                    user.IsActive = true;
                    user.Token = "";
                    _appliationDbContext.UserMaster.Add(user);
                    _appliationDbContext.SaveChanges();
                    return user;
                }
                else
                {
                    var existingUser = _appliationDbContext.UserMaster.FirstOrDefault(u => u.Id == userMaster.Id);
                    if (existingUser == null)
                        return null;

                    existingUser.FirstName = userMaster.FirstName;          
                    existingUser.LastName = userMaster.LastName;
                    existingUser.Email = userMaster.Email;
                    existingUser.Phone = userMaster.Phone;
                    existingUser.Username = userMaster.Username;
                    existingUser.Role = userMaster.Role;
                    
                    if (!string.IsNullOrEmpty(userMaster.Password) && userMaster.Password.ToMD5Hash() != existingUser.Password)
                        existingUser.Password = userMaster.Password.ToMD5Hash();

                    _appliationDbContext.SaveChanges();

                    return existingUser;
                }
            }
            catch (Exception ex)
            {
                
                return null;
            }
        }

        public IEnumerable<UserMaster> GetAll()
        {
            return _appliationDbContext.UserMaster.Where(x => x.IsActive == true).ToList();
        }

        public UserMaster GetById(int id)
        {
            var user = _appliationDbContext.UserMaster.FirstOrDefault(x => x.Id == id);
            return user;
        }
        public void DeleteUser(int user_Id)
        {
            var user = _appliationDbContext.UserMaster.FirstOrDefault(x => x.Id == user_Id);
            if (user != null)
            {
                _appliationDbContext.UserMaster.Remove(user);
                _appliationDbContext.SaveChanges();
            }
        }

        public bool LogOut(int userId)
        {
            var user = _appliationDbContext.UserMaster.FirstOrDefault(x => x.Id == userId);
            if (user != null)
            {
                user.Token = "";
                _appliationDbContext.UserMaster.Update(user);
                _appliationDbContext.SaveChanges();
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}
