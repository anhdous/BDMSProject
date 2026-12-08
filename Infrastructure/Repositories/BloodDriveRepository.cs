using ApplicationCore.Models;
using ApplicationCore.Interfaces.Repositories;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
namespace Infrastructure.Repositories{
  public class BloodDriveRepository : IBloodDriveRepository
  {
  private readonly IConfiguration _cfg;
  public BloodDriveRepository(IConfiguration cfg) {
    _cfg = cfg;
    }
  public async Task<PagedResult<BloodDriveModel>> GetAllBloodDrives(int page, int pageSize)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);

    const string countSql = "SELECT COUNT(*) FROM dbo.BloodDrive;";
    var totalCount = await conn.ExecuteScalarAsync<int>(countSql);

    pageSize = PaginationDefaults.NormalizePageSize(pageSize);
    page = PaginationDefaults.ClampPage(page, pageSize, totalCount);

    const string dataSql = @"
        SELECT *
        FROM dbo.BloodDrive
        ORDER BY StartDate DESC, BDID DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

    var drives = await conn.QueryAsync<BloodDriveModel>(dataSql, new
    {
      Offset = PaginationDefaults.Offset(page, pageSize),
      PageSize = pageSize
    });

    return PaginationDefaults.Create(drives.ToList(), page, pageSize, totalCount);
  }

  public async Task<List<BloodDriveModel>> GetOpenBloodDrives()
  {
    const string sql = @"
        SELECT BDID, Location, Title, StartDate, EndDate, Organizer
        FROM dbo.BloodDrive
        WHERE CAST(GETUTCDATE() AS date) <= EndDate
        ORDER BY StartDate;";
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);
    var result = await conn.QueryAsync<BloodDriveModel>(sql);
    return result.ToList();
  }

  public async Task<PagedResult<BloodDriveModel>> GetOpenBloodDrives(int page, int pageSize)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);

    const string countSql = @"
        SELECT COUNT(*)
        FROM dbo.BloodDrive
        WHERE CAST(GETUTCDATE() AS date) <= EndDate;";
    var totalCount = await conn.ExecuteScalarAsync<int>(countSql);

    pageSize = PaginationDefaults.NormalizePageSize(pageSize);
    page = PaginationDefaults.ClampPage(page, pageSize, totalCount);

    const string dataSql = @"
        SELECT BDID, Location, Title, StartDate, EndDate, Organizer
        FROM dbo.BloodDrive
        WHERE CAST(GETUTCDATE() AS date) <= EndDate
        ORDER BY StartDate, BDID
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

    var result = await conn.QueryAsync<BloodDriveModel>(dataSql, new
    {
      Offset = PaginationDefaults.Offset(page, pageSize),
      PageSize = pageSize
    });

    return PaginationDefaults.Create(result.ToList(), page, pageSize, totalCount);
  }
  }
}
