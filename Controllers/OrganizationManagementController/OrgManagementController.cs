using Core.Service.Interface;
using Core.Service.Service;
using HRIS.Service.Interface;
using HRIS.Service.Service;

using System;
using System.Collections.Generic;

//using HRIS.Service.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace HRIS.Controller.Controllers.OrganizationManagementController
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class OrgManagementController : ControllerBase
    {
        private readonly IOrgManagementService _orgService;
        private readonly IOrgLookupService _orgLookupService;
        private readonly IHRISOrgManagement _hrisOrgManagement;

        private static readonly HashSet<string> AllowedTransactionTypes =
            new(StringComparer.OrdinalIgnoreCase)
                {
                        "BU",
                        "Division",
                        "Department",
                        "Position",
                        "JobTitle"
                };

        private static readonly HashSet<string> AllowedActionTypes =
            new(StringComparer.OrdinalIgnoreCase)
                {
                    "NEW",
                    "EDIT"
                };

        public OrgManagementController(IOrgManagementService orgService, IOrgLookupService orgLookupService, IHRISOrgManagement hrisOrgManagementService)
        {
            _orgService = orgService;
            _orgLookupService = orgLookupService;
            _hrisOrgManagement = hrisOrgManagementService;
        }


        [HttpGet("organizationHierarchy/{jobTitleId}")]
        public async Task<IActionResult> GetOrganizationHierarchy(int jobTitleId)
        {
            // Fetches the raw dynamic result from the Stored Procedure via Core.Service
            var hierarchy = await _orgService.GetHierarchyByJobTitleAsync(jobTitleId);

            if (hierarchy == null)
            {
                return NotFound($"No organizational hierarchy found for Job Title ID: {jobTitleId}");
            }

            return Ok(hierarchy);
        }

        [HttpGet("job-titles")]
        public async Task<IActionResult> GetJobTitles()
         {
            try
            {
                var titles = await _orgService.GetJobTitlesLookupAsync();
                return Ok(titles);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("getShift/{shiftCode?}")]
        public async Task<IActionResult> getShift(string? shiftCode = "")
        {
            // Fetches the raw dynamic result from the Stored Procedure via Core.Service
            var shiftData = await _orgService.loadShiftMasterData(shiftCode);

            if (shiftData == null)
            {
                return NotFound($"No Shift found for Shift Code: {shiftCode}");
            }

            return Ok(shiftData);
        }

        [HttpGet("getEmploymentType/{employmentTypeId?}")]
        public async Task<IActionResult> getEmploymentType(int? employmentTypeId = null)
        {
            // Fetches the raw dynamic result from the Stored Procedure via Core.Service
            var employmentTypeData = await _orgService.loadEmploymentTypeMasterData(employmentTypeId);

            if (employmentTypeData == null)
            {
                return NotFound($"No Employment Type found for Employment Type Id: {employmentTypeId}");
            }

            return Ok(employmentTypeData);
        }


        [HttpGet("list")]
        public async Task<IActionResult> GetOrgMasterList(
                    [FromQuery] string transactionType,
                    [FromQuery] string searchTerm = "",
                    [FromQuery] bool includeInactive = true)
        {
            if (string.IsNullOrWhiteSpace(transactionType))
                return BadRequest(new { message = "TransactionType is required." });

            if (!AllowedTransactionTypes.Contains(transactionType))
                return BadRequest(new { message = $"Invalid TransactionType: {transactionType}" });

            try
            {
                var rows = await _hrisOrgManagement.GetOrgMasterListAsync(
                    transactionType,
                    searchTerm ?? string.Empty,
                    includeInactive
                );

                return Ok(new
                {
                    transactionType,
                    count = rows.Count,
                    data = rows
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Failed to load organizational master data.",
                    details = ex.Message
                });
            }
        }

        [HttpGet("lookups")]
        public async Task<IActionResult> GetOrgMasterLookups(
            [FromQuery] string transactionType = "")
        {
            if (!string.IsNullOrWhiteSpace(transactionType) &&
                !AllowedTransactionTypes.Contains(transactionType))
            {
                return BadRequest(new { message = $"Invalid TransactionType: {transactionType}" });
            }

            try
            {
                var result = await _orgLookupService.GetOrgMasterLookupsAsync(
                    transactionType ?? string.Empty
                );

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Failed to load organizational master lookups.",
                    details = ex.Message
                });
            }
        }

        [HttpPost("save")]
        public async Task<IActionResult> SaveOrgMasterData([FromBody] JsonElement body)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserID")?.Value;

                if (string.IsNullOrWhiteSpace(userIdClaim))
                    return Unauthorized(new { message = "User ID claim is missing from token." });

                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { message = "Invalid User ID claim." });

                if (!body.TryGetProperty("transactionType", out var transactionTypeProp))
                    return BadRequest(new { message = "transactionType is required." });

                if (!body.TryGetProperty("actionType", out var actionTypeProp))
                    return BadRequest(new { message = "actionType is required." });

                if (!body.TryGetProperty("payload", out var payloadProp))
                    return BadRequest(new { message = "payload is required." });

                var transactionType = transactionTypeProp.GetString();
                var actionType = actionTypeProp.GetString();

                if (string.IsNullOrWhiteSpace(transactionType))
                    return BadRequest(new { message = "transactionType is required." });

                if (string.IsNullOrWhiteSpace(actionType))
                    return BadRequest(new { message = "actionType is required." });

                if (!AllowedTransactionTypes.Contains(transactionType))
                    return BadRequest(new { message = $"Invalid TransactionType: {transactionType}" });

                if (!AllowedActionTypes.Contains(actionType))
                    return BadRequest(new { message = $"Invalid ActionType: {actionType}" });

                if (payloadProp.ValueKind != JsonValueKind.Array)
                    return BadRequest(new { message = "payload must be an array." });

                if (payloadProp.GetArrayLength() == 0)
                    return BadRequest(new { message = "payload cannot be empty." });

                var payloadJson = payloadProp.GetRawText();

                IDictionary<string, object> result;

                if (string.Equals(actionType, "NEW", StringComparison.OrdinalIgnoreCase))
                {
                    result = await _hrisOrgManagement.SaveNewOrgMasterDataAsync(
                        transactionType,
                        payloadJson,
                        userId
                    );
                }
                else
                {
                    result = await _hrisOrgManagement.SaveEditOrgMasterDataAsync(
                        transactionType,
                        payloadJson,
                        userId
                    );
                }

                return Ok(result);
            }
            catch (JsonException)
            {
                return BadRequest(new { message = "Malformed request body." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Failed to save organizational master data.",
                    details = ex.Message
                });
            }
        }













        }



}