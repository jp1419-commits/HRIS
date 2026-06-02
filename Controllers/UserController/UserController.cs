using Core.Data.Model;
using Core.Service.Interface;
using Core.Utility.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IHttpContextAccessor _contextAccessor;
    private readonly ILogger _logger;
    private readonly ILogsHelper _logsHelper;
    private readonly IJwtAuthManager _jwtManager;

    public UserController(IUserService userService, IHttpContextAccessor contextAccessor, ILogger<UserController> logger, ILogsHelper logsHelper, IJwtAuthManager jwtManager)
    {
        _userService = userService;
        _contextAccessor = contextAccessor;
        _logger = logger;
        _logsHelper = logsHelper;
        _jwtManager = jwtManager;
    }

    //[HttpGet("search")]
    //public async Task<IActionResult> GetAll()
    //{
    //    var results = await _userService.SearchUsersAsync();
    //    return Ok(results);
    //}

    //[HttpGet("GetUserByID")]
    //public async Task<ActionResult> GetUserByID(int id)
    //{
    //    var game = await _userService.GetUserByIdAsync(id);
    //    if (game == null) return NotFound();
    //    return Ok(game);
    //}


    //[HttpGet("UserLogin")]
    //public async Task<ActionResult> UserLogin(string userId, string password)
    //{
    //    var game = await _userService.UserLogin(userId, password);
    //    if (game == null) return NotFound();
    //    return Ok(game);
    //}



    [HttpPost("Login")] // Changed from "UserLogin" to "login"
    public async Task<IActionResult> Login([FromBody] Credential credential)
    {
        try
        {
            if (credential == null)
                return BadRequest(new { message = "Credential is required." });

            if (string.IsNullOrWhiteSpace(credential.UserName) || string.IsNullOrWhiteSpace(credential.Password))
            {
                return BadRequest(new { message = "Username and Password are required." });
            }

            var loginResult = await _userService.UserLogin(credential.UserName, credential.Password);

            if (loginResult?.User == null)
            {
                return Unauthorized(new { message = "Invalid username or password." });
            }

            // Ensure EmpID is non-null before generating token
            var empId = loginResult.User.EmpID ?? string.Empty;

            // Generate token (tolerate empty empId if necessary)
            var token = _jwtManager.GenerateJWTToken(empId, 360) ?? string.Empty;
            loginResult.User.Token = _jwtManager.Reverse(token) ?? string.Empty;

            // Logging - guard against possible nulls from HttpContext/Request/Connection
            var browser = Request?.Headers["User-Agent"].ToString() ?? string.Empty;
            var domain = Request?.Host.Host ?? string.Empty;
            var ip = HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? string.Empty;
            var userToken = loginResult.User.Token ?? string.Empty;

            // Fire-and-forget insert; keep same behavior as original
            _ = _userService.InsertLoginTrail(new LoginTrail
            {
                EmpID = empId,
                Browser = browser,
                Domain = domain,
                IP = ip,
                Token = userToken,
                Mode = "LN" // LN for Login
            });

            return Ok(loginResult);
        }
        //catch (Exception ex)
        //{
        //    _logsHelper.Error(ex); // Keep the detail for you
        //    return BadRequest(new { message = "An error occurred while processing your request. Please contact support if the issue persists." }); // Keep it generic for the user
        //}
        catch (Exception ex)
        {
            _logsHelper.Error(ex);
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("UserLogout")]
    public async Task<IActionResult> UserLogout([FromBody] LoginTrail request)
    {
        try
        {
            // 1. We need the EmpID and the Token from the UI to know who is logging out
            if (string.IsNullOrWhiteSpace(request.EmpID))
                return BadRequest(new { message = "Employee ID is required." });

            // 2. Metadata extraction (Same as your Login logic)
            var browser = Request?.Headers["User-Agent"].ToString() ?? string.Empty;
            var domain = Request?.Host.Host ?? string.Empty;
            var ip = HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? string.Empty;

            // 3. Populate the existing DTO
            request.Browser = browser;
            request.Domain = domain;
            request.IP = ip;
            request.Mode = "LO"; // Force "LO" for Logout

            // Note: request.Token should already be populated from the [FromBody] 
            // as long as the UI sends it in the JSON.

            // 4. Reuse your existing service
            await _userService.InsertLoginTrail(request);

            return Ok(new { message = "Logged out successfully." });
        }
        catch (Exception ex)
        {
            _logsHelper.Error(ex);
            return BadRequest(new { message = "An error occurred during logout." });
        }
    }


    [Authorize]
    [HttpPost("CreateUser")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
    {
        try
        {
            // Basic validation for required fields
            if (string.IsNullOrWhiteSpace(request.EmpID) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new { message = "Employee ID and Password are required." });
            }

            var success = await _userService.CreateUser(request);

            if (success)
            {
                return Ok(new { message = $"User {request.EmpID} created successfully." });
            }

            return BadRequest(new { message = "Failed to create user." });
        }
        catch (Exception ex)
        {
            // Logs the full error for your review but returns a clean message to the UI
            _logsHelper.Error(ex);
            return BadRequest(new { message = "An error occurred while creating the user. It may already exist." });
        }
    }




}