namespace ApplicationCore.Interfaces.Services;
using ApplicationCore.Models;

public interface IDonorService 
{
  Task<PagedResult<DonorModel>> GetDonors(string? search, string? bloodType, int page, int pageSize);
 Task<DonorModel> GetDonorById(int id);
  Task<List<MedicalHistoryListModel>> GetMedicalHistory(int Id);
  Task<int> AddAppointment(ScheduleAppointmentModel m);
  // Task<List<DonationHistoryListModel>> GetDonationHistory(int Id);
  Task<PagedResult<DonationHistoryListModel>> GetDonationHistory(int Id, int page, int pageSize);
  Task UpdateMedicalHistory(MedicalHistoryListModel model);
  // Task<List<AppointmentListModel>> GetAppointmentsForDonor(int donorId);
  Task<PagedResult<AppointmentListModel>> GetAppointmentsForDonor(int donorId, int page, int pageSize);
  Task<AppointmentListModel> GetAppointmentsById(int Id);
  Task UpdateAppointment(ScheduleAppointmentModel model);
  Task DeleteAppointment(int Id);
}
