using AlarmManagementAPI.Dtos;
using AlarmManagementAPI.Entity;
using AlarmManagementAPI.Services.UserMasterService.IUserService;
using AlarmManagementAPI.Services.UserMasterService.UserService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace AlarmManagementAPI.Controllers
{
    [Route("api/Users")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly ILogger<UserController> _logger;
        private IUserService _userService;

        public UserController(IUserService userService, ILogger<UserController> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        [AllowAnonymous]
        [HttpPost]
        [Route("Login")]
        public IActionResult GenrateToken([FromBody] LoginDto loginModel)
        {
            IActionResult response = Unauthorized();
            var user = _userService.GenerateToken(loginModel.Username, loginModel.Password);

            if (user != null)
            {
              
                response = Ok(new
                {
                    user = new
                    {
                        user.Id,
                        user.FirstName,
                        user.LastName,
                        user.Email,
                        user.Phone,
                        user.Username,
                        user.Password,
                        user.Role,
                        user.Token
                       ,
                        //Designation = user.Designation.ToLower() // Convert Designation to lowercase
                    },
                    Message = "Authentication was successful, redirecting"
                });
            }
            else
            {
                response = BadRequest("Incorrect Username or Password");
            }
            if (user == null)
                return BadRequest(new { message = "Username or password is incorrect" });
            //response = Ok(user);
            return response;

        }

        [HttpPost("Update")]
        public IActionResult Adduser([FromBody] UserDto userMaster)
        {
            try
            {
                var header = Request.Headers["Authorization"].ToString();

                if (string.IsNullOrEmpty(header))
                    return BadRequest(new { msg = "Please authorize user" });
                
                var updatedUserDto = _userService.SaveUser(userMaster);

                if (updatedUserDto != null)
                    return Ok(updatedUserDto);
                else
                    return BadRequest("Failed to update user.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Internal server error: " + ex.Message);
            }
        }
               
        [HttpPost]
        [Route("DeleteUserAccount/{Id}")]
        [Authorize]
        public IActionResult DeleteUser([FromRoute] int id)
        {
            try
            {
                _userService.DeleteUser(id);
                return Ok(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex);
            }
        }
       
        [HttpGet("GetUserDetailsForUpdate/{id}")]
        [Authorize]
        public IActionResult EdituserDetails([FromRoute] int id)
        {
            try
            {
               var authHeader = HttpContext.Request.Headers["Authorization"];

                var user = _userService.GetById(id);

                if (user == null)
                    return NotFound();

                return Ok(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }
        }
        [HttpGet]
        [Route("GetUsers")]
        [Authorize]
        public IActionResult GetUsers(string? search = "", int page = 1, int limit = 10, string? sortKey = "", string? sortOrder = "")
        {
            try
            {
                            

                // Get filtered, sorted, paged users and total count
                var result = _userService.GetAllUsers(search, page, limit, sortKey, sortOrder);

                if (result.Users == null || !result.Users.Any())
                    return NotFound("User not found.");

                return Ok(new
                {
                    users = result.Users,
                    total = result.Total
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Internal server error: " + ex.Message);
            }
        }
        [HttpPost]
        [Route("logOut/{Id}")]
        
        public IActionResult Logout([FromRoute] int Id)
        {
            Response.Headers.Remove("Authorization");
            _userService.LogOut(Id);
            return Ok(true);
        }


        [HttpPost]
        [Route("Register")]
        [AllowAnonymous]
        public IActionResult Register([FromBody] UserDto userDto)
        {
            if (userDto == null || string.IsNullOrWhiteSpace(userDto.Email) || string.IsNullOrWhiteSpace(userDto.Password))
            {
                return BadRequest("Email and password are required.");
            }

            // Check if user already exists
            var existingUser = _userService.GetUserByEmail(userDto.Email);
            if (existingUser != null)
            {
                return Conflict("A user with this email already exists.");
            }

            // Register user
            var createdUser = _userService.SaveUser(userDto);
            if (createdUser == null)
            {
                return StatusCode(500, "User could not be registered.");
            }

            return Ok(new
            {
                Message = "User registered successfully",
                User = createdUser
            });
        }
    }

}
