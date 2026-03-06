using Catron_Computer_Technology_PROEL4W_FINALS_.Data;
using Catron_Computer_Technology_PROEL4W_FINALS_.Helpers;
using Catron_Computer_Technology_PROEL4W_FINALS_.Models;
using Catron_Computer_Technology_PROEL4W_FINALS_.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Catron_Computer_Technology_PROEL4W_FINALS_.Areas.Staff.Controllers
{
    public class StaffController : Controller
    {
        private readonly ApplicationDbContext _db;
        public StaffController(ApplicationDbContext db) => _db = db;

        // ── Session helpers ───────────────────────────────────────
        private bool IsStaff => HttpContext.Session.GetString("StaffId") != null;
        private int? StaffId => int.TryParse(HttpContext.Session.GetString("StaffId"), out var i) ? i : null;
        private StaffRole? MyRole => Enum.TryParse<StaffRole>(HttpContext.Session.GetString("StaffRole"), out var r) ? r : null;
        private string MyName => HttpContext.Session.GetString("StaffName") ?? "Staff";

        private IActionResult Guard() => RedirectToAction("Login");
        private IActionResult Forbidden() => RedirectToAction("Dashboard");

        private bool HasRole(params StaffRole[] roles) =>
            MyRole.HasValue && roles.Contains(MyRole.Value);

        private bool IsSuperAdmin => MyRole == StaffRole.SuperAdmin;
        private bool IsHR => MyRole == StaffRole.SuperAdmin || MyRole == StaffRole.HRManager;

        // ══════════════════════════════════════════════════════════
        //  LOGIN
        // ══════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult Login()
        {
            // Already logged in → show clock-in on same Login.cshtml
            if (IsStaff) return RedirectToAction("TimeIn");
            return View(new StaffLoginViewModel());
        }

        [HttpPost]
        public IActionResult Login(StaffLoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var account = _db.StaffAccounts
                .FirstOrDefault(s => s.Username == model.Username && s.IsActive);

            if (account == null || !BCrypt.Net.BCrypt.Verify(model.Password, account.PasswordHash))
            {
                ModelState.AddModelError("", "Invalid username or password.");
                return View(model);
            }

            // FIX: use SetString so GetString("StaffId") works correctly
            HttpContext.Session.SetString("StaffId", account.Id.ToString());
            HttpContext.Session.SetString("StaffUsername", account.Username);
            HttpContext.Session.SetString("StaffRole", account.Role.ToString());
            HttpContext.Session.SetString("StaffName", account.FullName ?? account.Username);

            // After login → show Time-In form (still on Login.cshtml)
            return RedirectToAction("TimeIn");
        }

        // ══════════════════════════════════════════════════════════
        //  TIME-IN  (shown right after login, reuses Login.cshtml)
        // ══════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult TimeIn()
        {
            if (!IsStaff) return Guard();

            var now = DateTime.Now.TimeOfDay;
            var vm = new DtrTimeInViewModel
            {
                StaffAccountId = StaffId!.Value,
                StaffName = MyName,
                Role = MyRole!.Value,
                WorkDate = DateTime.Today,
                TimeIn = DateTime.Now.ToString("HH:mm"),
                Shift = now switch
                {
                    var t when t >= new TimeSpan(6, 0, 0) && t < new TimeSpan(12, 0, 0) => ShiftType.Morning,
                    var t when t >= new TimeSpan(12, 0, 0) && t < new TimeSpan(17, 0, 0) => ShiftType.Afternoon,
                    var t when t >= new TimeSpan(17, 0, 0) && t < new TimeSpan(22, 0, 0) => ShiftType.Evening,
                    _ => ShiftType.Overtime
                }
            };

            // ★ Returns Login.cshtml but with DtrTimeInViewModel
            //   The view detects the model type and shows the clock-in form
            return View("Login", vm);
        }

        [HttpPost]
        public async Task<IActionResult> TimeIn(DtrTimeInViewModel model)
        {
            if (!IsStaff) return Guard();
            if (!ModelState.IsValid) return View("Login", model);

            var timeIn = TimeSpan.TryParse(model.TimeIn, out var ti) ? ti : DateTime.Now.TimeOfDay;
            bool isLate = model.Shift == ShiftType.Morning && timeIn > new TimeSpan(8, 15, 0);

            // Check if a DTR entry already exists for today
            var existing = await _db.StaffDtrEntries
                .FirstOrDefaultAsync(d => d.StaffAccountId == model.StaffAccountId
                                       && d.WorkDate == DateTime.Today
                                       && d.Shift == model.Shift);

            if (existing != null)
            {
                // Already clocked in for this shift today — update time-in
                SetTimeIn(existing, model.Shift, timeIn);
                existing.IsLate = isLate;
                existing.RecordedAt = DateTime.UtcNow;
            }
            else
            {
                var entry = new StaffDtrEntry
                {
                    StaffAccountId = model.StaffAccountId,
                    WorkDate = DateTime.Today,
                    Shift = model.Shift,
                    IsLate = isLate,
                    RecordedAt = DateTime.UtcNow
                };
                SetTimeIn(entry, model.Shift, timeIn);
                _db.StaffDtrEntries.Add(entry);
            }

            await _db.SaveChangesAsync();

            TempData["DtrSuccess"] = $"✅ Time In recorded: {model.Shift} at {DateTime.Today.Add(timeIn):hh:mm tt}";

            // Go to the role-based dashboard
            return RedirectToAction("Dashboard");
        }

        // ══════════════════════════════════════════════════════════
        //  TIME-OUT  (shown when staff clicks Logout)
        // ══════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> TimeOut()
        {
            if (!IsStaff) return Guard();

            // Find today's open entry (no time-out yet) for this staff
            var entry = await _db.StaffDtrEntries
                .Where(d => d.StaffAccountId == StaffId!.Value && d.WorkDate == DateTime.Today)
                .OrderByDescending(d => d.RecordedAt)
                .FirstOrDefaultAsync();

            // If no entry or already clocked out, just logout directly
            if (entry == null || AlreadyClockedOut(entry))
                return RedirectToAction("ConfirmLogout");

            var vm = new DtrTimeOutViewModel
            {
                StaffAccountId = StaffId!.Value,
                StaffName = MyName,
                Role = MyRole!.Value,
                DtrEntryId = entry.Id,
                Shift = entry.Shift,
                WorkDate = entry.WorkDate,
                TimeInDisplay = GetTimeInDisplay(entry),
                TimeOut = DateTime.Now.ToString("HH:mm")
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> TimeOut(DtrTimeOutViewModel model)
        {
            if (!IsStaff) return Guard();
            if (!ModelState.IsValid) return View(model);

            var entry = await _db.StaffDtrEntries.FindAsync(model.DtrEntryId);
            if (entry != null)
            {
                var timeOut = TimeSpan.TryParse(model.TimeOut, out var to) ? to : DateTime.Now.TimeOfDay;
                SetTimeOut(entry, entry.Shift, timeOut);

                // Recalculate stored total hours
                entry.HoursWorked = entry.MorningHours + entry.AfternoonHours
                                  + entry.EveningHours + entry.OvertimeHours;
                entry.RecordedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();

                TempData["DtrSuccess"] = $"✅ Time Out recorded: {entry.Shift} at {DateTime.Today.Add(timeOut):hh:mm tt}";
            }

            return RedirectToAction("ConfirmLogout");
        }

        // Skip time-out (staff can choose to skip)
        public IActionResult SkipTimeOut() => RedirectToAction("ConfirmLogout");

        // ══════════════════════════════════════════════════════════
        //  LOGOUT
        // ══════════════════════════════════════════════════════════

        // Clicking "Logout" now goes to TimeOut first
        public IActionResult Logout() => RedirectToAction("TimeOut");

        // Actual session clear happens here after time-out is done
        public IActionResult ConfirmLogout()
        {
            foreach (var key in new[] { "StaffId", "StaffUsername", "StaffRole", "StaffName" })
                HttpContext.Session.Remove(key);
            return RedirectToAction("Login");
        }

        // ══════════════════════════════════════════════════════════
        //  REGISTER
        // ══════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult Register(int? jobApplicationId)
        {
            var vm = new StaffRegisterViewModel();
            if (jobApplicationId.HasValue)
            {
                var app = _db.JobApplications.Find(jobApplicationId.Value);
                if (app != null)
                {
                    vm.FullName = app.FullName;
                    vm.Email = app.Email;
                    vm.AppliedPosition = app.AppliedPosition;
                    vm.JobApplicationId = app.Id;
                }
            }
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Register(StaffRegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (_db.StaffAccounts.Any(s => s.Username == model.Username))
            { ModelState.AddModelError("", "Username is already taken."); return View(model); }

            if (_db.StaffAccounts.Any(s => s.Email == model.Email))
            { ModelState.AddModelError("", "An account with that email already exists."); return View(model); }

            var role = model.AppliedPosition ?? StaffRole.CustomerService;
            var account = new StaffAccount
            {
                FullName = model.FullName,
                Username = model.Username,
                Email = model.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                Role = role,
                IsActive = true,
                EmploymentStatus = EmploymentStatus.Active,
                CreatedAt = DateTime.Now,
                DailySalaryRate = 0
            };

            if (model.JobApplicationId.HasValue)
            {
                var app = await _db.JobApplications.FindAsync(model.JobApplicationId.Value);
                if (app != null) { app.Status = ApplicationStatus.Hired; account.JobApplicationId = app.Id; }
            }

            _db.StaffAccounts.Add(account);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Account created as {role}.";
            return RedirectToAction("Login");
        }

        // ══════════════════════════════════════════════════════════
        //  DASHBOARD
        // ══════════════════════════════════════════════════════════

        public async Task<IActionResult> Dashboard()
        {
            if (!IsStaff) return Guard();
            if (StaffId == null) return Guard();

            var staff = await _db.StaffAccounts.FindAsync(StaffId.Value);
            if (staff == null) return Guard();

            return staff.Role switch
            {
                StaffRole.SuperAdmin or StaffRole.HRManager
                    => await HRDash(staff),
                StaffRole.CustomerService or StaffRole.Cashier
                    => await OrderDash(staff),
                StaffRole.ITSupport or StaffRole.SalesAssociate
                or StaffRole.WarehouseStaff or StaffRole.TechnicianRepair
                    => await InventoryDash(staff),
                StaffRole.DeliveryRider => await DeliveryDash(staff),
                _ => await OrderDash(staff)
            };
        }

        private async Task<IActionResult> HRDash(StaffAccount s)
        {
            var now = DateTime.Now;
            return View("Dashboard_HR", new StaffHRDashboardViewModel
            {
                Staff = s,
                TotalStaff = await _db.StaffAccounts.CountAsync(),
                ActiveStaff = await _db.StaffAccounts.CountAsync(x => x.IsActive && x.EmploymentStatus == EmploymentStatus.Active),
                OpenApplications = await _db.JobApplications.CountAsync(a => a.Status == ApplicationStatus.Pending || a.Status == ApplicationStatus.UnderReview),
                HiredThisMonth = await _db.JobApplications.CountAsync(a => a.Status == ApplicationStatus.Hired && a.AppliedAt.Month == now.Month && a.AppliedAt.Year == now.Year),
                RecentApplications = await _db.JobApplications.OrderByDescending(a => a.AppliedAt).Take(6).ToListAsync(),
                RecentStaff = await _db.StaffAccounts.OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync()
            });
        }

        private async Task<IActionResult> OrderDash(StaffAccount s)
        {
            var today = DateTime.Today;
            return View("Dashboard_Orders", new StaffOrderDashboardViewModel
            {
                Staff = s,
                TotalOrders = await _db.Orders.CountAsync(),
                PendingOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.ToPay || o.Status == OrderStatus.ToShip),
                ProcessingOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.ToReceive),
                CompletedToday = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Completed && o.CreatedAt.Date == today),
                ReturnRequests = await _db.ReturnRequests.CountAsync(r => r.Status == ReturnStatus.Pending),
                RecentOrders = await _db.Orders.Include(o => o.Customer).Include(o => o.OrderItems).OrderByDescending(o => o.CreatedAt).Take(10).ToListAsync(),
                PendingReturns = await _db.ReturnRequests.Include(r => r.Customer).Include(r => r.Order).Where(r => r.Status == ReturnStatus.Pending).Take(5).ToListAsync()
            });
        }

        private async Task<IActionResult> InventoryDash(StaffAccount s)
        {
            return View("Dashboard_Inventory", new StaffInventoryDashboardViewModel
            {
                Staff = s,
                TotalProducts = await _db.Products.CountAsync(),
                LowStockCount = await _db.Products.CountAsync(p => p.Stock > 0 && p.Stock <= 5),
                OutOfStockCount = await _db.Products.CountAsync(p => p.Stock == 0),
                TotalCategories = await _db.Categories.CountAsync(),
                LowStockProducts = await _db.Products.Include(p => p.Category).Where(p => p.Stock <= 5 && p.IsActive).OrderBy(p => p.Stock).Take(8).ToListAsync(),
                RecentProducts = await _db.Products.Include(p => p.Category).OrderByDescending(p => p.Id).Take(8).ToListAsync()
            });
        }

        private async Task<IActionResult> DeliveryDash(StaffAccount s)
        {
            var today = DateTime.Today;
            return View("Dashboard_Delivery", new StaffDeliveryDashboardViewModel
            {
                Staff = s,
                TotalAssigned = await _db.Orders.CountAsync(o => o.Status == OrderStatus.ToShip || o.Status == OrderStatus.ToReceive),
                DeliveredToday = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Completed && o.CreatedAt.Date == today),
                InTransit = await _db.Orders.CountAsync(o => o.Status == OrderStatus.ToReceive),
                ActiveDeliveries = await _db.Orders.Include(o => o.Customer).Include(o => o.DeliveryTrackings).Where(o => o.Status == OrderStatus.ToShip || o.Status == OrderStatus.ToReceive).OrderByDescending(o => o.CreatedAt).Take(10).ToListAsync()
            });
        }

        // ══════════════════════════════════════════════════════════
        //  STAFF LIST & DETAIL
        // ══════════════════════════════════════════════════════════

        public async Task<IActionResult> StaffList(string filter = "All")
        {
            if (!IsStaff || !IsHR) return Guard();
            var q = _db.StaffAccounts.AsQueryable();
            if (Enum.TryParse<StaffRole>(filter, out var rf)) q = q.Where(s => s.Role == rf);
            else if (filter == "Active") q = q.Where(s => s.IsActive && s.EmploymentStatus == EmploymentStatus.Active);
            else if (filter == "Inactive") q = q.Where(s => !s.IsActive || s.EmploymentStatus != EmploymentStatus.Active);
            var all = await _db.StaffAccounts.ToListAsync();
            return View(new StaffListViewModel
            {
                Staff = await q.OrderBy(s => s.Role).ThenBy(s => s.FullName).ToListAsync(),
                Filter = filter,
                ActiveCount = all.Count(s => s.IsActive && s.EmploymentStatus == EmploymentStatus.Active),
                TotalCount = all.Count,
                CountByRole = all.GroupBy(s => s.Role).ToDictionary(g => g.Key, g => g.Count())
            });
        }

        public async Task<IActionResult> StaffDetail(int id, int? month, int? year)
        {
            if (!IsStaff || !IsHR) return Guard();
            int m = month ?? DateTime.Now.Month;
            int y = year ?? DateTime.Now.Year;
            var staff = await _db.StaffAccounts.Include(s => s.JobApplication).FirstOrDefaultAsync(s => s.Id == id);
            if (staff == null) return NotFound();
            var dtrs = await _db.StaffDtrEntries
                .Where(d => d.StaffAccountId == id && d.WorkDate.Month == m && d.WorkDate.Year == y)
                .OrderBy(d => d.WorkDate).ToListAsync();
            var sals = await _db.StaffSalaryRecords
                .Where(r => r.StaffAccountId == id).OrderByDescending(r => r.TransactionDate).ToListAsync();
            decimal hrs = dtrs.Sum(d => d.HoursWorked);
            return View(new StaffDetailViewModel
            {
                Staff = staff,
                DtrEntries = dtrs,
                SalaryRecords = sals,
                TotalHoursThisMonth = hrs,
                TotalEarningsThisMonth = hrs / 8m * staff.DailySalaryRate,
                WalletBalance = sals.Sum(r => r.IsCredit ? r.Amount : -r.Amount),
                SelectedMonth = m,
                SelectedYear = y,
                NewDtr = new DtrEntryViewModel { StaffAccountId = id, WorkDate = DateTime.Today },
                NewSalary = new SalaryRecordViewModel { StaffAccountId = id, TransactionDate = DateTime.Today }
            });
        }

        [HttpPost]
        public async Task<IActionResult> SetStaffStatus(int id, bool isActive)
        {
            if (!IsStaff || !IsSuperAdmin) return Guard();
            var s = await _db.StaffAccounts.FindAsync(id);
            if (s != null) { s.IsActive = isActive; await _db.SaveChangesAsync(); }
            TempData["Success"] = isActive ? "Staff reactivated." : "Staff deactivated.";
            return RedirectToAction("StaffDetail", new { id });
        }

        // ── Promote ───────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> PromoteStaff(int id)
        {
            if (!IsStaff || !IsSuperAdmin) return Guard();
            var s = await _db.StaffAccounts.FindAsync(id);
            if (s == null) return NotFound();
            return View(new PromoteStaffViewModel { StaffId = id, StaffName = s.DisplayName, CurrentRole = s.Role, NewRole = s.Role, NewDailySalaryRate = s.DailySalaryRate });
        }

        [HttpPost]
        public async Task<IActionResult> PromoteStaff(PromoteStaffViewModel model)
        {
            if (!IsStaff || !IsSuperAdmin) return Guard();
            if (!ModelState.IsValid) return View(model);
            var s = await _db.StaffAccounts.FindAsync(model.StaffId);
            if (s == null) return NotFound();
            s.PreviousRole = s.Role; s.Role = model.NewRole;
            s.DailySalaryRate = model.NewDailySalaryRate;
            s.PromotedAt = DateTime.UtcNow; s.PromotionNote = model.PromotionNote?.Trim();
            _db.StaffSalaryRecords.Add(new StaffSalaryRecord
            {
                StaffAccountId = s.Id,
                Type = SalaryTxType.Deposit,
                Amount = 0,
                Description = $"Promoted: {model.CurrentRole} → {model.NewRole}. Rate: ₱{model.NewDailySalaryRate:N0}/day",
                TransactionDate = DateTime.Today,
                ProcessedBy = MyName
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = $"{s.DisplayName} is now {model.NewRole}!";
            return RedirectToAction("StaffDetail", new { id = model.StaffId });
        }

        // ══════════════════════════════════════════════════════════
        //  DTR — Manual entry by HR (unchanged flow)
        // ══════════════════════════════════════════════════════════

        [HttpPost]
        public async Task<IActionResult> AddDtrEntry(DtrEntryViewModel model)
        {
            if (!IsStaff || !IsHR) return Guard();

            TimeSpan? morningIn = Parse(model.MorningTimeIn);
            TimeSpan? morningOut = Parse(model.MorningTimeOut);
            TimeSpan? afternoonIn = Parse(model.AfternoonTimeIn);
            TimeSpan? afternoonOut = Parse(model.AfternoonTimeOut);
            TimeSpan? eveningIn = Parse(model.EveningTimeIn);
            TimeSpan? eveningOut = Parse(model.EveningTimeOut);
            TimeSpan? overtimeIn = Parse(model.OvertimeTimeIn);
            TimeSpan? overtimeOut = Parse(model.OvertimeTimeOut);

            if (model.IsAbsent)
                morningIn = morningOut = afternoonIn = afternoonOut =
                eveningIn = eveningOut = overtimeIn = overtimeOut = null;

            decimal mHrs = Hours(morningIn, morningOut);
            decimal aHrs = Hours(afternoonIn, afternoonOut);
            decimal eHrs = Hours(eveningIn, eveningOut);
            decimal otHrs = Hours(overtimeIn, overtimeOut);

            if (model.IsHalfDay) { mHrs = Math.Min(mHrs, 4m); aHrs = Math.Min(aHrs, 4m); eHrs = Math.Min(eHrs, 4m); otHrs = 0; }

            decimal total = mHrs + aHrs + eHrs + otHrs;
            bool isLate = morningIn.HasValue && morningIn.Value > new TimeSpan(8, 15, 0);

            var existing = await _db.StaffDtrEntries
                .FirstOrDefaultAsync(d => d.StaffAccountId == model.StaffAccountId && d.WorkDate == model.WorkDate.Date);

            if (existing != null)
            {
                existing.Shift = model.Shift;
                existing.MorningTimeIn = morningIn; existing.MorningTimeOut = morningOut;
                existing.AfternoonTimeIn = afternoonIn; existing.AfternoonTimeOut = afternoonOut;
                existing.EveningTimeIn = eveningIn; existing.EveningTimeOut = eveningOut;
                existing.OvertimeTimeIn = overtimeIn; existing.OvertimeTimeOut = overtimeOut;
                existing.HoursWorked = total;
                existing.IsAbsent = model.IsAbsent;
                existing.IsHalfDay = model.IsHalfDay;
                existing.IsLate = isLate;
                existing.Notes = model.Notes;
                existing.RecordedAt = DateTime.UtcNow;
            }
            else
            {
                _db.StaffDtrEntries.Add(new StaffDtrEntry
                {
                    StaffAccountId = model.StaffAccountId,
                    WorkDate = model.WorkDate.Date,
                    Shift = model.Shift,
                    MorningTimeIn = morningIn,
                    MorningTimeOut = morningOut,
                    AfternoonTimeIn = afternoonIn,
                    AfternoonTimeOut = afternoonOut,
                    EveningTimeIn = eveningIn,
                    EveningTimeOut = eveningOut,
                    OvertimeTimeIn = overtimeIn,
                    OvertimeTimeOut = overtimeOut,
                    HoursWorked = total,
                    IsAbsent = model.IsAbsent,
                    IsHalfDay = model.IsHalfDay,
                    IsLate = isLate,
                    Notes = model.Notes,
                    RecordedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();
            TempData["DtrSuccess"] = $"DTR entry saved. Total: {total:N1} hrs";
            return RedirectToAction("StaffDetail", new { id = model.StaffAccountId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteDtrEntry(int dtrId, int staffId)
        {
            if (!IsStaff || !IsHR) return Guard();
            var d = await _db.StaffDtrEntries.FindAsync(dtrId);
            if (d != null) { _db.StaffDtrEntries.Remove(d); await _db.SaveChangesAsync(); }
            return RedirectToAction("StaffDetail", new { id = staffId });
        }

        // ── Salary ────────────────────────────────────────────────

        [HttpPost]
        public async Task<IActionResult> AddSalaryRecord(SalaryRecordViewModel model)
        {
            if (!IsStaff || !IsHR) return Guard();
            _db.StaffSalaryRecords.Add(new StaffSalaryRecord
            {
                StaffAccountId = model.StaffAccountId,
                Type = model.Type,
                Amount = model.Amount,
                Description = model.Description?.Trim(),
                PeriodStart = model.PeriodStart,
                PeriodEnd = model.PeriodEnd,
                TransactionDate = model.TransactionDate,
                ProcessedBy = MyName,
                ReferenceNo = model.ReferenceNo?.Trim()
            });
            await _db.SaveChangesAsync();
            TempData["SalarySuccess"] = $"{model.Type} ₱{model.Amount:N0} recorded.";
            return RedirectToAction("StaffDetail", new { id = model.StaffAccountId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteSalaryRecord(int recordId, int staffId)
        {
            if (!IsStaff || !IsHR) return Guard();
            var r = await _db.StaffSalaryRecords.FindAsync(recordId);
            if (r != null) { _db.StaffSalaryRecords.Remove(r); await _db.SaveChangesAsync(); }
            return RedirectToAction("StaffDetail", new { id = staffId });
        }

        // ══════════════════════════════════════════════════════════
        //  JOB APPLICATIONS
        // ══════════════════════════════════════════════════════════

        public async Task<IActionResult> Applications(string filter = "All")
        {
            if (!IsStaff || !IsHR) return Guard();
            var q = _db.JobApplications.Include(a => a.StaffAccount).AsQueryable();
            if (filter != "All" && Enum.TryParse<ApplicationStatus>(filter, out var fs))
                q = q.Where(a => a.Status == fs);
            var all = await _db.JobApplications.ToListAsync();
            return View(new JobApplicationsListViewModel
            {
                Applications = await q.OrderByDescending(a => a.AppliedAt).ToListAsync(),
                Filter = filter,
                TotalCount = all.Count,
                PendingCount = all.Count(a => a.Status == ApplicationStatus.Pending),
                HiredCount = all.Count(a => a.Status == ApplicationStatus.Hired)
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateApplicationStatus(int id, ApplicationStatus status, string? adminNote)
        {
            if (!IsStaff || !IsHR) return Guard();
            var app = await _db.JobApplications.FindAsync(id);
            if (app != null) { app.Status = status; app.AdminNote = adminNote?.Trim(); await _db.SaveChangesAsync(); }
            TempData["Success"] = $"Status updated to {status}.";
            return RedirectToAction("Applications");
        }

        // ══════════════════════════════════════════════════════════
        //  ORDERS
        // ══════════════════════════════════════════════════════════

        public async Task<IActionResult> Orders(string filter = "All")
        {
            if (!IsStaff) return Guard();
            if (!HasRole(StaffRole.SuperAdmin, StaffRole.HRManager, StaffRole.CustomerService, StaffRole.Cashier)) return Forbidden();
            var q = _db.Orders.Include(o => o.Customer).Include(o => o.OrderItems).AsQueryable();
            if (filter != "All" && Enum.TryParse<OrderStatus>(filter, out var os)) q = q.Where(o => o.Status == os);
            ViewBag.Filter = filter;
            return View(await q.OrderByDescending(o => o.CreatedAt).ToListAsync());
        }

        public async Task<IActionResult> OrderDetail(int id)
        {
            if (!IsStaff) return Guard();
            if (!HasRole(StaffRole.SuperAdmin, StaffRole.HRManager, StaffRole.CustomerService,
                         StaffRole.Cashier, StaffRole.DeliveryRider)) return Forbidden();
            var order = await _db.Orders.Include(o => o.Customer)
                .Include(o => o.OrderItems).ThenInclude(oi => oi.Product)
                .Include(o => o.DeliveryTrackings).FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, OrderStatus status)
        {
            if (!IsStaff || !HasRole(StaffRole.SuperAdmin, StaffRole.CustomerService, StaffRole.Cashier)) return Guard();
            var o = await _db.Orders.FindAsync(orderId);
            if (o != null) { o.Status = status; await _db.SaveChangesAsync(); }
            TempData["Success"] = "Order updated.";
            return RedirectToAction("OrderDetail", new { id = orderId });
        }

        [HttpPost]
        public async Task<IActionResult> AddDeliveryTracking(int orderId, string trackingStatus, string? location, string? notes)
        {
            if (!IsStaff || !HasRole(StaffRole.SuperAdmin, StaffRole.CustomerService, StaffRole.DeliveryRider)) return Guard();
            _db.DeliveryTrackings.Add(new DeliveryTracking { OrderId = orderId, Status = trackingStatus, Location = location, Notes = notes, TrackingTime = DateTime.UtcNow });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Tracking updated.";
            return RedirectToAction("OrderDetail", new { id = orderId });
        }

        // ══════════════════════════════════════════════════════════
        //  PRODUCTS
        // ══════════════════════════════════════════════════════════

        public async Task<IActionResult> Products()
        {
            if (!IsStaff) return Guard();
            if (!HasRole(StaffRole.SuperAdmin, StaffRole.ITSupport, StaffRole.SalesAssociate,
                         StaffRole.WarehouseStaff, StaffRole.TechnicianRepair)) return Forbidden();
            ViewBag.StaffRole = MyRole.ToString();
            return View(await _db.Products.Include(p => p.Category).OrderByDescending(p => p.Id).ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> ProductForm(int? id)
        {
            if (!IsStaff || !HasRole(StaffRole.SuperAdmin, StaffRole.ITSupport)) return Forbidden();
            var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            if (id == null || id == 0)
                return View("StaffProductForm", new ProductFormViewModel { IsActive = true, Categories = categories });
            var product = await _db.Products.FindAsync(id);
            if (product == null) return NotFound();
            return View("StaffProductForm", new ProductFormViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Brand = product.Brand,
                Description = product.Description,
                Price = product.Price,
                DiscountPrice = product.DiscountPrice,
                Stock = product.Stock,
                ImageUrl = product.ImageUrl,
                CategoryId = product.CategoryId,
                IsActive = product.IsActive,
                Categories = categories
            });
        }

        [HttpPost]
        public async Task<IActionResult> StaffProductForm(ProductFormViewModel model)
        {
            if (!IsStaff || !HasRole(StaffRole.SuperAdmin, StaffRole.ITSupport)) return Forbidden();
            model.Categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
            if (!ModelState.IsValid) return View("StaffProductForm", model);
            if (model.DiscountPrice.HasValue && model.DiscountPrice >= model.Price)
            { ModelState.AddModelError("DiscountPrice", "Discount price must be less than the regular price."); return View("StaffProductForm", model); }

            if (model.Id == 0)
            {
                _db.Products.Add(new Product
                {
                    Name = model.Name.Trim(),
                    Brand = model.Brand?.Trim(),
                    Description = model.Description?.Trim(),
                    Price = model.Price,
                    DiscountPrice = model.DiscountPrice,
                    Stock = model.Stock,
                    ImageUrl = model.ImageUrl?.Trim(),
                    CategoryId = model.CategoryId,
                    IsActive = model.IsActive,
                    CreatedAt = DateTime.UtcNow
                });
                TempData["Success"] = $"Product '{model.Name}' added successfully.";
            }
            else
            {
                var product = await _db.Products.FindAsync(model.Id);
                if (product == null) return NotFound();
                product.Name = model.Name.Trim(); product.Brand = model.Brand?.Trim();
                product.Description = model.Description?.Trim(); product.Price = model.Price;
                product.DiscountPrice = model.DiscountPrice; product.Stock = model.Stock;
                product.ImageUrl = model.ImageUrl?.Trim(); product.CategoryId = model.CategoryId;
                product.IsActive = model.IsActive;
                TempData["Success"] = $"Product '{product.Name}' updated successfully.";
            }
            await _db.SaveChangesAsync();
            return RedirectToAction("Products");
        }

        // ══════════════════════════════════════════════════════════
        //  SELF-SERVICE
        // ══════════════════════════════════════════════════════════

        public async Task<IActionResult> MyProfile()
        {
            if (!IsStaff) return Guard();
            var s = await _db.StaffAccounts.Include(x => x.JobApplication).FirstOrDefaultAsync(x => x.Id == StaffId!.Value);
            return s == null ? Guard() : View(s);
        }

        public async Task<IActionResult> MyDtr(int? month, int? year)
        {
            if (!IsStaff) return Guard();
            int m = month ?? DateTime.Now.Month; int y = year ?? DateTime.Now.Year;
            var dtrs = await _db.StaffDtrEntries
                .Where(d => d.StaffAccountId == StaffId!.Value && d.WorkDate.Month == m && d.WorkDate.Year == y)
                .OrderBy(d => d.WorkDate).ToListAsync();
            ViewBag.Month = m; ViewBag.Year = y;
            return View(dtrs);
        }

        public async Task<IActionResult> MySalary()
        {
            if (!IsStaff) return Guard();
            var records = await _db.StaffSalaryRecords
                .Where(r => r.StaffAccountId == StaffId!.Value)
                .OrderByDescending(r => r.TransactionDate).ToListAsync();
            ViewBag.Balance = records.Sum(r => r.IsCredit ? r.Amount : -r.Amount);
            ViewBag.Staff = await _db.StaffAccounts.FindAsync(StaffId!.Value);
            return View(records);
        }

        // ══════════════════════════════════════════════════════════
        //  PRIVATE HELPERS
        // ══════════════════════════════════════════════════════════

        private static TimeSpan? Parse(string? raw) =>
            TimeSpan.TryParse(raw, out var t) ? t : (TimeSpan?)null;

        private static decimal Hours(TimeSpan? @in, TimeSpan? @out)
        {
            if (!@in.HasValue || !@out.HasValue) return 0;
            var diff = @out.Value - @in.Value;
            return diff.TotalMinutes > 0 ? Math.Round((decimal)diff.TotalHours, 2) : 0;
        }

        // Sets the Time-In for the correct shift column
        private static void SetTimeIn(StaffDtrEntry e, ShiftType shift, TimeSpan t)
        {
            switch (shift)
            {
                case ShiftType.Morning: e.MorningTimeIn = t; break;
                case ShiftType.Afternoon: e.AfternoonTimeIn = t; break;
                case ShiftType.Evening: e.EveningTimeIn = t; break;
                case ShiftType.Overtime: e.OvertimeTimeIn = t; break;
            }
        }

        // Sets the Time-Out for the correct shift column
        private static void SetTimeOut(StaffDtrEntry e, ShiftType shift, TimeSpan t)
        {
            switch (shift)
            {
                case ShiftType.Morning: e.MorningTimeOut = t; break;
                case ShiftType.Afternoon: e.AfternoonTimeOut = t; break;
                case ShiftType.Evening: e.EveningTimeOut = t; break;
                case ShiftType.Overtime: e.OvertimeTimeOut = t; break;
            }
        }

        // Checks if the current shift column already has a time-out
        private static bool AlreadyClockedOut(StaffDtrEntry e) => e.Shift switch
        {
            ShiftType.Morning => e.MorningTimeOut.HasValue,
            ShiftType.Afternoon => e.AfternoonTimeOut.HasValue,
            ShiftType.Evening => e.EveningTimeOut.HasValue,
            ShiftType.Overtime => e.OvertimeTimeOut.HasValue,
            _ => false
        };

        // Gets display string for the time-in of the current shift
        private static string GetTimeInDisplay(StaffDtrEntry e) => e.Shift switch
        {
            ShiftType.Morning => e.MorningInDisplay,
            ShiftType.Afternoon => e.AfternoonInDisplay,
            ShiftType.Evening => e.EveningInDisplay,
            ShiftType.Overtime => e.OvertimeInDisplay,
            _ => "—"
        };
    }
}