using ApplicationCore.Models;

public class DonorDetailsVM
{
    public DonorModel Donor { get; set; }
    public PagedResult<DonationHistoryListModel> Donations { get; set; }
}