using Core.Service.Interface;
using Core.Service.Service;
using Core.Utility.Extensions;
using Core.Utility.Helper;
using Core.Utility.Interface;
using HRIS.Data;
using HRIS.Service.Interface;
using HRIS.Service.Service;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ==========================================================
// 1. CONFIGURATION & SECRETS
// ==========================================================
var jwtSecret = builder.Configuration["AppSettings:SecretKey"];
if (string.IsNullOrWhiteSpace(jwtSecret))
    throw new InvalidOperationException("SecretKey is missing from configuration.");

// If your key is stored as Base64 in appsettings.json, use FromBase64String. 
// Otherwise, use Encoding.UTF8.GetBytes(jwtSecret).
var key = Convert.FromBase64String(jwtSecret);

// ==========================================================
// 2. SERVICE COLLECTION (Dependency Injection)
// ==========================================================

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();

// --- Database ---
builder.Services.AddDbContext<VideoGameDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// --- CORS Policy ---
builder.Services.AddCors(options => {
    options.AddPolicy("AllowAngular", policy => {
        policy.WithOrigins("http://localhost:63367")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// --- JWT Authentication ---
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            string authHeader = context.Request.Headers["Authorization"];
            if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                // Un-reverse logic for your custom security layer
                var reversedToken = authHeader.Substring(7).Trim();
                char[] charArray = reversedToken.ToCharArray();
                Array.Reverse(charArray);
                context.Token = new string(charArray);
            }
            return Task.CompletedTask;
        },
        OnAuthenticationFailed = context =>
        {
            Console.WriteLine($"Auth Failed: {context.Exception.Message}");
            return Task.CompletedTask;
        }
    };
});

// --- Business Services & Repositories ---
builder.Services.AddScoped<GABCEncryption>();
builder.Services.AddScoped<EntityExtension>();
builder.Services.AddScoped<ILogsHelper, LogsHelper>();
builder.Services.AddScoped<IJwtAuthManager, JwtAuthManager>();
builder.Services.AddScoped<IActionResultHelper, ActionResultHelper>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<VideoGameRepository>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IOrgManagementService, OrgManagementService>();

builder.Services.AddScoped<IHRISOrgManagement, HRISOrgManagement>();
builder.Services.AddScoped<IOrgLookupService, OrgLookupService>();

// ==========================================================
// 3. MIDDLEWARE PIPELINE
// ==========================================================
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapScalarApiReference();
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// THE ORDER BELOW IS MANDATORY:
app.UseRouting();            // 1. Determine the route
app.UseCors("AllowAngular"); // 2. Handle CORS (Must be before Auth)
app.UseAuthentication();     // 3. USE: Who is the user?
app.UseAuthorization();      // 4. USE: What can they do?

app.MapControllers();

app.Run();










/*
 
 BACKUP CODE

 */




//using Core.Service.Interface;
//using Core.Service.Service;
//using Core.Utility.Extensions;
//using Core.Utility.Helper;
//using Core.Utility.Interface;
//// Project Namespaces
//using HRIS.Data;
//using HRIS.Service.Interface;
//using Microsoft.AspNetCore.Authentication.JwtBearer;
//using Microsoft.EntityFrameworkCore;
//using Microsoft.IdentityModel.Tokens; // Added for TokenValidationParameters
//using Scalar.AspNetCore;
//using System.Text; // Added for Encoding

//var builder = WebApplication.CreateBuilder(args);
//// 1. Add CORS Policy
//builder.Services.AddCors(options => {
//    options.AddPolicy("AllowAngular", policy => {
//        policy.WithOrigins("http://localhost:63367") // Your Angular Port
//              .AllowAnyHeader()
//              .AllowAnyMethod();
//    });
//});

//// ==========================================================
//// 1. CORE ASP.NET SERVICES
//// ==========================================================
//builder.Services.AddControllers();
//builder.Services.AddOpenApi();
//builder.Services.AddHttpContextAccessor();



//// 1. Fetch the key - ensure the path matches your appsettings.json
//var jwtSecret = builder.Configuration["AppSettings:SecretKey"];
//if (string.IsNullOrWhiteSpace(jwtSecret))
//    throw new InvalidOperationException("SecretKey is missing from configuration.");

