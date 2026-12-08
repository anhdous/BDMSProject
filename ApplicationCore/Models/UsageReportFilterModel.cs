using System.ComponentModel.DataAnnotations;
namespace ApplicationCore.Models;

public class UsageReportFilterModel
{
  [Required(ErrorMessage = "Start Date is required.")]
  public DateTime? StartDate { get; set; }

  [Required(ErrorMessage = "End Date is required.")]
  public DateTime? EndDate { get; set; }
  public string? ComponentType { get; set; }
  public string? BloodType { get; set; }
  public string? RhFactor { get; set; }  
  public PagedResult<UsageReportDetailModel>? Results { get; set; }
  public bool HasSearched { get; set; }
}