using TeamTaskApp.API.DTOs;
using TeamTaskApp.API.Models;

namespace TeamTaskApp.API.Services
{
    public interface ITimeEntryService
    {
        Task<TimeEntryResponse> CreateTimeEntryAsync(int userId, CreateTimeEntryRequest request);
        Task<TimeEntryResponse> UpdateTimeEntryAsync(int userId, int timeEntryId, UpdateTimeEntryRequest request);
        Task<bool> DeleteTimeEntryAsync(int userId, int timeEntryId);
        Task<TimeEntryResponse> GetTimeEntryByIdAsync(int userId, int timeEntryId);
        Task<PaginatedResponse<TimeEntryResponse>> GetTimeEntriesAsync(int userId, TimeEntryQueryParameters parameters);
        Task<TimeEntryResponse> StartTimerAsync(int userId, StartTimerRequest request);
        Task<TimeEntryResponse> EndTimerAsync(int userId, EndTimerRequest request);
        Task<TimeEntryResponse?> GetActiveTimerAsync(int userId);
        Task<IEnumerable<DailySummaryResponse>> GetDailySummaryAsync(int userId, int? projectId, DateTime startDate, DateTime endDate);
        Task<IEnumerable<MemberSummaryResponse>> GetMemberSummaryAsync(int userId, int projectId, DateTime? startDate, DateTime? endDate);
        Task<byte[]> ExportToCsvAsync(int userId, TimeEntryQueryParameters parameters);
    }
}