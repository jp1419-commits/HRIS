using Core.Data.Model;
using Core.Service.Interface;
using Core.Utility.Interface;
using Microsoft.AspNetCore.Mvc;

namespace HRIS.Controller.Controllers.UserController
{
    public class TokenController : ControllerBase
    {

        private readonly IUserService _userService;
        private readonly ILogsHelper _logsHelper;
        private readonly IJwtAuthManager _jwtManager;
        private readonly IActionResultHelper _actionResultHelper;

        public TokenController(IUserService userService, ILogsHelper logs, IActionResultHelper actionResultHelper, IJwtAuthManager jwtManager)
        {
            _userService = userService ?? throw new ArgumentNullException(nameof(userService));
            _logsHelper = logs ?? throw new ArgumentNullException(nameof(logs));
            _jwtManager = jwtManager ?? throw new ArgumentNullException(nameof(jwtManager));
            _actionResultHelper = actionResultHelper ?? throw new ArgumentNullException(nameof(actionResultHelper));
        }

        [HttpPost("UserLogin")]
        public async Task<IActionResult> UserLogin([FromBody] Credential credential)
        {
            try
            {
                // 1. Call the Service using the finalized logic
                // This returns the LoginResult containing both UserInfo and Permissions
                var loginResult = await _userService.UserLogin(credential.UserName, credential.Password);

                // 2. Validate the result
                if (loginResult == null || loginResult.User == null)
                {
                    return Unauthorized(new { message = "Invalid Employee ID or Password." });
                }

                // 3. Generate and handle the JWT Token
                // Using the EmpID ('0002') as the unique identifier for the token
                var rawToken = _jwtManager.GenerateJWTToken(loginResult.User.EmpID, 360);

                // Reverse/Encrypt the token if your security layer requires it
                loginResult.User.Token = _jwtManager.Reverse(rawToken);

                // 4. Log the Login Trail (LN = Login)
                // We use _ = to fire-and-forget so it doesn't slow down the response
                _ = _userService.InsertLoginTrail(new LoginTrail
                {
                    EmpID = loginResult.User.EmpID,
                    Domain = Request?.Host.Value ?? string.Empty,
                    Browser = Request?.Headers["User-Agent"].ToString() ?? string.Empty,
                    IP = HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? string.Empty,
                    Token = loginResult.User.Token,
                    Mode = "LN"
                });

                // 5. Return the full object (UserInfo + Permissions list)
                return Ok(loginResult);
            }
            catch (Exception ex)
            {
                _logsHelper.Error(ex);
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
