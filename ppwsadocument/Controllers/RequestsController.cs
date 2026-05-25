using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ppwsadocument.Data;
using ppwsadocument.Models;

namespace ppwsadocument.Controllers;

/// <summary>
/// Controller for managing document requests and print views.
/// Handles both local database operations and interactions with external systems.
/// </summary>
public class RequestsController(ApplicationDbContext db, ExternalDbContext externalDb) : Controller
{
    /// <summary>
    /// Displays the request creation form.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = await BuildCreateViewModelAsync();
        return View(vm);
    }

    /// <summary>
    /// AJAX endpoint: Fetches department and office for a specific requester.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetUserDetails(string requester)
    {
        if (string.IsNullOrEmpty(requester))
        {
            return Json(null);
        }

        var user = await externalDb.ExternalUsers
            .Where(u => u.UNameKh == requester)
            .FirstOrDefaultAsync();

        if (user == null)
        {
            return Json(null);
        }

        return Json(new { department = user.DepartmentKh, office = user.OfficeKh });
    }

    /// <summary>
    /// AJAX endpoint: Fetches distinct offices within a department.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetOffices(string department)
    {
        var query = externalDb.ExternalUsers.AsQueryable();
        if (!string.IsNullOrEmpty(department))
        {
            query = query.Where(u => u.DepartmentKh == department);
        }

        var offices = await query
            .Where(u => !string.IsNullOrEmpty(u.OfficeKh))
            .Select(u => u.OfficeKh)
            .Distinct()
            .OrderBy(o => o)
            .Select(o => new SelectListItem { Text = o, Value = o })
            .ToListAsync();

        return Json(offices);
    }

    /// <summary>
    /// AJAX endpoint: Fetches requesters filtered by department and office.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetRequesters(string department, string office)
    {
        var query = externalDb.ExternalUsers.AsQueryable();
        if (!string.IsNullOrEmpty(department))
        {
            query = query.Where(u => u.DepartmentKh == department);
        }
        if (!string.IsNullOrEmpty(office))
        {
            query = query.Where(u => u.OfficeKh == office);
        }

        var requesters = await query
            .Where(u => !string.IsNullOrEmpty(u.UNameKh))
            .Select(u => u.UNameKh)
            .Distinct()
            .OrderBy(u => u)
            .Select(u => new SelectListItem { Text = u, Value = u })
            .ToListAsync();

        return Json(requesters);
    }

    /// <summary>
    /// AJAX endpoint: Fetches FA numbers from View_Using based on requester and equipment type.
    /// Used for dynamic dropdown in the request form.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetFaNumbers(string requester, string requestType)
    {
        var query = externalDb.ViewUsings.AsQueryable();

        if (!string.IsNullOrEmpty(requester))
        {
            query = query.Where(v => v.UName_KH == requester);
        }

        if (!string.IsNullOrEmpty(requestType))
        {
            query = query.Where(v => v.GroupType == requestType);
        }

        var faNumbers = await query
            .Select(v => v.FA)
            .Distinct()
            .OrderBy(fa => fa)
            .Select(fa => new SelectListItem { Text = fa, Value = fa })
            .ToListAsync();

        return Json(faNumbers);
    }

    [HttpGet]
    public async Task<IActionResult> GetUserIds(string requester)
    {
        var query = externalDb.ExternalUsers.AsQueryable();

        if (!string.IsNullOrEmpty(requester))
        {
            query = query.Where(u => u.UNameKh == requester);
        }

        var userIds = await query
            .Where(u => !string.IsNullOrEmpty(u.UserId))
            .Select(u => new { u.UserId, u.UNameEn })
            .Distinct()
            .OrderBy(x => x.UserId)
            .Select(x => new SelectListItem
            {
                Value = x.UserId!,
                Text = string.IsNullOrEmpty(x.UNameEn) ? x.UserId! : $"{x.UserId} ({x.UNameEn})"
            })
            .ToListAsync();

        return Json(userIds);
    }

    /// <summary>
    /// Displays the default print view for a request.
    /// Includes Khmer date conversion logic.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Print(int id)
    {
        var request = await db.Requests.FirstOrDefaultAsync(r => r.Id == id);
        if (request == null)
        {
            return NotFound();
        }

        // Fetch Khmer dates based on request creation date
        var dateToFetch = request.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd");
        var calendarData = await externalDb.Database
            .SqlQuery<KhmerCalendarDto>($"SELECT [Khmer_Date], [Khmer_Date1] FROM [ITCDB].[dbo].[Khmer_Calendar] WHERE [Curr_Date] = {dateToFetch}")
            .FirstOrDefaultAsync();

        ViewBag.KhmerDate = calendarData?.Khmer_Date ?? "";
        ViewBag.KhmerDate1 = calendarData?.Khmer_Date1 ?? "";
        ViewBag.DeviceModel = await externalDb.ViewUsings
            .Where(v => v.FA == request.FaNumber && v.UName_KH == request.Requester && v.GroupType == request.RequestType)
            .Select(v => v.Model)
            .FirstOrDefaultAsync() ?? "";

        return View(request);
    }

    /// <summary>
    /// Displays the Department-specific print layout.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> RequestDepartment(int id)
    {
        var request = await db.Requests.FirstOrDefaultAsync(r => r.Id == id);
        if (request == null) return NotFound();
        
        var dateToFetch = request.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd");
        var calendarData = await externalDb.Database
            .SqlQuery<KhmerCalendarDto>($"SELECT [Khmer_Date], [Khmer_Date1] FROM [ITCDB].[dbo].[Khmer_Calendar] WHERE [Curr_Date] = {dateToFetch}")
            .FirstOrDefaultAsync();

        ViewBag.KhmerDate = calendarData?.Khmer_Date ?? "";
        ViewBag.KhmerDate1 = calendarData?.Khmer_Date1 ?? "";
        ViewBag.DeviceModel = await externalDb.ViewUsings
            .Where(v => v.FA == request.FaNumber && v.UName_KH == request.Requester && v.GroupType == request.RequestType)
            .Select(v => v.Model)
            .FirstOrDefaultAsync() ?? "";
        return View(request);
    }

    /// <summary>
    /// Displays the Director & Office print layout.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> RequestDirectorAndOffice(int id)
    {
        var request = await db.Requests.FirstOrDefaultAsync(r => r.Id == id);
        if (request == null) return NotFound();
        
        var dateToFetch = request.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd");
        var calendarData = await externalDb.Database
            .SqlQuery<KhmerCalendarDto>($"SELECT [Khmer_Date], [Khmer_Date1] FROM [ITCDB].[dbo].[Khmer_Calendar] WHERE [Curr_Date] = {dateToFetch}")
            .FirstOrDefaultAsync();

        ViewBag.KhmerDate = calendarData?.Khmer_Date ?? "";
        ViewBag.KhmerDate1 = calendarData?.Khmer_Date1 ?? "";
        ViewBag.DeviceModel = await externalDb.ViewUsings
            .Where(v => v.FA == request.FaNumber && v.UName_KH == request.Requester && v.GroupType == request.RequestType)
            .Select(v => v.Model)
            .FirstOrDefaultAsync() ?? "";
        return View(request);
    }

    /// <summary>
    /// Displays the full Director, Department & Office print layout.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> RequestDirectorAndDepartmentAndOffice(int id)
    {
        var request = await db.Requests.FirstOrDefaultAsync(r => r.Id == id);
        if (request == null) return NotFound();
        
        var dateToFetch = request.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd");
        var calendarData = await externalDb.Database
            .SqlQuery<KhmerCalendarDto>($"SELECT [Khmer_Date], [Khmer_Date1] FROM [ITCDB].[dbo].[Khmer_Calendar] WHERE [Curr_Date] = {dateToFetch}")
            .FirstOrDefaultAsync();

        ViewBag.KhmerDate = calendarData?.Khmer_Date ?? "";
        ViewBag.KhmerDate1 = calendarData?.Khmer_Date1 ?? "";
        ViewBag.DeviceModel = await externalDb.ViewUsings
            .Where(v => v.FA == request.FaNumber && v.UName_KH == request.Requester && v.GroupType == request.RequestType)
            .Select(v => v.Model)
            .FirstOrDefaultAsync() ?? "";
        return View(request);
    }

    /// <summary>
    /// Processes the submission of a new request.
    /// Generates FormNumber format: GRS + YYMM + 000000 sequence.
    /// Saves to local SQLite and logs to external SQL Server.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RequestCreateViewModel vm)
    {
        // Generate FormNumber: GRS + YearMonth + 6-digit sequence from TNumber table
        var tNumber = await externalDb.TNumbers.FirstOrDefaultAsync(t => t.ProductId == "GRS");
        var datePart = DateTime.Now.ToString("yyMM");
        var sequencePart = (tNumber?.StartNum ?? 1).ToString("D6");
        var formNumber = $"GRS{datePart}{sequencePart}";
        vm.Request.FormNumber = formNumber;

        // If RequestType is "ផ្សេងៗ" (Others), FaNumber can be null/empty
        if (vm.Request.RequestType == "ផ្សេងៗ")
        {
            ModelState.Remove("Request.FaNumber");
            vm.Request.FaNumber ??= "";
        }
        // Remark is optional
        ModelState.Remove("Request.Remark");
        vm.Request.Remark ??= "";

        // Re-build VM lists for the view in case validation fails
        var fullVm = await BuildCreateViewModelAsync(vm);

        if (!ModelState.IsValid)
        {
            return View(fullVm);
        }

        // Save to local database
        db.Requests.Add(vm.Request);
        await db.SaveChangesAsync();

        // Insert into external TLog table for auditing/tracking
        var tLog = new ExternalTLog
        {
            LogId = formNumber,
            RequestName = vm.Request.Requester,
            RequestOffice = vm.Request.Office,
            RequestDept = vm.Request.Department,
            StartDate = DateTime.Now,
            Remark = vm.Request.Remark,
            Description = vm.Request.Description,
            SectionCode = "REQUEST",
            DeviceGroup = vm.Request.RequestType,
            RefNo = vm.Request.FaNumber
        };
        externalDb.TLogs.Add(tLog);

        // Increment the sequence counter in external TNumber table
        await externalDb.Database.ExecuteSqlRawAsync("UPDATE TNumber SET Start_Num = Start_Num + 1 WHERE Product_ID = 'GRS'");
        
        await externalDb.SaveChangesAsync();

        TempData["SuccessMessage"] = "Success: Request submitted.";

        // Routing logic based on department/office structure
        if (vm.Request.Department == vm.Request.Office)
        {
            return RedirectToAction(nameof(RequestDepartment), new { id = vm.Request.Id });
        }

        return RedirectToAction(nameof(Print), new { id = vm.Request.Id });
    }

    /// <summary>
    /// Helper method to populate the RequestCreateViewModel with necessary dropdown lists and initial data.
    /// </summary>
    private async Task<RequestCreateViewModel> BuildCreateViewModelAsync(RequestCreateViewModel? existing = null)
    {
        var vm = existing ?? new RequestCreateViewModel();

        // Fetch next sequence number and current YYMM for display
        var tNumber = await externalDb.TNumbers.AsNoTracking().FirstOrDefaultAsync(t => t.ProductId == "GRS");
        var nextId = tNumber?.StartNum ?? 1;
        var datePart = DateTime.Now.ToString("yyMM");
        vm.FormNumberDisplay = $"GRS{datePart}{nextId:D6}";

        // Fetch current Khmer calendar dates
        var datenow = DateTime.Today.ToString("yyyy-MM-dd");
        var calendarData = await externalDb.Database
            .SqlQuery<KhmerCalendarDto>($"SELECT [Khmer_Date], [Khmer_Date1] FROM [ITCDB].[dbo].[Khmer_Calendar] WHERE [Curr_Date] = {datenow}")
            .FirstOrDefaultAsync();
        
        vm.KhmerDate = calendarData?.Khmer_Date ?? "";
        vm.KhmerDate1 = calendarData?.Khmer_Date1 ?? "";

        // Populate dropdown lists from external user database
        var departments = await externalDb.ExternalUsers
            .Where(u => !string.IsNullOrEmpty(u.DepartmentKh))
            .Select(u => u.DepartmentKh)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync();
        vm.Departments = departments.Select(d => new SelectListItem { Text = d, Value = d }).ToList();

        var offices = await externalDb.ExternalUsers
            .Where(u => !string.IsNullOrEmpty(u.OfficeKh))
            .Select(u => u.OfficeKh)
            .Distinct()
            .OrderBy(o => o)
            .ToListAsync();
        vm.Offices = offices.Select(o => new SelectListItem { Text = o, Value = o }).ToList();

        var requesters = await externalDb.ExternalUsers
            .Where(u => !string.IsNullOrEmpty(u.UNameKh))
            .Select(u => u.UNameKh)
            .Distinct()
            .OrderBy(u => u)
            .ToListAsync();
        vm.Requesters = requesters.Select(u => new SelectListItem { Text = u, Value = u }).ToList();

        // Static request types
        vm.RequestTypes = new List<SelectListItem>
        {
            new() { Text = "Computer", Value = "Computer" },
            new() { Text = "Printer", Value = "Printer" },
            new() { Text = "Photo Copier", Value = "Photo Copier" },
            new() { Text = "ផ្សេងៗ", Value = "ផ្សេងៗ" },
        };

        return vm;
    }
}

/// <summary>
/// Data transfer object for Khmer calendar dates.
/// </summary>
public class KhmerCalendarDto
{
    public string Khmer_Date { get; set; } = "";
    public string Khmer_Date1 { get; set; } = "";
}
