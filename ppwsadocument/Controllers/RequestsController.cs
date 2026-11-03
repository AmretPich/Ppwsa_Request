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
    /// AJAX endpoint: Fetches department, office, and user ID info for a specific requester.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetUserDetails(string requester)
    {
        if (string.IsNullOrWhiteSpace(requester))
        {
            return Json(null);
        }

        var trimmed = requester.Trim();

        // Fetch user details from external SQL Server using raw SQL
        var user = await externalDb.ExternalUsers
            .FromSql($"""
                SELECT TOP 1 *
                FROM [tbl_User]
                WHERE [UName_KH] = {requester}
                   OR LTRIM(RTRIM([UName_KH])) = {trimmed}
                   OR [USER_ID] = {trimmed}
                """)
            .FirstOrDefaultAsync();

        if (user == null)
        {
            return Json(null);
        }

        var userDisplay = !string.IsNullOrWhiteSpace(user.UNameEn)
            ? $"{user.UserId}({user.UNameEn.Trim()})"
            : (user.UserId ?? "");

        return Json(new
        {
            department = user.DepartmentKh,
            office = user.OfficeKh,
            userId = user.UserId,
            uNameEn = user.UNameEn,
            userDisplay = userDisplay
        });
    }

    /// <summary>
    /// AJAX endpoint: Fetches distinct offices within a department.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetOffices(string department)
    {
        var offices = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT DISTINCT [Office_Kh] AS [Value]
                FROM [tbl_User]
                WHERE [Office_Kh] IS NOT NULL 
                  AND [Office_Kh] <> ''
                  AND ({department} IS NULL OR {department} = '' OR [Department_KH] = {department})
                """)
            .ToListAsync();

        var result = offices
            .OrderBy(o => o)
            .Select(o => new SelectListItem { Text = o, Value = o });

        return Json(result);
    }

    /// <summary>
    /// AJAX endpoint: Fetches requesters filtered by department and office.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetRequesters(string department, string office)
    {
        var requesters = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT DISTINCT [UName_KH] AS [Value]
                FROM [tbl_User]
                WHERE [UName_KH] IS NOT NULL 
                  AND [UName_KH] <> ''
                  AND ({department} IS NULL OR {department} = '' OR [Department_KH] = {department})
                  AND ({office} IS NULL OR {office} = '' OR [Office_Kh] = {office})
                """)
            .ToListAsync();

        var result = requesters
            .OrderBy(u => u)
            .Select(u => new SelectListItem { Text = u, Value = u });

        return Json(result);
    }

    /// <summary>
    /// AJAX endpoint: Fetches FA numbers from View_Using based on requester and equipment type.
    /// Used for dynamic dropdown in the request form.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetFaNumbers(string requester, string requestType)
    {
        if (string.IsNullOrEmpty(requester) || string.IsNullOrEmpty(requestType))
        {
            return Json(new List<SelectListItem>());
        }

        // Raw SQL following: SELECT * FROM View_Using WHERE UName_KH = N'...' AND GroupType = '...'
        var items = await externalDb.ViewUsings
            .FromSql($"""
                SELECT *
                FROM [View_Using]
                WHERE [UName_KH] = {requester}
                  AND [GroupType] = {requestType}
                """)
            .ToListAsync();

        var faNumbers = items
            .Where(v => !string.IsNullOrEmpty(v.FA))
            .Select(v => v.FA!)
            .Distinct()
            .OrderBy(fa => fa)
            .Select(fa => new SelectListItem { Text = fa, Value = fa })
            .ToList();

        return Json(faNumbers);
    }

    [HttpGet]
    public async Task<IActionResult> GetUserIds(string requester)
    {
        if (string.IsNullOrWhiteSpace(requester))
        {
            return Json(new List<SelectListItem>());
        }

        var trimmed = requester.Trim();

        var users = await externalDb.Database
            .SqlQuery<UserLookupDto>($"""
                SELECT DISTINCT 
                    [USER_ID] AS [UserId], 
                    [UName_EN] AS [UNameEn]
                FROM [tbl_User]
                WHERE [USER_ID] IS NOT NULL 
                  AND [USER_ID] <> ''
                  AND ([UName_KH] = {requester} 
                       OR LTRIM(RTRIM([UName_KH])) = {trimmed}
                       OR [USER_ID] = {trimmed})
                """)
            .ToListAsync();

        var userIds = users
            .OrderBy(x => x.UserId)
            .Select(x => new SelectListItem
            {
                Value = x.UserId ?? "",
                Text = string.IsNullOrWhiteSpace(x.UNameEn) ? (x.UserId ?? "") : $"{x.UserId}({x.UNameEn.Trim()})"
            });

        return Json(userIds);
    }

    /// <summary>
    /// Displays the default print view for a request.
    /// Includes Khmer date conversion logic.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Print(int id)
    {
        // 1. Fetch request from local SQLite using raw SQL
        var request = await db.Requests
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null)
        {
            return NotFound();
        }

        // Fetch Khmer dates based on request creation date
        var dateToFetch = request.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd");
        var calendarData = await GetKhmerCalendarAsync(dateToFetch);

        ViewBag.KhmerDate = calendarData?.Khmer_Date ?? "";
        ViewBag.KhmerDate1 = calendarData?.Khmer_Date1 ?? "";

        // 2. Fetch device model from external SQL Server View_Using using raw SQL
        var deviceModel = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT TOP 1 [Model] AS [Value]
                FROM [View_Using]
                WHERE [FA] = {request.FaNumber}
                  AND [UName_KH] = {request.Requester}
                  AND [GroupType] = {request.RequestType}
                """)
            .FirstOrDefaultAsync();

        ViewBag.DeviceModel = deviceModel ?? "";

        // 3. Fetch Latin name (UName_EN) from externalDb tbl_User
        var uNameEn = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT TOP 1 [UName_EN] AS [Value]
                FROM [tbl_User]
                WHERE [USER_ID] = {request.UserId} OR [UName_KH] = {request.Requester}
                """)
            .FirstOrDefaultAsync();

        ViewBag.UNameEn = uNameEn ?? "";

        return View(request);
    }

    /// <summary>
    /// Displays the Department-specific print layout.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> RequestDepartment(int id)
    {
        // 1. Fetch request from local SQLite using raw SQL
        var request = await db.Requests
            .FromSql($"SELECT * FROM [Requests] WHERE [Id] = {id}")
            .FirstOrDefaultAsync();

        if (request == null) return NotFound();
        
        var dateToFetch = request.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd");
        var calendarData = await GetKhmerCalendarAsync(dateToFetch);

        ViewBag.KhmerDate = calendarData?.Khmer_Date ?? "";
        ViewBag.KhmerDate1 = calendarData?.Khmer_Date1 ?? "";

        // 2. Fetch device model from external SQL Server View_Using using raw SQL
        var deviceModel = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT TOP 1 [Model] AS [Value]
                FROM [View_Using]
                WHERE [FA] = {request.FaNumber}
                  AND [UName_KH] = {request.Requester}
                  AND [GroupType] = {request.RequestType}
                """)
            .FirstOrDefaultAsync();

        ViewBag.DeviceModel = deviceModel ?? "";

        // 3. Fetch Latin name (UName_EN) from externalDb tbl_User
        var uNameEn = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT TOP 1 [UName_EN] AS [Value]
                FROM [tbl_User]
                WHERE [USER_ID] = {request.UserId} OR [UName_KH] = {request.Requester}
                """)
            .FirstOrDefaultAsync();

        ViewBag.UNameEn = uNameEn ?? "";

        return View(request);
    }

    /// <summary>
    /// Displays the Director & Office print layout.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> RequestDirectorAndOffice(int id)
    {
        // 1. Fetch request from local SQLite using raw SQL
        var request = await db.Requests
            .FromSql($"SELECT * FROM [Requests] WHERE [Id] = {id}")
            .FirstOrDefaultAsync();

        if (request == null) return NotFound();
        
        var dateToFetch = request.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd");
        var calendarData = await GetKhmerCalendarAsync(dateToFetch);

        ViewBag.KhmerDate = calendarData?.Khmer_Date ?? "";
        ViewBag.KhmerDate1 = calendarData?.Khmer_Date1 ?? "";

        // 2. Fetch device model from external SQL Server View_Using using raw SQL
        var deviceModel = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT TOP 1 [Model] AS [Value]
                FROM [View_Using]
                WHERE [FA] = {request.FaNumber}
                  AND [UName_KH] = {request.Requester}
                  AND [GroupType] = {request.RequestType}
                """)
            .FirstOrDefaultAsync();

        ViewBag.DeviceModel = deviceModel ?? "";

        // 3. Fetch Latin name (UName_EN) from externalDb tbl_User
        var uNameEn = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT TOP 1 [UName_EN] AS [Value]
                FROM [tbl_User]
                WHERE [USER_ID] = {request.UserId} OR [UName_KH] = {request.Requester}
                """)
            .FirstOrDefaultAsync();

        ViewBag.UNameEn = uNameEn ?? "";

        return View(request);
    }

    /// <summary>
    /// Displays the full Director, Department & Office print layout.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> RequestDirectorAndDepartmentAndOffice(int id)
    {
        // 1. Fetch request from local SQLite using raw SQL
        var request = await db.Requests
            .FromSql($"SELECT * FROM [Requests] WHERE [Id] = {id}")
            .FirstOrDefaultAsync();

        if (request == null) return NotFound();
        
        var dateToFetch = request.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd");
        var calendarData = await GetKhmerCalendarAsync(dateToFetch);

        ViewBag.KhmerDate = calendarData?.Khmer_Date ?? "";
        ViewBag.KhmerDate1 = calendarData?.Khmer_Date1 ?? "";

        // 2. Fetch device model from external SQL Server View_Using using raw SQL
        var deviceModel = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT TOP 1 [Model] AS [Value]
                FROM [View_Using]
                WHERE [FA] = {request.FaNumber}
                  AND [UName_KH] = {request.Requester}
                  AND [GroupType] = {request.RequestType}
                """)
            .FirstOrDefaultAsync();

        ViewBag.DeviceModel = deviceModel ?? "";

        // 3. Fetch Latin name (UName_EN) from externalDb tbl_User
        var uNameEn = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT TOP 1 [UName_EN] AS [Value]
                FROM [tbl_User]
                WHERE [USER_ID] = {request.UserId} OR [UName_KH] = {request.Requester}
                """)
            .FirstOrDefaultAsync();

        ViewBag.UNameEn = uNameEn ?? "";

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
        var dblConnectionString = "Data Source=DBL;Initial Catalog=ITCDB;Persist Security Info=true; MultipleActiveResultSets=true ; User ID=ITCLOGM; Password=SDD2P35$$DFD##XF12; Max Pool Size = 5000;Pooling = True; TrustServerCertificate=True";
        var dblOptions = new DbContextOptionsBuilder<ExternalDbContext>()
            .UseSqlServer(dblConnectionString)
            .Options;
        await using var dblDb = new ExternalDbContext(dblOptions);

        // Generate FormNumber: GRS + YearMonth + 6-digit sequence from TNumber table
        var tNumber = await dblDb.TNumbers.FirstOrDefaultAsync(t => t.ProductId == "GRS");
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
        else if (string.IsNullOrWhiteSpace(vm.Request.FaNumber))
        {
            ModelState.AddModelError("Request.FaNumber", "សូមជ្រើសរើសលេខ FA");
        }

        if (string.IsNullOrWhiteSpace(vm.Request.Product_Name))
        {
            ModelState.AddModelError("Request.Product_Name", "សូមជ្រើសរើសកម្មវត្ថុ");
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
        dblDb.TLogs.Add(tLog);

        // Increment the sequence counter in external TNumber table
        await dblDb.Database.ExecuteSqlRawAsync("UPDATE TNumber SET Start_Num = Start_Num + 1 WHERE Product_ID = 'GRS'");
        
        await dblDb.SaveChangesAsync();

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

        // Fetch next sequence number and current YYMM for display from DBL TNumber table
        var nextId = 1;
        try
        {
            await using var dblDb = CreateDblDbContext();
            var tNumber = await dblDb.TNumbers.AsNoTracking().FirstOrDefaultAsync(t => t.ProductId == "GRS");
            nextId = tNumber?.StartNum ?? 1;
        }
        catch
        {
            nextId = 1;
        }
        var datePart = DateTime.Now.ToString("yyMM");
        vm.FormNumberDisplay = $"GRS{datePart}{nextId:D6}";

        // Fetch current Khmer calendar dates from DBL
        var datenow = DateTime.Today.ToString("yyyy-MM-dd");
        var calendarData = await GetKhmerCalendarAsync(datenow);
        
        vm.KhmerDate = calendarData?.Khmer_Date ?? "";
        vm.KhmerDate1 = calendarData?.Khmer_Date1 ?? "";

        // Populate dropdown lists from external user database
        var departments = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT DISTINCT [Department_KH] AS [Value]
                FROM [tbl_User]
                WHERE [Department_KH] IS NOT NULL AND [Department_KH] <> ''
                """)
            .ToListAsync();
        departments = departments.OrderBy(d => d).ToList();
        vm.Departments = departments.Select(d => new SelectListItem { Text = d, Value = d }).ToList();

        var offices = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT DISTINCT [Office_Kh] AS [Value]
                FROM [tbl_User]
                WHERE [Office_Kh] IS NOT NULL AND [Office_Kh] <> ''
                """)
            .ToListAsync();
        offices = offices.OrderBy(o => o).ToList();
        vm.Offices = offices.Select(o => new SelectListItem { Text = o, Value = o }).ToList();

        var requesters = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT DISTINCT [UName_KH] AS [Value]
                FROM [tbl_User]
                WHERE [UName_KH] IS NOT NULL AND [UName_KH] <> ''
                """)
            .ToListAsync();
        requesters = requesters.OrderBy(u => u).ToList();
        vm.Requesters = requesters.Select(u => new SelectListItem { Text = u, Value = u }).ToList();

        // Dynamic request types from View_Using
        var groupTypes = await externalDb.Database
            .SqlQuery<string>($"""
                SELECT DISTINCT [GroupType] AS [Value]
                FROM [View_Using]
                WHERE [GroupType] IS NOT NULL AND [GroupType] <> ''
                """)
            .ToListAsync();

        groupTypes = groupTypes
            .Where(g => !string.IsNullOrWhiteSpace(g))
            .OrderBy(g => g)
            .ToList();

        vm.RequestTypes = groupTypes
            .Select(g => new SelectListItem { Text = g, Value = g })
            .ToList();

        if (!vm.RequestTypes.Any(r => r.Value == "ផ្សេងៗ"))
        {
            vm.RequestTypes.Add(new SelectListItem { Text = "ផ្សេងៗ", Value = "ផ្សេងៗ" });
        }

        vm.Product_Name = new List<SelectListItem>
        {
            new() { Text = "ស្នើសុំសិទ្ធិប្រើប្រាស់ប្រព័ន្ធ", Value = "ស្នើសុំសិទ្ធិប្រើប្រាស់ប្រព័ន្ធ" },
            new() { Text = "ស្នើសុំត្រួតពិនិត្យសម្ភារបរិក្ខារ", Value = "ស្នើសុំត្រួតពិនិត្យសម្ភារបរិក្ខារ" },
            new() { Text = "ស្នើសុំសម្ភារបរិក្ខារ", Value = "ស្នើសុំសម្ភារបរិក្ខារ" },
            new() { Text = "ស្នើសុំកែប្រែប្រព័ន្ធ", Value = "ស្នើសុំកែប្រែប្រព័ន្ធ" },
        };

        return vm;
    }

    private async Task<KhmerCalendarDto?> GetKhmerCalendarAsync(string dateToFetch)
    {
        try
        {
            await using var dblDb = CreateDblDbContext();
            return await dblDb.Database
                .SqlQuery<KhmerCalendarDto>($"""
                    SELECT
                        N'ថ្ងៃ' + REPLICATE(NCHAR(160), 19) + N'ខែ' + REPLICATE(NCHAR(160), 16) + N'ឆ្នាំ​' + [Year_name] + N' ' + [Kh_Sak] + N' ព.ស ' + [Kh_year] AS [Khmer_Date],
                        N'រាជធានីភ្នំពេញ' + NCHAR(160) + N'ថ្ងៃទី​' + REPLICATE(NCHAR(160), 8) + N'ខែ' + REPLICATE(NCHAR(160), 8) + N'ឆ្នាំ' + [Year_No] AS [Khmer_Date1]
                    FROM [ITCDB].[dbo].[Khmer_Calendar]
                    WHERE [Curr_Date] = {dateToFetch}
                    """)
                .FirstOrDefaultAsync();
        }
        catch
        {
            return null;
        }
    }

    private static ExternalDbContext CreateDblDbContext()
    {
        var dblConnectionString = "Data Source=DBL;Initial Catalog=ITCDB;Persist Security Info=true; MultipleActiveResultSets=true ; User ID=ITCLOGM; Password=SDD2P35$$DFD##XF12; Max Pool Size = 5000;Pooling = True; TrustServerCertificate=True";
        var options = new DbContextOptionsBuilder<ExternalDbContext>()
            .UseSqlServer(dblConnectionString)
            .Options;
        return new ExternalDbContext(options);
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

/// <summary>
/// Data transfer object for user ID and English name lookup.
/// </summary>
public class UserLookupDto
{
    public string? UserId { get; set; }
    public string? UNameEn { get; set; }
}
