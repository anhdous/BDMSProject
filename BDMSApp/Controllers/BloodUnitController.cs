using ApplicationCore.Interfaces.Services;
using ApplicationCore.Models;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using ApplicationCore.Utilities;
namespace BDMSApp.Controllers;


public class BloodUnitController : Controller
{
  private readonly IBloodUnitService _bloodUnitService;

  public BloodUnitController(IBloodUnitService bloodUnitService)
  {
    _bloodUnitService = bloodUnitService;

  }
  [HttpGet]
  [Authorize(Roles = "Hospital Staff, Admin")]
  public async Task<IActionResult> Inventory(
      BloodInventoryFilterModel model,
      int page = 1,
      int pageSize = PaginationDefaults.DefaultPageSize,
      bool searched = false)
  {
    if (!searched)
    {
      return View(new BloodInventoryFilterModel());
    }

    model.Results = await _bloodUnitService.GetInventory(
        model.ComponentType,
        model.BloodType,
        model.RhFactor,
        model.Status,
        page,
        pageSize);
    model.HasSearched = true;
    return View(model);
  }

  [HttpPost]
  [Authorize(Roles = "Hospital Staff, Admin")]
  public IActionResult Inventory(
      BloodInventoryFilterModel model,
      int page = 1,
      int pageSize = PaginationDefaults.DefaultPageSize)
  {
      return RedirectToAction(nameof(Inventory), new
      {
          model.ComponentType,
          model.BloodType,
          model.RhFactor,
          model.Status,
          searched = true,
          page,
          pageSize
      });
  }

  [HttpGet]
  [Authorize(Roles = "Admin")]
  public async Task<IActionResult> UsageReport( UsageReportFilterModel model, int page = 1,
      int pageSize = PaginationDefaults.DefaultPageSize, bool searched = false)
  {
      if (!searched)
      {
          model.StartDate ??= DateTimeHelper.GetCentralTime().AddYears(-1);
          model.EndDate ??= DateTimeHelper.GetCentralTime();
          ModelState.Clear();
          return View(model);
      }

      if (!ModelState.IsValid)
      {
          model.HasSearched = true;
          return View(model);
      }

      if (model.StartDate > model.EndDate)
      {
          ModelState.AddModelError( nameof(model.StartDate), "Start Date cannot be later than End Date.");
          model.HasSearched = true;
          return View(model);
      }

      if (model.EndDate.Value.Date > DateTimeHelper.GetCentralTime())
      {
          ModelState.AddModelError(nameof(model.EndDate), "End Date cannot be in the future.");
          model.HasSearched = true;
          return View(model);
      }

      model.Results = await _bloodUnitService.GetUsageReport(
          model.StartDate.Value,
          model.EndDate.Value,
          model.ComponentType,
          model.BloodType,
          model.RhFactor,
          page,
          pageSize);

      model.HasSearched = true;

      return View(model);
  }

  [HttpPost]
  [Authorize(Roles = "Admin")]
  public IActionResult UsageReport(UsageReportFilterModel model, int page = 1,
      int pageSize = PaginationDefaults.DefaultPageSize)
  {
      return RedirectToAction(nameof(UsageReport), new
      {
          model.StartDate,
          model.EndDate,
          model.ComponentType,
          model.BloodType,
          model.RhFactor,
          searched = true,
          page,
          pageSize
      });
  }

  [Authorize(Roles = "Hospital Staff")]
  [HttpGet]
  public IActionResult RequestUnits()
  {
    return View();
  }
  [Authorize(Roles = "Hospital Staff")]
  [HttpPost]
  public async Task<IActionResult> CreateRequest(BloodRequestModel model)
  {
    if (model.Quantity <= 0)
    {
      ModelState.AddModelError("Quantity", "Quantity must be greater than 0.");
    }
    // 1. Validate form
    if (!ModelState.IsValid)
    {
      return View("RequestUnits", model);
    }

    // 2. Get HospitalID from logged-in user (claims)
    var hospitalClaim = User.FindFirst("HospitalID");

    if (hospitalClaim == null)
    {
      ModelState.AddModelError("", "Unable to determine hospital.");
      return View("RequestUnits", model);
    }

    int hospitalId = int.Parse(hospitalClaim.Value);

    // 3. Set system-generated fields
    model.HospitalID = hospitalId;
    model.RequestDate = DateTimeHelper.GetCentralTime();
    model.Status = "Pending";

    try
    {
      // 4. Save to DB
      await _bloodUnitService.AddRequest(model);

      TempData["Success"] = "Blood request submitted successfully.";
      return RedirectToAction("MyRequests");
    }
    catch (Exception ex)
    {
      // 5. Handle errors safely
      ModelState.AddModelError("", "Error submitting request. Please try again.");
      return View("RequestUnits", model);
    }
  }
  [HttpGet]
  [Authorize(Roles = "Hospital Staff")]
  public async Task<IActionResult> MyRequests(int page = 1, int pageSize = PaginationDefaults.DefaultPageSize)
  {
    var hospitalId = int.Parse(User.FindFirst("HospitalID").Value);

    var data = await _bloodUnitService.GetRequestsByHospital(hospitalId, page, pageSize);

    return View(data);
  }

  [HttpGet]
  [Authorize(Roles = "Admin")]
  public async Task<IActionResult> ViewRequests(int page = 1, int pageSize = PaginationDefaults.DefaultPageSize)
  {
    var requests = await _bloodUnitService.GetPendingRequests(page, pageSize);
    return View(requests);
  }

  [HttpGet]
  [Authorize(Roles = "Admin")]
  public async Task<IActionResult> Distribute(int id)
  {
    var request = await _bloodUnitService.GetRequestById(id);

    if (request == null) return NotFound();

    var availableUnits = await _bloodUnitService.GetAvailableUnits(
        request.BloodType,
        request.RhFactor,
        request.ComponentType
    );

    // Count already assigned
    var assignedCount = await _bloodUnitService.CountAssignedUnits(id);

    var model = new DistributeViewModel
    {
      Request = request,
      AvailableUnits = availableUnits,
      AssignedCount = assignedCount,
      Remaining = request.Quantity - assignedCount
    };

    return View(model);
  }

  [HttpPost]
  [Authorize(Roles = "Admin")]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Distribute(
      DistributeViewModel model,
      List<int>? selectedUnits,
      CancellationToken cancellationToken)
  {
    if (model?.Request is null || model.Request.RequestID <= 0)
    {
      TempData["Error"] = "Invalid distribution request.";
      return RedirectToAction("ViewRequests");
    }

    var requestId = model.Request.RequestID;

    var result = await _bloodUnitService.AssignUnitsToRequest(
        requestId,
        selectedUnits ?? new List<int>(),
        cancellationToken);

    if (!result.Succeeded)
    {
      TempData["Error"] = result.Error ?? "Distribution failed. Please try again.";
      // PRG: TempData survives the redirect; ModelState would not.
      return RedirectToAction("Distribute", new { id = requestId });
    }

    TempData["Success"] =
        $"{result.UnitsAssigned} unit(s) distributed. Request status: {result.RequestStatus}.";

    return RedirectToAction("ViewRequests");
  }




}