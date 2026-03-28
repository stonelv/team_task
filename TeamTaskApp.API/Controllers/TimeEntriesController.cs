using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TeamTaskApp.API.DTOs;
using TeamTaskApp.API.Services;

namespace TeamTaskApp.API.Controllers
{
    [ApiController]
    [Route("api/time-entries")]
    [Authorize]
    public class TimeEntriesController : ControllerBase
    {
        private readonly ITimeEntryService _timeEntryService;

        public TimeEntriesController(ITimeEntryService timeEntryService)
        {
            _timeEntryService = timeEntryService;
        }

        private int GetCurrentUserId()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                throw new UnauthorizedAccessException("未找到用户标识");
            
            return int.Parse(userId);
        }

        [HttpPost]
        public async Task<IActionResult> CreateTimeEntry([FromBody] CreateTimeEntryRequest request)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _timeEntryService.CreateTimeEntryAsync(userId, request);
                return CreatedAtAction(nameof(GetTimeEntry), new { id = result.Id }, result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTimeEntry(int id, [FromBody] UpdateTimeEntryRequest request)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _timeEntryService.UpdateTimeEntryAsync(userId, id, request);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTimeEntry(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _timeEntryService.DeleteTimeEntryAsync(userId, id);
                
                if (!result)
                    return NotFound();
                
                return NoContent();
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetTimeEntry(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _timeEntryService.GetTimeEntryByIdAsync(userId, id);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetTimeEntries([FromQuery] TimeEntryQueryParameters parameters)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _timeEntryService.GetTimeEntriesAsync(userId, parameters);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("start-timer")]
        public async Task<IActionResult> StartTimer([FromBody] StartTimerRequest request)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _timeEntryService.StartTimerAsync(userId, request);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("end-timer")]
        public async Task<IActionResult> EndTimer([FromBody] EndTimerRequest request)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _timeEntryService.EndTimerAsync(userId, request);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("active-timer")]
        public async Task<IActionResult> GetActiveTimer()
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _timeEntryService.GetActiveTimerAsync(userId);
                
                if (result == null)
                    return NotFound();
                
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("daily-summary")]
        public async Task<IActionResult> GetDailySummary([FromQuery] int? projectId, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _timeEntryService.GetDailySummaryAsync(userId, projectId, startDate, endDate);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("member-summary/{projectId}")]
        public async Task<IActionResult> GetMemberSummary(int projectId, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _timeEntryService.GetMemberSummaryAsync(userId, projectId, startDate, endDate);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("export")]
        public async Task<IActionResult> ExportToCsv([FromQuery] TimeEntryQueryParameters parameters)
        {
            try
            {
                var userId = GetCurrentUserId();
                var csvBytes = await _timeEntryService.ExportToCsvAsync(userId, parameters);
                return File(csvBytes, "text/csv", $"time-entries-{DateTime.Now:yyyyMMddHHmmss}.csv");
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}