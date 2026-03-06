using System.ComponentModel.DataAnnotations;

namespace Catron_Computer_Technology_PROEL4W_FINALS_.Models.ViewModels
{
    // ══════════════════════════════════════════════════════════════
    //  CUSTOMER AUTH
    // ══════════════════════════════════════════════════════════════
    public class CustomerLoginViewModel
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        public bool RememberMe { get; set; }
    }

    public class CustomerRegisterViewModel
    {
        [Required(ErrorMessage = "First name is required."), StringLength(100)]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "Last name is required."), StringLength(100)]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "Email is required."), EmailAddress]
        public string Email { get; set; } = "";

        [Phone] public string? PhoneNumber { get; set; }

        [Required, DataType(DataType.Password), MinLength(6, ErrorMessage = "Minimum 6 characters.")]
        public string Password { get; set; } = "";

        [Required, DataType(DataType.Password), Compare("Password", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = "";
    }

    // ══════════════════════════════════════════════════════════════
    //  ADMIN AUTH
    // ══════════════════════════════════════════════════════════════
    public class AdminLoginViewModel
    {
        [Required(ErrorMessage = "Username is required.")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Password is required."), DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }

    public class AdminRegisterViewModel
    {
        [Required, StringLength(100)] public string Username { get; set; } = "";

        [Required, EmailAddress] public string Email { get; set; } = "";

        [Required, DataType(DataType.Password), MinLength(6, ErrorMessage = "Minimum 6 characters.")]
        public string Password { get; set; } = "";

        [Required, DataType(DataType.Password), Compare("Password", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = "";
    }

    // ══════════════════════════════════════════════════════════════
    //  SHARED AUTH
    // ══════════════════════════════════════════════════════════════
    public class ForgotPasswordViewModel
    {
        [Required, EmailAddress] public string Email { get; set; } = "";
    }

    public class ResetPasswordViewModel
    {
        [Required] public string Token { get; set; } = "";
        [Required, EmailAddress] public string Email { get; set; } = "";

        [Required, DataType(DataType.Password), MinLength(6)]
        public string NewPassword { get; set; } = "";

        [Required, DataType(DataType.Password), Compare("NewPassword", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = "";
    }

    // ══════════════════════════════════════════════════════════════
    //  CUSTOMER – HOME
    // ══════════════════════════════════════════════════════════════
    public class HomeViewModel
    {
        public IEnumerable<Product> FeaturedProducts { get; set; } = new List<Product>();
        public IEnumerable<Category> Categories { get; set; } = new List<Category>();
    }

    // ══════════════════════════════════════════════════════════════
    //  CUSTOMER – PRODUCTS
    // ══════════════════════════════════════════════════════════════
    public class ProductListViewModel
    {
        public IEnumerable<Product> Products { get; set; } = new List<Product>();
        public IEnumerable<Category> Categories { get; set; } = new List<Category>();
        public int? SelectedCategoryId { get; set; }
        public string? SearchQuery { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int TotalItems { get; set; }
    }

    public class ProductDetailViewModel
    {
        public Product Product { get; set; } = null!;
        public IEnumerable<Review> Reviews { get; set; } = new List<Review>();
        public IEnumerable<Product> RelatedProducts { get; set; } = new List<Product>();
        public bool IsInWishlist { get; set; }
        public double AverageRating { get; set; }
    }

    // ══════════════════════════════════════════════════════════════
    //  CUSTOMER – CART
    // ══════════════════════════════════════════════════════════════
    public class CartViewModel
    {
        public IEnumerable<CartItem> CartItems { get; set; } = new List<CartItem>();
        public decimal TotalAmount { get; set; }
        public int TotalItems { get; set; }
    }

    // ══════════════════════════════════════════════════════════════
    //  CUSTOMER – CHECKOUT
    // ══════════════════════════════════════════════════════════════
    public class CheckoutViewModel
    {
        public IEnumerable<CartItem> CartItems { get; set; } = new List<CartItem>();
        public decimal TotalAmount { get; set; }
        public List<CustomerAddress> SavedAddresses { get; set; } = new();

        public int? SelectedAddressId { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        public string ShippingFullName { get; set; } = "";

        [Required(ErrorMessage = "Address is required.")]
        public string ShippingAddress { get; set; } = "";

        [Required(ErrorMessage = "Phone number is required."), Phone]
        public string ShippingPhone { get; set; } = "";
    }

    // ══════════════════════════════════════════════════════════════
    //  CUSTOMER – PAYMENT
    // ══════════════════════════════════════════════════════════════
    public class PaymentViewModel
    {
        public Order Order { get; set; } = null!;
        public PaymentMethod SelectedMethod { get; set; }
        public string? GCashNumber { get; set; }
        public string? QrCodeBase64 { get; set; }
    }

    // ══════════════════════════════════════════════════════════════
    //  CUSTOMER – ACCOUNT
    // ══════════════════════════════════════════════════════════════
    public class AccountDashboardViewModel
    {
        public Customer Customer { get; set; } = null!;
        public IEnumerable<Order> RecentOrders { get; set; } = new List<Order>();
    }

    public class ManageAccountViewModel
    {
        public Customer Customer { get; set; } = null!;
        public List<CustomerAddress> Addresses { get; set; } = new();
        public CustomerAddress? DefaultBillingAddress { get; set; }
        public List<Order> RecentOrders { get; set; } = new();
    }

    public class UpdateProfileViewModel
    {
        [Required, StringLength(100)] public string FirstName { get; set; } = "";
        [Required, StringLength(100)] public string LastName { get; set; } = "";
        [Phone] public string? PhoneNumber { get; set; }
    }

    public class OrderListViewModel
    {
        public IEnumerable<Order> Orders { get; set; } = new List<Order>();
        public string Filter { get; set; } = "All";
    }

    // ══════════════════════════════════════════════════════════════
    //  ADMIN – DASHBOARD
    // ══════════════════════════════════════════════════════════════
    public class AdminDashboardViewModel
    {
        public int TotalCustomers { get; set; }
        public int TotalOrders { get; set; }
        public int TotalProducts { get; set; }
        public decimal TotalRevenue { get; set; }
        public IEnumerable<Order> RecentOrders { get; set; } = new List<Order>();
        public IEnumerable<Product> LowStockProducts { get; set; } = new List<Product>();
        public IEnumerable<ReturnRequest> PendingReturns { get; set; } = new List<ReturnRequest>();
        public IEnumerable<Customer> RecentCustomers { get; set; } = new List<Customer>();
        public IEnumerable<StaffAccount> RecentStaff { get; set; } = new List<StaffAccount>();
    }

    // ══════════════════════════════════════════════════════════════
    //  ADMIN – PRODUCT FORM
    // ══════════════════════════════════════════════════════════════
    public class ProductFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Product name is required."), StringLength(200)]
        public string Name { get; set; } = "";

        public string? Description { get; set; }

        [Required, Range(0.01, 9999999, ErrorMessage = "Price must be > 0.")]
        public decimal Price { get; set; }

        [Range(0.01, 9999999)] public decimal? DiscountPrice { get; set; }

        [Range(0, int.MaxValue)] public int Stock { get; set; }

        public string? ImageUrl { get; set; }
        public string? Brand { get; set; }
        public bool IsActive { get; set; } = true;

        [Required(ErrorMessage = "Please select a category.")]
        public int CategoryId { get; set; }

        public IEnumerable<Category> Categories { get; set; } = new List<Category>();
    }

    // ══════════════════════════════════════════════════════════════
    //  ADMIN – DELIVERY TRACKING
    // ══════════════════════════════════════════════════════════════
    public class AddDeliveryTrackingViewModel
    {
        public int OrderId { get; set; }

        [Required(ErrorMessage = "Status is required."), StringLength(200)]
        public string Status { get; set; } = "";

        [StringLength(300)] public string? Location { get; set; }
        public string? Notes { get; set; }
        public DateTime TrackingTime { get; set; } = DateTime.Now;
    }

    // ══════════════════════════════════════════════════════════════
    //  ADMIN – CUSTOMER DETAIL
    // ══════════════════════════════════════════════════════════════
    public class CustomerDetailViewModel
    {
        public Customer Customer { get; set; } = null!;
        public List<CustomerAddress> Addresses { get; set; } = new();
        public List<Order> Orders { get; set; } = new();
    }

    // ══════════════════════════════════════════════════════════════
    //  JOB APPLICATION  (public hiring form)
    // ══════════════════════════════════════════════════════════════
    public class JobApplicationViewModel
    {
        [Required(ErrorMessage = "Full name is required."), StringLength(100)]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Email is required."), EmailAddress]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Phone is required."), Phone]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Please select a position.")]
        public StaffRole? AppliedPosition { get; set; }

        [StringLength(500)] public string? Experience { get; set; }

        [Required(ErrorMessage = "Please tell us why we should hire you.")]
        [StringLength(2000)] public string WhyHireYou { get; set; } = "";

        [Url, StringLength(500)] public string? ResumeLink { get; set; }
    }

    // ══════════════════════════════════════════════════════════════
    //  ADMIN — JOB APPLICATIONS LIST
    // ══════════════════════════════════════════════════════════════
    public class JobApplicationsListViewModel
    {
        public IEnumerable<JobApplication> Applications { get; set; } = new List<JobApplication>();
        public string Filter { get; set; } = "All";
        public int TotalCount { get; set; }
        public int PendingCount { get; set; }
        public int HiredCount { get; set; }
    }

    // ══════════════════════════════════════════════════════════════
    //  ADMIN — ONBOARD
    // ══════════════════════════════════════════════════════════════
    public class OnboardEmployeeViewModel
    {
        public int JobApplicationId { get; set; }
        public string ApplicantName { get; set; } = "";
        public StaffRole Position { get; set; }

        [Required] public WorkMode WorkMode { get; set; } = WorkMode.OnSite;

        [Required, Range(1, 99999, ErrorMessage = "Enter a valid daily rate.")]
        public decimal DailySalaryRate { get; set; }

        [StringLength(200)] public string? Department { get; set; }
        [StringLength(300)] public string? Address { get; set; }
        [Required] public DateTime StartDate { get; set; } = DateTime.Today;
        [StringLength(1000)] public string? AdminNote { get; set; }
    }

    // ══════════════════════════════════════════════════════════════
    //  ADMIN — EMPLOYEES LIST
    // ══════════════════════════════════════════════════════════════
    public class EmployeesListViewModel
    {
        public IEnumerable<StaffAccount> Employees { get; set; } = new List<StaffAccount>();
        public string Filter { get; set; } = "All";
        public int ActiveCount { get; set; }
        public int OnSiteCount { get; set; }
        public int OnlineCount { get; set; }
    }

    // ══════════════════════════════════════════════════════════════
    //  ADMIN — EMPLOYEE DETAIL
    // ══════════════════════════════════════════════════════════════
    public class EmployeeDetailViewModel
    {
        public StaffAccount Employee { get; set; } = null!;
        public List<StaffDtrEntry> DtrEntries { get; set; } = new();
        public List<StaffSalaryRecord> SalaryRecords { get; set; } = new();
        public decimal TotalHoursThisMonth { get; set; }
        public decimal TotalEarningsThisMonth { get; set; }
        public decimal WalletBalance { get; set; }
        public DtrEntryViewModel NewDtr { get; set; } = new();
        public SalaryRecordViewModel NewSalary { get; set; } = new();
        public int SelectedMonth { get; set; } = DateTime.Now.Month;
        public int SelectedYear { get; set; } = DateTime.Now.Year;
    }

    // ══════════════════════════════════════════════════════════════
    //  DTR ENTRY FORM — used by HR for manual DTR entry
    //  UPDATED: now includes all shift time fields + Shift selector
    // ══════════════════════════════════════════════════════════════
    public class DtrEntryViewModel
    {
        public int StaffAccountId { get; set; }

        [Required]
        public DateTime WorkDate { get; set; } = DateTime.Today;

        // ── Shift ─────────────────────────────────────────────────
        public ShiftType Shift { get; set; } = ShiftType.Morning;

        // ── Morning (08:00 – 12:00) ───────────────────────────────
        public string? MorningTimeIn { get; set; }
        public string? MorningTimeOut { get; set; }

        // ── Afternoon (13:00 – 17:00) ─────────────────────────────
        public string? AfternoonTimeIn { get; set; }
        public string? AfternoonTimeOut { get; set; }

        // ── Evening (18:00 – 22:00) ───────────────────────────────
        public string? EveningTimeIn { get; set; }
        public string? EveningTimeOut { get; set; }

        // ── Overtime ──────────────────────────────────────────────
        public string? OvertimeTimeIn { get; set; }
        public string? OvertimeTimeOut { get; set; }

        // ── Status flags ──────────────────────────────────────────
        public bool IsAbsent { get; set; } = false;
        public bool IsHalfDay { get; set; } = false;

        [StringLength(500)]
        public string? Notes { get; set; }
    }

    // ══════════════════════════════════════════════════════════════
    //  SALARY RECORD FORM
    // ══════════════════════════════════════════════════════════════
    public class SalaryRecordViewModel
    {
        public int StaffAccountId { get; set; }
        [Required] public SalaryTxType Type { get; set; } = SalaryTxType.Deposit;
        [Required, Range(1, 9999999)] public decimal Amount { get; set; }
        [StringLength(300)] public string? Description { get; set; }
        public DateTime? PeriodStart { get; set; }
        public DateTime? PeriodEnd { get; set; }
        public DateTime TransactionDate { get; set; } = DateTime.Today;
        [StringLength(100)] public string? ReferenceNo { get; set; }
    }

    // ══════════════════════════════════════════════════════════════
    //  STAFF AUTH  — ONE definition only
    // ══════════════════════════════════════════════════════════════
    public class StaffLoginViewModel
    {
        [Required] public string Username { get; set; } = "";
        [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    }

    public class StaffRegisterViewModel
    {
        [Required, StringLength(100)] public string FullName { get; set; } = "";
        [Required, StringLength(100)] public string Username { get; set; } = "";
        [Required, EmailAddress] public string Email { get; set; } = "";
        [Required, DataType(DataType.Password), MinLength(6, ErrorMessage = "Minimum 6 characters.")]
        public string Password { get; set; } = "";
        [Required, DataType(DataType.Password), Compare("Password", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = "";
        [Required(ErrorMessage = "Please select a position.")]
        public StaffRole? AppliedPosition { get; set; }
        public int? JobApplicationId { get; set; }
    }

    // ══════════════════════════════════════════════════════════════
    //  STAFF MANAGEMENT
    // ══════════════════════════════════════════════════════════════
    public class StaffListViewModel
    {
        public IEnumerable<StaffAccount> Staff { get; set; } = new List<StaffAccount>();
        public string Filter { get; set; } = "All";
        public int ActiveCount { get; set; }
        public int TotalCount { get; set; }
        public Dictionary<StaffRole, int> CountByRole { get; set; } = new();
    }

    public class StaffDetailViewModel
    {
        public StaffAccount Staff { get; set; } = null!;
        public List<StaffDtrEntry> DtrEntries { get; set; } = new();
        public List<StaffSalaryRecord> SalaryRecords { get; set; } = new();
        public decimal TotalHoursThisMonth { get; set; }
        public decimal TotalEarningsThisMonth { get; set; }
        public decimal WalletBalance { get; set; }
        public DtrEntryViewModel NewDtr { get; set; } = new();
        public SalaryRecordViewModel NewSalary { get; set; } = new();
        public int SelectedMonth { get; set; } = DateTime.Now.Month;
        public int SelectedYear { get; set; } = DateTime.Now.Year;
    }

    public class PromoteStaffViewModel
    {
        public int StaffId { get; set; }
        public string StaffName { get; set; } = "";
        public StaffRole CurrentRole { get; set; }
        [Required] public StaffRole NewRole { get; set; }
        [Required, Range(1, 99999)] public decimal NewDailySalaryRate { get; set; }
        [StringLength(500)] public string? PromotionNote { get; set; }
    }

    // ══════════════════════════════════════════════════════════════
    //  ROLE DASHBOARDS
    // ══════════════════════════════════════════════════════════════
    public class StaffOrderDashboardViewModel
    {
        public StaffAccount Staff { get; set; } = null!;
        public int TotalOrders { get; set; }
        public int PendingOrders { get; set; }
        public int ProcessingOrders { get; set; }
        public int CompletedToday { get; set; }
        public int ReturnRequests { get; set; }
        public List<Order> RecentOrders { get; set; } = new();
        public List<ReturnRequest> PendingReturns { get; set; } = new();
    }

    public class StaffHRDashboardViewModel
    {
        public StaffAccount Staff { get; set; } = null!;
        public int TotalStaff { get; set; }
        public int ActiveStaff { get; set; }
        public int OpenApplications { get; set; }
        public int HiredThisMonth { get; set; }
        public List<JobApplication> RecentApplications { get; set; } = new();
        public List<StaffAccount> RecentStaff { get; set; } = new();
    }

    public class StaffInventoryDashboardViewModel
    {
        public StaffAccount Staff { get; set; } = null!;
        public int TotalProducts { get; set; }
        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }
        public int TotalCategories { get; set; }
        public List<Product> LowStockProducts { get; set; } = new();
        public List<Product> RecentProducts { get; set; } = new();
    }

    public class StaffDeliveryDashboardViewModel
    {
        public StaffAccount Staff { get; set; } = null!;
        public int TotalAssigned { get; set; }
        public int DeliveredToday { get; set; }
        public int InTransit { get; set; }
        public List<Order> ActiveDeliveries { get; set; } = new();
    }

    // ══════════════════════════════════════════════════════════════
    //  DTR CLOCK-IN / CLOCK-OUT  (shown on Login / Logout)
    // ══════════════════════════════════════════════════════════════

    // Shown AFTER login — staff clocks in
    public class DtrTimeInViewModel
    {
        public int StaffAccountId { get; set; }
        public string StaffName { get; set; } = "";
        public StaffRole Role { get; set; }
        public DateTime WorkDate { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Please select your shift.")]
        public ShiftType Shift { get; set; } = ShiftType.Morning;

        [Required(ErrorMessage = "Time In is required.")]
        public string TimeIn { get; set; } = DateTime.Now.ToString("HH:mm");

        public string ShiftLabel => Shift switch
        {
            ShiftType.Morning => "Morning  (08:00 – 12:00)",
            ShiftType.Afternoon => "Afternoon (13:00 – 17:00)",
            ShiftType.Evening => "Evening  (18:00 – 22:00)",
            ShiftType.Overtime => "Overtime",
            _ => ""
        };
    }

    // Shown BEFORE logout — staff clocks out
    public class DtrTimeOutViewModel
    {
        public int StaffAccountId { get; set; }
        public string StaffName { get; set; } = "";
        public StaffRole Role { get; set; }
        public int DtrEntryId { get; set; }
        public ShiftType Shift { get; set; }
        public DateTime WorkDate { get; set; }
        public string TimeInDisplay { get; set; } = "—";

        [Required(ErrorMessage = "Time Out is required.")]
        public string TimeOut { get; set; } = DateTime.Now.ToString("HH:mm");

        public string ShiftLabel => Shift switch
        {
            ShiftType.Morning => "Morning  (08:00 – 12:00)",
            ShiftType.Afternoon => "Afternoon (13:00 – 17:00)",
            ShiftType.Evening => "Evening  (18:00 – 22:00)",
            ShiftType.Overtime => "Overtime",
            _ => ""
        };
    }
}