//// If UTF8 doesn't work, try FromBase64String
//var key = Convert.FromBase64String(jwtSecret);

//builder.Services.AddAuthentication(options =>
//{
//    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
//    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
//    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
//})
//.AddJwtBearer(options =>
//{
//    // MANDATORY: You must include these parameters here
//    options.TokenValidationParameters = new TokenValidationParameters
//    {
//        ValidateIssuerSigningKey = true,
//        IssuerSigningKey = new SymmetricSecurityKey(key),
//        ValidateIssuer = false,
//        ValidateAudience = false,
//        ValidateLifetime = true,
//        ClockSkew = TimeSpan.Zero
//    };

//    options.Events = new JwtBearerEvents
//    {
//        OnMessageReceived = context =>
//        {
//            string authHeader = context.Request.Headers["Authorization"];
//            if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
//            {
//                // Extract JUST the token part
//                var reversedToken = authHeader.Substring(7).Trim();

//                // Perform the un-reverse
//                char[] charArray = reversedToken.ToCharArray();
//                Array.Reverse(charArray);
//                string cleanToken = new string(charArray);

//                // Assign it back to the context
//                context.Token = cleanToken;
//            }
//            return Task.CompletedTask;
//        },
//        OnAuthenticationFailed = context =>
//        {
//            // This is a lifesaver for debugging! 
//            // It will tell you EXACTLY why it failed (Expired, Invalid Signature, etc.)
//            Console.WriteLine("Auth Failed: " + context.Exception.Message);
//            return Task.CompletedTask;
//        }
//    };
//});
////.AddJwtBearer(options =>
////{
////    options.TokenValidationParameters = new TokenValidationParameters
////    {
////        // Validates the digital signature of the token
////        ValidateIssuerSigningKey = true,
////        // Use the same secret key defined in your IJwtAuthManager
////        IssuerSigningKey = new SymmetricSecurityKey(key), // Uses your specific SecretKey

////        // Set these to false if you aren't strictly validating the URL/Source
////        ValidateIssuer = false,
////        ValidateAudience = false,

////        // Ensures the token is not expired
////        ValidateLifetime = true,

////        // Removes the default 5-minute grace period for expiration
////        ClockSkew = TimeSpan.Zero
////    };
////});

//// ==========================================================
//// 2. DATABASE PROVISIONING
//// ==========================================================
//builder.Services.AddDbContext<VideoGameDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

//// ==========================================================
//// 3. INFRASTRUCTURE & UTILITIES (Low-level Helpers)
//// ==========================================================
//builder.Services.AddScoped<GABCEncryption>();
//builder.Services.AddScoped<EntityExtension>();
//builder.Services.AddScoped<ILogsHelper, LogsHelper>();
//builder.Services.AddScoped<IJwtAuthManager, JwtAuthManager>();

//// ==========================================================
//// 4. APPLICATION SERVICES & REPOSITORIES (Business Logic)
//// ==========================================================
//builder.Services.AddScoped<IActionResultHelper, ActionResultHelper>();
//builder.Services.AddScoped<IUserService, UserService>();
//builder.Services.AddScoped<VideoGameRepository>();
//builder.Services.AddScoped<IEmployeeService, EmployeeService>();
//builder.Services.AddScoped<IOrgManagementService, OrgManagementService>();

//// ==========================================================
//// 5. BUILD THE APP
//// ==========================================================
//var app = builder.Build();

//// 2. Use CORS (Must be placed between UseRouting and UseAuthorization)
//app.UseRouting();
//app.UseCors("AllowAngular");


//// ==========================================================
//// 6. HTTP REQUEST PIPELINE (Middleware)
//// ==========================================================
//if (app.Environment.IsDevelopment())
//{
//    app.MapScalarApiReference();
//    app.MapOpenApi();
//}

//app.UseHttpsRedirection();

//// Order is critical: Authentication identifies the user, Authorization checks permissions
//app.UseAuthentication();
//app.UseAuthorization();

//app.MapControllers();

//app.Run();