namespace ApplicationCore.Interfaces.Repositories;
using System.Collections.Generic;
using ApplicationCore.Models;
public interface IDonorRepository
{
  Task<List<MedicalHistoryListModel>> GetMedicalHistory(int Id);
   Task<int> AddAppointment(ScheduleAppointmentModel m);
   Task<PagedResult<DonationHistoryListModel>> GetDonationHistory(int Id, int page, int pageSize);
   Task UpdateMedicalHistory(MedicalHistoryListModel model);
   Task<PagedResult<AppointmentListModel>> GetAppointmentsForDonor(int donorId, int page, int pageSize);
   Task<AppointmentListModel> GetAppointmentsById(int Id);

 }
