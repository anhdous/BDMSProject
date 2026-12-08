using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
namespace Infrastructure.Services;

using ApplicationCore.Interfaces.Repositories;
using ApplicationCore.Interfaces.Services;
using ApplicationCore.Models;
using Dapper;

public class DonorService : IDonorService
{
  private readonly IDonorRepository _donorRepository;
  private readonly IConfiguration _cfg;
  public DonorService(IDonorRepository donorRepository, IConfiguration cfg)
  {
    _donorRepository = donorRepository;
    _cfg = cfg;
  }
  public async Task<PagedResult<DonorModel>> GetDonors(string? search, string? bloodType, int page, int pageSize)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);

    var filters = new
    {
      Search = string.IsNullOrEmpty(search) ? null : search,
      BloodType = string.IsNullOrEmpty(bloodType) ? null : bloodType
    };

    const string countSql = @"
        SELECT COUNT(DISTINCT d.DonorID)
        FROM dbo.Donor d
        LEFT JOIN dbo.Donation do ON d.DonorID = do.DonorID
        WHERE (@Search IS NULL OR d.FullName LIKE '%' + @Search + '%')
          AND (@BloodType IS NULL OR (LTRIM(RTRIM(d.BloodType))+ d.RhFactor) = @BloodType);";

    var totalCount = await conn.ExecuteScalarAsync<int>(countSql, filters);

    pageSize = PaginationDefaults.NormalizePageSize(pageSize);
    page = PaginationDefaults.ClampPage(page, pageSize, totalCount);

    var sql = @"
        SELECT 
            d.DonorID,
            d.FullName,
            d.BloodType,
            d.RhFactor,
            d.Phone,
            d.Email,
            MAX(do.DonationDate) AS LastDonationDate
        FROM dbo.Donor d
        LEFT JOIN dbo.Donation do ON d.DonorID = do.DonorID
        WHERE (@Search IS NULL OR d.FullName LIKE '%' + @Search + '%')
          AND (@BloodType IS NULL OR (LTRIM(RTRIM(d.BloodType))+ d.RhFactor) = @BloodType)
        GROUP BY 
            d.DonorID, d.FullName, d.BloodType, d.RhFactor,
            d.Phone, d.Email
        ORDER BY d.FullName, d.DonorID
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
    ";

    var donors = await conn.QueryAsync<DonorModel>(sql, new
    {
      filters.Search,
      filters.BloodType,
      Offset = PaginationDefaults.Offset(page, pageSize),
      PageSize = pageSize
    });

    return PaginationDefaults.Create(donors.ToList(), page, pageSize, totalCount);
  }

  public async Task<DonorModel> GetDonorById(int id)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);

    return await conn.QueryFirstOrDefaultAsync<DonorModel>(
        "SELECT * FROM Donor WHERE DonorID = @Id",
        new { Id = id });
  }
  public async Task<List<MedicalHistoryListModel>> GetMedicalHistory(int Id)
  {
    var historylist = await _donorRepository.GetMedicalHistory(Id);
    return historylist;
  }
  public async Task<int> AddAppointment(ScheduleAppointmentModel m)
  {
    var res = await _donorRepository.AddAppointment(m);
    return res;
  }
  // public async Task<List<DonationHistoryListModel>> GetDonationHistory(int Id)
  // {
  //   var historylist = await _donorRepository.GetDonationHistory(Id);
  //   return historylist;
  // }
  public async Task<PagedResult<DonationHistoryListModel>> GetDonationHistory(int Id, int page, int pageSize)
  {
    return await _donorRepository.GetDonationHistory(Id, page, pageSize);
  }
  public async Task UpdateMedicalHistory(MedicalHistoryListModel model)
  {
    await _donorRepository.UpdateMedicalHistory(model);
  }
  // public async Task<List<AppointmentListModel>> GetAppointmentsForDonor(int donorId)
  // {
  //   var appointments = await _donorRepository.GetAppointmentsForDonor(donorId);
  //   return appointments;
  // }
  public async Task<PagedResult<AppointmentListModel>> GetAppointmentsForDonor(int donorId, int page, int pageSize)
  {
    return await _donorRepository.GetAppointmentsForDonor(donorId, page, pageSize);
  }

  public async Task<AppointmentListModel> GetAppointmentsById(int Id)
  {
    var a = await _donorRepository.GetAppointmentsById(Id);
    return a;
  }
  public async Task UpdateAppointment(ScheduleAppointmentModel model)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);
    const string sql = @"
      UPDATE dbo.Appointment
      SET Location = @Location,
          DateTime = @DateTime,
          BDID = @BDID
      WHERE AppointmentID= @AppointmentID;";
    var parameters = new
    {
      Location = model.Location,
      DateTime = model.Date.Value.ToDateTime(model.Time.Value),
      BDID = model.BDID,
      AppointmentID = model.AppointmentID
    };
    await conn.ExecuteAsync(sql, parameters);
  }
  public async Task DeleteAppointment(int Id)
  {
    var cs = _cfg.GetConnectionString("Default");
    using var conn = new SqlConnection(cs);
    const string sql = @"
      DELETE FROM dbo.Appointment
      WHERE AppointmentID= @AppointmentID;";
    var parameters = new
    {
      AppointmentID = Id
    };
    await conn.ExecuteAsync(sql, parameters);
  }

}
