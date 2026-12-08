namespace ApplicationCore.Interfaces.Repositories;
using ApplicationCore.Models;
public interface IBloodDriveRepository
{
   // get a page of blood drives from database
   Task<PagedResult<BloodDriveModel>> GetAllBloodDrives(int page, int pageSize);
   Task<List<BloodDriveModel>> GetOpenBloodDrives();
   Task<PagedResult<BloodDriveModel>> GetOpenBloodDrives(int page, int pageSize);
 }
