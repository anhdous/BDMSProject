namespace ApplicationCore.Interfaces.Services;
using ApplicationCore.Models;

public interface IBloodDriveService 
{
  Task<PagedResult<BloodDriveModel>> GetAllBloodDrives(int page, int pageSize);
  Task<List<BloodDriveModel>> GetOpenBloodDrives();
  Task<PagedResult<BloodDriveModel>> GetOpenBloodDrives(int page, int pageSize);
  Task<int> AddBloodDrive(BloodDriveModel model);
  Task<BloodDriveModel> GetBloodDriveById(int Id);
  Task UpdateBloodDrive(BloodDriveModel model);
  Task DeleteBloodDrive(int Id);
}
