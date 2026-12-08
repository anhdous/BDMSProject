using ApplicationCore.Interfaces.Repositories;
using ApplicationCore.Interfaces.Services;
using ApplicationCore.Models;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Data.Common;

public class BloodUnitService : IBloodUnitService
{
  private const string StatusAvailable = "Available";
  private const string StatusIssued = "Issued";
  private const string RequestPending = "Pending";
  private const string RequestPartiallyFulfilled = "Partially Fulfilled";
  private const string RequestCompleted = "Completed";

  private readonly IConfiguration _cfg;
  public BloodUnitService(IConfiguration cfg)
  {
    _cfg = cfg;
  }
  public async Task<int> AddRequest(BloodRequestModel m)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);

    const string sql = @"
        INSERT INTO dbo.BloodRequest
        (
            RequestDate,
            BloodType,
            RhFactor,
            ComponentType,
            Quantity,
            UrgencyLevel,
            Status,
            HospitalID
        )
        VALUES
        (
            @RequestDate,
            @BloodType,
            @RhFactor,
            @ComponentType,
            @Quantity,
            @UrgencyLevel,
            @Status,
            @HospitalID
        );

        SELECT CAST(SCOPE_IDENTITY() AS INT);
    ";

    var id = await conn.ExecuteScalarAsync<int>(sql, new
    {
      m.RequestDate,
      m.BloodType,
      m.RhFactor,
      m.ComponentType,
      m.Quantity,
      m.UrgencyLevel,
      m.Status,
      m.HospitalID
    });
    return id;

  }
  public async Task<PagedResult<BloodRequestModel>> GetRequestsByHospital(int hospitalId, int page, int pageSize)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);

    const string countSql = "SELECT COUNT(*) FROM dbo.BloodRequest WHERE HospitalID = @HospitalID;";
    var totalCount = await conn.ExecuteScalarAsync<int>(countSql, new { HospitalID = hospitalId });

    pageSize = PaginationDefaults.NormalizePageSize(pageSize);
    page = PaginationDefaults.ClampPage(page, pageSize, totalCount);

    const string sql = @"
        SELECT 
            RequestID,
            RequestDate,
            BloodType,
            RhFactor,
            ComponentType,
            Quantity,
            UrgencyLevel,
            Status,
            HospitalID
        FROM dbo.BloodRequest
        WHERE HospitalID = @HospitalID
        ORDER BY RequestDate DESC, RequestID DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
    ";

    var requests = await conn.QueryAsync<BloodRequestModel>(sql, new
    {
      HospitalID = hospitalId,
      Offset = PaginationDefaults.Offset(page, pageSize),
      PageSize = pageSize
    });
    return PaginationDefaults.Create(requests.ToList(), page, pageSize, totalCount);
  }

  public async Task<PagedResult<BloodRequestModel>> GetPendingRequests(int page, int pageSize)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);

    const string countSql = @"
        SELECT COUNT(*)
        FROM BloodRequest r
        WHERE r.Status in ('Pending','Partially Fulfilled');";
    var totalCount = await conn.ExecuteScalarAsync<int>(countSql);

    pageSize = PaginationDefaults.NormalizePageSize(pageSize);
    page = PaginationDefaults.ClampPage(page, pageSize, totalCount);

    const string sql = @"
        SELECT r.*,
              (SELECT COUNT(*)
              FROM BloodUnit b
              WHERE b.BloodType = r.BloodType
                AND b.RhFactor = r.RhFactor
                AND b.ComponentType = r.ComponentType
                AND b.Status = 'Available'
              ) AS AvailableUnits
        FROM BloodRequest r
        WHERE r.Status in ('Pending','Partially Fulfilled')
        ORDER BY
          CASE WHEN (
                    SELECT COUNT(*) 
                    FROM BloodUnit u
                    WHERE 
                        u.BloodType = r.BloodType
                        AND u.RhFactor = r.RhFactor
                        AND u.ComponentType = r.ComponentType
                        AND u.Status = 'Available'
                ) > 0 THEN 0 ELSE 1 END,
          CASE r.UrgencyLevel
              WHEN 'Critical' THEN 1
              WHEN 'High' THEN 2
              WHEN 'Medium' THEN 3
              WHEN 'Low' THEN 4
              ELSE 5
          END,
          r.RequestDate ASC,
          r.RequestID ASC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

    var requests = await conn.QueryAsync<BloodRequestModel>(sql, new
    {
      Offset = PaginationDefaults.Offset(page, pageSize),
      PageSize = pageSize
    });
    return PaginationDefaults.Create(requests.ToList(), page, pageSize, totalCount);
  }

  public async Task<PagedResult<BloodInventoryRecord>> GetInventory(
      string? componentType,
      string? bloodType,
      string? rhFactor,
      string? status,
      int page,
      int pageSize)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);

    return await QueryPagedProcedureAsync<BloodInventoryRecord>(
        conn,
        "sp_CheckBloodProductAvailability",
        new
        {
          ComponentType = string.IsNullOrEmpty(componentType) ? null : componentType,
          BloodType = string.IsNullOrEmpty(bloodType) ? null : bloodType,
          RhFactor = string.IsNullOrEmpty(rhFactor) ? null : rhFactor,
          Status = string.IsNullOrEmpty(status) ? null : status
        },
        page,
        pageSize);
  }

  public async Task<PagedResult<UsageReportDetailModel>> GetUsageReport(
      DateTime startDate,
      DateTime endDate,
      string? componentType,
      string? bloodType,
      string? rhFactor,
      int page,
      int pageSize)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);

    return await QueryPagedProcedureAsync<UsageReportDetailModel>(
        conn,
        "sp_BloodUsageTrend",
        new
        {
          StartDate = startDate,
          EndDate = endDate,
          ComponentType = string.IsNullOrEmpty(componentType) ? null : componentType,
          BloodType = string.IsNullOrEmpty(bloodType) ? null : bloodType,
          RhFactor = string.IsNullOrEmpty(rhFactor) ? null : rhFactor
        },
        page,
        pageSize);
  }

  /// <summary>
  /// Calls a stored procedure that returns (1) one page of rows and (2) a single
  /// TotalCount row. If a caller asks for a page beyond the end, the page is
  /// clamped and the procedure is called once more so the offset matches.
  /// </summary>
  private static async Task<PagedResult<T>> QueryPagedProcedureAsync<T>(
      SqlConnection conn,
      string procedureName,
      object parameters,
      int page,
      int pageSize,
      CancellationToken cancellationToken = default)
  {
    pageSize = PaginationDefaults.NormalizePageSize(pageSize);
    page = PaginationDefaults.NormalizePage(page);

    for (var attempt = 0; attempt < 2; attempt++)
    {
      var pagedParameters = new DynamicParameters(parameters);
      pagedParameters.Add("@Offset", PaginationDefaults.Offset(page, pageSize));
      pagedParameters.Add("@PageSize", pageSize);

      using var multi = await conn.QueryMultipleAsync(new CommandDefinition(
          procedureName,
          pagedParameters,
          commandType: CommandType.StoredProcedure,
          cancellationToken: cancellationToken));

      var items = (await multi.ReadAsync<T>()).ToList();
      var totalCount = await multi.ReadSingleAsync<int>();

      var clampedPage = PaginationDefaults.ClampPage(page, pageSize, totalCount);
      if (clampedPage != page)
      {
        page = clampedPage;
        continue;
      }

      return PaginationDefaults.Create(items, page, pageSize, totalCount);
    }

    throw new InvalidOperationException($"Paged procedure '{procedureName}' did not return a page.");
  }

  public async Task<List<BloodUnitModel>> GetAvailableUnits(string bloodType, string rh, string component)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);

    const string sql = @"
        SELECT *
        FROM BloodUnit
        WHERE Status = 'Available'
          AND RequestID IS NULL
          AND BloodType = @BloodType
          AND RhFactor = @RhFactor
          AND ComponentType = @ComponentType
          AND ExpiryDate >= CAST(SYSUTCDATETIME() AS date)
        ORDER BY CollectionDate;
    ";

    var units = await conn.QueryAsync<BloodUnitModel>(sql, new
    {
      BloodType = bloodType,
      RhFactor = rh,
      ComponentType = component
    });
    return units.ToList();
  }

  public async Task<DistributionResult> AssignUnitsToRequest(
      int requestId,
      IReadOnlyCollection<int> unitIds,
      CancellationToken cancellationToken = default)
  {
    if (unitIds is null || unitIds.Count == 0)
      return DistributionResult.Failure("Select at least one blood unit.");

    var ids = unitIds.Where(id => id > 0).Distinct().OrderBy(id => id).ToArray();
    if (ids.Length == 0)
      return DistributionResult.Failure("Select at least one valid blood unit.");

    var cs = _cfg.GetConnectionString("Default")
        ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

    await using var conn = new SqlConnection(cs);
    await conn.OpenAsync(cancellationToken);
    await using var tx = await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

    try
    {
      // 1. Lock the request row and read what it requires.
      var request = await conn.QuerySingleOrDefaultAsync<RequestRow>(new CommandDefinition(@"
          SELECT RequestID, Quantity, Status, BloodType, RhFactor, ComponentType
          FROM dbo.BloodRequest WITH (UPDLOCK, ROWLOCK)
          WHERE RequestID = @RequestID;",
          new { RequestID = requestId },
          tx,
          cancellationToken: cancellationToken));

      if (request is null)
        return await RollbackWithAsync(tx,
            DistributionResult.Failure("The request no longer exists."));

      if (request.Status != RequestPending && request.Status != RequestPartiallyFulfilled)
        return await RollbackWithAsync(tx,
            DistributionResult.Failure($"This request is '{request.Status}' and can no longer be distributed."));

      var alreadyAssigned = await conn.ExecuteScalarAsync<int>(new CommandDefinition(@"
          SELECT COUNT(*)
          FROM dbo.BloodUnit
          WHERE RequestID = @RequestID;",
          new { RequestID = requestId },
          tx,
          cancellationToken: cancellationToken));

      var remaining = request.Quantity - alreadyAssigned;
      if (remaining <= 0)
        return await RollbackWithAsync(tx,
            DistributionResult.Failure("This request has already received all requested units."));

      if (ids.Length > remaining)
        return await RollbackWithAsync(tx,
            DistributionResult.Failure($"You selected {ids.Length} unit(s), but only {remaining} are still required."));

      // 2. Lock the selected units in a deterministic order and validate them.
      var units = (await conn.QueryAsync<UnitRow>(new CommandDefinition(@"
          SELECT UnitID,
                 Status,
                 BloodType,
                 RhFactor,
                 ComponentType,
                 CAST(CASE WHEN ExpiryDate >= CAST(SYSUTCDATETIME() AS date) THEN 1 ELSE 0 END AS bit) AS IsNotExpired
          FROM dbo.BloodUnit WITH (UPDLOCK, ROWLOCK)
          WHERE UnitID IN @UnitIds
          ORDER BY UnitID;",
          new { UnitIds = ids },
          tx,
          cancellationToken: cancellationToken))).ToList();

      if (units.Count != ids.Length)
      {
        var missing = ids.Except(units.Select(u => u.UnitID));
        return await RollbackWithAsync(tx,
            DistributionResult.Failure($"These unit(s) no longer exist: {string.Join(", ", missing)}."));
      }

      foreach (var unit in units)
      {
        if (!string.Equals(unit.Status, StatusAvailable, StringComparison.OrdinalIgnoreCase))
          return await RollbackWithAsync(tx,
              DistributionResult.Failure($"Unit {unit.UnitID} is no longer available (status: '{unit.Status}')."));

        if (!string.Equals(unit.BloodType, request.BloodType, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(unit.RhFactor, request.RhFactor, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(unit.ComponentType, request.ComponentType, StringComparison.OrdinalIgnoreCase))
          return await RollbackWithAsync(tx,
              DistributionResult.Failure(
                  $"Unit {unit.UnitID} does not match the requested product " +
                  $"{request.BloodType}{request.RhFactor} {request.ComponentType}."));

        if (!unit.IsNotExpired)
          return await RollbackWithAsync(tx,
              DistributionResult.Failure($"Unit {unit.UnitID} has expired."));
      }

      // 3. One set-based, guarded UPDATE.
      var affected = await conn.ExecuteAsync(new CommandDefinition(@"
          UPDATE dbo.BloodUnit
          SET RequestID = @RequestID,
              Status    = @Issued
          WHERE UnitID IN @UnitIds
            AND Status = @Available
            AND RequestID IS NULL
            AND ExpiryDate >= CAST(SYSUTCDATETIME() AS date)
            AND BloodType = @BloodType
            AND RhFactor = @RhFactor
            AND ComponentType = @ComponentType;",
          new
          {
            RequestID = requestId,
            Issued = StatusIssued,
            Available = StatusAvailable,
            UnitIds = ids,
            request.BloodType,
            request.RhFactor,
            request.ComponentType
          },
          tx,
          cancellationToken: cancellationToken));

      if (affected != ids.Length)
        return await RollbackWithAsync(tx,
            DistributionResult.Failure("One or more units changed while you were distributing. Refresh and try again."));

      // 4. Recompute and persist the request status in the same transaction.
      var totalAssigned = alreadyAssigned + affected;
      var newStatus = totalAssigned >= request.Quantity
          ? RequestCompleted
          : totalAssigned == 0
              ? RequestPending
              : RequestPartiallyFulfilled;

      var updated = await conn.ExecuteAsync(new CommandDefinition(@"
          UPDATE dbo.BloodRequest
          SET Status = @Status
          WHERE RequestID = @RequestID;",
          new { Status = newStatus, RequestID = requestId },
          tx,
          cancellationToken: cancellationToken));

      if (updated != 1)
        return await RollbackWithAsync(tx,
            DistributionResult.Failure("The request status could not be updated; no units were distributed."));

      await tx.CommitAsync(cancellationToken);
      return DistributionResult.Success(affected, totalAssigned, newStatus);
    }
    catch
    {
      try
      {
        // Ignore RequestAborted here: the rollback must still be attempted.
        await tx.RollbackAsync(CancellationToken.None);
      }
      catch
      {
        // Connection already broken; the original exception is the useful one.
      }

      throw;
    }
  }

  private static async Task<DistributionResult> RollbackWithAsync(
      DbTransaction transaction,
      DistributionResult result)
  {
    // Always attempt the rollback, even if the caller's request was cancelled.
    await transaction.RollbackAsync(CancellationToken.None);
    return result;
  }

  private sealed class RequestRow
  {
    public int RequestID { get; set; }
    public int Quantity { get; set; }
    public string Status { get; set; } = string.Empty;
    public string BloodType { get; set; } = string.Empty;
    public string RhFactor { get; set; } = string.Empty;
    public string ComponentType { get; set; } = string.Empty;
  }

  private sealed class UnitRow
  {
    public int UnitID { get; set; }
    public string Status { get; set; } = string.Empty;
    public string BloodType { get; set; } = string.Empty;
    public string RhFactor { get; set; } = string.Empty;
    public string ComponentType { get; set; } = string.Empty;
    public bool IsNotExpired { get; set; }
  }

  public async Task<BloodRequestModel?> GetRequestById(int id)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);

    const string sql = @"
        SELECT 
            RequestID,
            RequestDate,
            BloodType,
            RhFactor,
            ComponentType,
            Quantity,
            UrgencyLevel,
            Status,
            HospitalID
        FROM dbo.BloodRequest
        WHERE RequestID = @RequestID;
    ";

    return await conn.QueryFirstOrDefaultAsync<BloodRequestModel>(sql, new
    {
      RequestID = id
    });
  }

  public async Task<int> CountAssignedUnits(int requestId)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);

    return await conn.ExecuteScalarAsync<int>(@"
        SELECT COUNT(*) 
        FROM BloodUnit
        WHERE RequestID = @RequestID
    ", new { RequestID = requestId });
  }

}