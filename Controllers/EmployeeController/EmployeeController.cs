using Core.Data.Model;
using Core.Service.Interface;
using HRIS.Service.Interface;
using HRIS.Service.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
// ✅ Add this using at the top of your controller file
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

using System.Text.Json;

namespace HRIS.Controller.Controllers.EmployeeController
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class EmployeeController : ControllerBase
    {
        private readonly IEmployeeService _employeeService;
        private readonly IUserService _userService;

        public EmployeeController(IEmployeeService employeeService, IUserService userService)
        {
            _employeeService = employeeService;
            _userService = userService;
        }

        //[HttpPost("bulk-register")]
        //public async Task<IActionResult> PostEmployeeManagementBulk([FromBody] JsonElement stagedEmployees)
        //{
        //    try
        //    {
        //        // Extract the user ID from the JWT token claims
        //        var adminIdClaim = User.FindFirst("id")?.Value;
        //        if (string.IsNullOrEmpty(adminIdClaim))
        //        {
        //            return Unauthorized("User ID not found in token.");
        //        }

        //        int adminId = int.Parse(adminIdClaim);

        //        // Pass the dynamic JSON array and admin ID to the service layer
        //        var rowsAffected = await _employeeService.PostEmployeeBulkRegistration(stagedEmployees, adminId);

        //        if (rowsAffected == 0)
        //        {
        //            return BadRequest("No records were saved. Ensure the staging grid contains valid data.");
        //        }

        //        return Ok(new
        //        {
        //            Success = true,
        //            Message = $"{rowsAffected} employees successfully registered.",
        //            Timestamp = DateTime.UtcNow
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        // Standard error response for technical issues or database failures
        //        return StatusCode(500, $"Internal server error: {ex.Message}");
        //    }
        //}

        [HttpPost("register")]
        public async Task<IActionResult> RegisterEmployee([FromForm] string employeeData,[FromForm] string complianceData)
        {
            try
            {
                // Hybrid Step Setup: Securely grab your Admin ID from the JWT bearer token claims
                var adminIdClaim = User.FindFirst("UserID")?.Value; // Matches your established token configuration
                if (string.IsNullOrEmpty(adminIdClaim)) return Unauthorized(new { message = "User ID claim is missing from token." });
                string adminId = adminIdClaim;

                if (string.IsNullOrEmpty(employeeData) || string.IsNullOrEmpty(complianceData))
                {
                    return BadRequest(new { message = "Missing mandatory payloads." });
                }

                // 1. Parse compliance data to prepare metadata & filenames *before* database execution
                using var complianceJsonDoc = JsonDocument.Parse(complianceData);
                var formFiles = Request.Form.Files;

                var preparedComplianceList = new System.Collections.Generic.List<object>();
                var filesToSaveLater = new System.Collections.Generic.List<(IFormFile File, string TargetPath)>();

                string baseRootPath = @"C:\HRIS EmployeeRequirements";

                foreach (var item in complianceJsonDoc.RootElement.EnumerateArray())
                {
                    string docType = item.GetProperty("docType").GetString();
                    string expiryDate = item.TryGetProperty("expiryDate", out var exp) ? exp.GetString() : null;
                    string remarks = item.TryGetProperty("remarks", out var rem) ? rem.GetString() : null;
                    string medicalStatus = item.TryGetProperty("medicalStatus", out var med) ? med.GetString() : null;

                    string originalFileName = null;
                    string storedFileName = null;

                    var file = formFiles.GetFile(docType);
                    if (file != null && file.Length > 0)
                    {
                        originalFileName = Path.GetFileName(file.FileName);
                        string fileExtension = Path.GetExtension(originalFileName);

                        // Pre-calculate the unique file name here so it can go to the database
                        storedFileName = $"{docType}_{Guid.NewGuid()}{fileExtension}";

                        // Queue the file up to be saved physically ONLY after DB confirmation
                        filesToSaveLater.Add((file, storedFileName));
                    }

                    preparedComplianceList.Add(new
                    {
                        DocType = docType,
                        ExpiryDate = expiryDate,
                        Remarks = remarks,
                        MedicalStatus = medicalStatus,
                        OriginalFileName = originalFileName,
                        StoredFileName = storedFileName
                    });
                }

                // Serialize the compliance payload containing the calculated file targets back to JSON
                string finalizedComplianceJson = JsonSerializer.Serialize(preparedComplianceList);

                // 2. Execute the SINGLE Stored Procedure & Hybrid User Provisioning via your service layer
                // Pass adminId along to ensure accurate auditing and context mapping
                var serviceResult = await _employeeService.RegisterEmployeeUnifiedAsync(employeeData, finalizedComplianceJson, adminId);

                if (!serviceResult.IsSuccess)
                {
                    return StatusCode(500, new { message = serviceResult.ErrorMessage });
                }

                string newEmpId = serviceResult.EmpID;

                // 3. DATABASE & IDENTITY SUCCESSFUL! Now, safely write the files to Drive C
                string employeeDirectory = Path.Combine(baseRootPath, newEmpId);

                if (filesToSaveLater.Count > 0 && !Directory.Exists(employeeDirectory))
                {
                    Directory.CreateDirectory(employeeDirectory);
                }

                foreach (var item in filesToSaveLater)
                {
                    string fullPhysicalPath = Path.Combine(employeeDirectory, item.TargetPath);
                    //using (var stream = new FileStream(fullPhysicalPath, FileMode.Create))
                    using (var stream = new FileStream(fullPhysicalPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true))
                    {
                        await item.File.CopyToAsync(stream);
                        await stream.FlushAsync(); // Force Windows to release the handle immediately
                    }
                }

                return Ok(new { message = "Employee data, user account, and files saved successfully!", employeeId = newEmpId });
            }
            catch (JsonException)
            {
                return BadRequest(new { message = "Malformed JSON input strings detected." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred during processing execution.", details = ex.Message });
            }
        }

        [HttpPost("Onboard")]
        public async Task<IActionResult> OnboardEmployee([FromBody] EmployeeRegistrationDto dto)
        {
            // 1. Automatically grab your Admin ID from the JWT token
            var adminIdClaim = User.FindFirst("UserID")?.Value;
            if (string.IsNullOrEmpty(adminIdClaim)) return Unauthorized();

            //int adminId = int.Parse(adminIdClaim);

            // 2. Step One: Create the Employee Record
            // This maps to your EMP.Employee table
            var isEmployeeCreated = await _employeeService.OnboardEmployee(dto);

            if (!isEmployeeCreated)
            {
                return BadRequest(new { message = "Failed to create employee record. EmpID may already exist." });
            }

            return Ok(new { message = "Employee onboarded and user account created successfully." });
        }

        [HttpGet("Employeelist")]
        public async Task<IActionResult> GetEmployees([FromQuery] string empId = "",[FromQuery] string searchTerm = "",
            [FromQuery] int? deptId = null,[FromQuery] int? statusId = null,[FromQuery] int pageNumber = 1,[FromQuery] int pageSize = 50, 
            [FromQuery] int isEditMode = 0)
         {
            try
            {
                var callerIdClaim = User.FindFirst("UserID")?.Value;
                if (string.IsNullOrEmpty(callerIdClaim))
                    return Unauthorized(new { message = "User ID claim is missing from token." });

                // ✅ Guard against bad page values
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 200) pageSize = 50;

                var result = await _employeeService.GetEmployeesAsync(
                    empId, searchTerm, deptId, statusId, pageNumber, pageSize, isEditMode
                );

                if (!result.IsSuccess)
                    return StatusCode(500, new { message = result.ErrorMessage });

                return Ok(new
                {
                    data = result.Data,
                    pagination = result.Pagination
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "An error occurred while retrieving employee records.",
                    details = ex.Message
                });
            }
        }

        private static bool IsAllowedDocType(string docType)
        {
            var allowedDocTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "EMPLOYEE_PHOTO",
        "NBI",
        "POLICE",
        "BARANGAY",
        "DRIVERS_LICENSE",
        "MEDICAL",
        "PASSPORT",
        "VISA",
        "WORK_PERMIT",
        "PREV_EMPLOYER_CLEARANCE"
    };

            return allowedDocTypes.Contains(docType);
        }

        [HttpPut("update/{empId}")]
        public async Task<IActionResult> UpdateEmployee(string empId, [FromForm] string employeeData, [FromForm] string complianceData)
        {
            const long MaxFileBytes = 4 * 1024 * 1024;
            string baseRootPath = @"C:\HRIS EmployeeRequirements";

            var savedNewFiles = new List<string>();

            try
            {
                var adminIdClaim = User.FindFirst("UserID")?.Value;

                if (string.IsNullOrEmpty(adminIdClaim))
                    return Unauthorized(new { message = "User ID claim is missing from token." });

                if (string.IsNullOrWhiteSpace(empId))
                    return BadRequest(new { message = "Employee ID is required." });

                if (string.IsNullOrWhiteSpace(employeeData) || string.IsNullOrWhiteSpace(complianceData))
                    return BadRequest(new { message = "Missing mandatory payloads." });

                string employeeDirectory = Path.Combine(baseRootPath, empId);

                if (!IsSafeChildPath(baseRootPath, employeeDirectory))
                    return BadRequest(new { message = "Invalid employee file path." });

                Directory.CreateDirectory(employeeDirectory);

                using var complianceJsonDoc = JsonDocument.Parse(complianceData);
                var formFiles = Request.Form.Files;

                var preparedComplianceList = new List<object>();
                var filesToSaveBeforeDb = new List<(IFormFile File, string StoredFileName)>();

                foreach (var item in complianceJsonDoc.RootElement.EnumerateArray())
                {

                    string docType = GetString(item, "docType") ?? "";
                    if (!IsAllowedDocType(docType))
                    {
                        return BadRequest(new { message = $"Unsupported document type: {docType}" });
                    }
                    string expiryDate = GetString(item, "expiryDate");
                    string remarks = GetString(item, "remarks");
                    string medicalStatus = GetString(item, "medicalStatus");
                    string existingStoredFileName = GetString(item, "existingStoredFileName");

                    bool removeFile =
                        item.TryGetProperty("removeFile", out var removeProp)
                        && removeProp.ValueKind == JsonValueKind.True;

                    string originalFileName = null;
                    string storedFileName = null;

                    var file = formFiles.GetFile(docType);

                    if (file != null && file.Length > 0)
                    {
                        if (file.Length > MaxFileBytes)
                            return BadRequest(new { message = $"{docType} file exceeds the 4MB limit." });

                        originalFileName = Path.GetFileName(file.FileName);
                        string extension = Path.GetExtension(originalFileName).ToLowerInvariant();

                        if (!IsAllowedExtension(docType, extension))
                            return BadRequest(new { message = $"{docType} has an unsupported file type." });

                        storedFileName = $"{docType}_{Guid.NewGuid()}{extension}";
                        filesToSaveBeforeDb.Add((file, storedFileName));
                        removeFile = false;
                    }

                    preparedComplianceList.Add(new
                    {
                        DocType = docType,
                        ExpiryDate = expiryDate,
                        Remarks = remarks,
                        MedicalStatus = medicalStatus,
                        OriginalFileName = originalFileName,
                        StoredFileName = storedFileName,
                        ExistingStoredFileName = existingStoredFileName,
                        RemoveFile = removeFile
                    });
                }

                foreach (var item in filesToSaveBeforeDb)
                {
                    string fullPhysicalPath = Path.Combine(employeeDirectory, item.StoredFileName);

                    if (!IsSafeChildPath(employeeDirectory, fullPhysicalPath))
                        return BadRequest(new { message = "Invalid upload target path." });

                    await using var stream = new FileStream(
                        fullPhysicalPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true);

                    await item.File.CopyToAsync(stream);
                    await stream.FlushAsync();

                    savedNewFiles.Add(fullPhysicalPath);
                }

                string finalizedComplianceJson = JsonSerializer.Serialize(preparedComplianceList);

                var serviceResult = await _employeeService.UpdateEmployeeUnifiedAsync(
                    empId,
                    employeeData,
                    finalizedComplianceJson,
                    adminIdClaim
                );

                if (!serviceResult.IsSuccess)
                {
                    foreach (var path in savedNewFiles){SafeDelete(path);}
                    return StatusCode(500, new { message = serviceResult.ErrorMessage });
                }

                foreach (var oldFile in serviceResult.FilesToDelete)
                {
                    string oldPath = Path.Combine(oldFile.ServerPath, oldFile.StoredFileName);
                    if (IsSafeChildPath(baseRootPath, oldPath)){SafeDelete(oldPath);}
                }

                return Ok(new
                {
                    message = "Employee record updated successfully.",
                    employeeId = empId
                });
            }
            catch (JsonException)
            {
                foreach (var path in savedNewFiles)
                {
                    SafeDelete(path);
                }

                return BadRequest(new { message = "Malformed JSON input strings detected." });
            }
            catch (Exception ex)
            {
                foreach (var path in savedNewFiles)
                {
                    SafeDelete(path);
                }

                return StatusCode(500, new
                {
                    message = "An error occurred while updating employee.",
                    details = ex.Message
                });
            }
        }

        private static string GetString(JsonElement item, string propertyName)
        {
            if (!item.TryGetProperty(propertyName, out var prop))
                return null;

            if (prop.ValueKind == JsonValueKind.Null || prop.ValueKind == JsonValueKind.Undefined)
                return null;

            return prop.GetString();
        }

        private static bool IsAllowedExtension(string docType, string extension)
        {
            var imageExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png"
    };

            var documentExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".pdf", ".doc", ".docx"
    };

            if (string.Equals(docType, "EMPLOYEE_PHOTO", StringComparison.OrdinalIgnoreCase))
                return imageExtensions.Contains(extension);

            return documentExtensions.Contains(extension);
        }

        private static bool IsSafeChildPath(string rootPath, string candidatePath)
        {
            string fullRoot = Path.GetFullPath(rootPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            string fullCandidate = Path.GetFullPath(candidatePath);

            return fullCandidate.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase);
        }

        private static void SafeDelete(string fullPath)
        {
            try
            {
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }
            catch
            {
                // Do not fail the whole request because of old-file cleanup.
                // Add ILogger later if you want to log orphan cleanup failures.
            }
        }



        //===================================
        // ✅ Path and filename come from the frontend — no DB query needed
        [HttpGet("photo/thumbnail")]
        public IActionResult GetEmployeeThumbnail([FromQuery] string serverPath,[FromQuery] string fileName) 
            => ServePhoto(serverPath, fileName, thumbnail: true);

        [HttpGet("photo")]
        public IActionResult GetEmployeePhoto([FromQuery] string serverPath,[FromQuery] string fileName)
            => ServePhoto(serverPath, fileName, thumbnail: false);

        private IActionResult ServePhoto(string serverPath, string fileName, bool thumbnail)
        {
            try
            {
                if (string.IsNullOrEmpty(serverPath) || string.IsNullOrEmpty(fileName))
                    return NotFound(new { message = "No photo on file." });

                string fullPath = Path.Combine(serverPath, fileName);

                if (!System.IO.File.Exists(fullPath))
                    return NotFound(new { message = "File not found on server." });

                byte[] imageBytes;

                if (thumbnail)
                {
                    // ✅ System.Drawing.Common — no license required
                    using var original = Image.FromFile(fullPath);
                    using var thumb = new Bitmap(48, 48);
                    using var graphics = Graphics.FromImage(thumb);

                    graphics.CompositingQuality = CompositingQuality.HighQuality;
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.SmoothingMode = SmoothingMode.HighQuality;

                    // ✅ Center-crop to square before resizing
                    int srcSize = Math.Min(original.Width, original.Height);
                    int srcX = (original.Width - srcSize) / 2;
                    int srcY = (original.Height - srcSize) / 2;

                    graphics.DrawImage(original,
                        new Rectangle(0, 0, 48, 48),          // destination
                        new Rectangle(srcX, srcY, srcSize, srcSize),  // source (cropped square)
                        GraphicsUnit.Pixel
                    );

                    using var ms = new MemoryStream();
                    thumb.Save(ms, ImageFormat.Jpeg);
                    imageBytes = ms.ToArray();
                }
                else
                {
                    imageBytes = System.IO.File.ReadAllBytes(fullPath);
                }

                var provider = new FileExtensionContentTypeProvider();
                if (!provider.TryGetContentType(fullPath, out var contentType))
                    contentType = "image/jpeg";

                Response.Headers["Cache-Control"] = "private, max-age=3600";
                return File(imageBytes, contentType);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Photo retrieval failed.", details = ex.Message });
            }
        }

        [HttpGet("file")]
        public IActionResult GetEmployeeComplianceFile(
    [FromQuery] string serverPath,
    [FromQuery] string fileName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(serverPath) || string.IsNullOrWhiteSpace(fileName))
                    return NotFound(new { message = "No file on record." });

                string fullPath = Path.Combine(serverPath, fileName);

                if (!System.IO.File.Exists(fullPath))
                    return NotFound(new { message = "File not found on server." });

                var provider = new FileExtensionContentTypeProvider();

                if (!provider.TryGetContentType(fullPath, out var contentType))
                    contentType = "application/octet-stream";

                Response.Headers["Cache-Control"] = "private, max-age=3600";

                return PhysicalFile(fullPath, contentType, fileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "File retrieval failed.",
                    details = ex.Message
                });
            }
        }


    }
}
