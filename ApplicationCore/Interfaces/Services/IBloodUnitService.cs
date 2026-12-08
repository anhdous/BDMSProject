namespace ApplicationCore.Interfaces.Services;
using ApplicationCore.Models;

public interface IBloodUnitService 
{
  Task<int> AddRequest (BloodRequestModel model);
  Task<PagedResult<BloodRequestModel>> GetRequestsByHospital(int hospitalId, int page, int pageSize);
  Task<PagedResult<BloodRequestModel>> GetPendingRequests(int page, int pageSize);
  Task<PagedResult<BloodInventoryRecord>> GetInventory(
      string? componentType,
      string? bloodType,
      string? rhFactor,
      string? status,
      int page,
      int pageSize);
  Task<PagedResult<UsageReportDetailModel>> GetUsageReport(
      DateTime startDate,
      DateTime endDate,
      string? componentType,
      string? bloodType,
      string? rhFactor,
      int page,
      int pageSize);
  Task<List<BloodUnitModel>> GetAvailableUnits(string bloodType, string rh, string component);

  Task<DistributionResult> AssignUnitsToRequest(
      int requestId,
      IReadOnlyCollection<int> unitIds,
      CancellationToken cancellationToken = default);

  Task<BloodRequestModel?> GetRequestById(int id);
  Task<int> CountAssignedUnits(int requestId);
}
