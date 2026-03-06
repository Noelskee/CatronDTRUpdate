using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Catron_Computer_Technology_PROEL4W_FINALS_.Models
{
    // ══════════════════════════════════════════════════════════════
    //  CUSTOMER
    // ══════════════════════════════════════════════════════════════
    public class Customer
    {
        public int Id { get; set; }
        [Required, StringLength(100)] public string FirstName { get; set; } = "";
        [Required, StringLength(100)] public string LastName { get; set; } = "";
        [Required, EmailAddress, StringLength(200)] public string Email { get; set; } = "";
        [Required] public string PasswordHash { get; set; } = "";
        [Phone, StringLength(20)] public string? PhoneNumber { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
        public string? ResetToken { get; set; }
        public DateTime? ResetTokenExpiry { get; set; }
        [NotMapped] public string FullName => $"{FirstName} {LastName}";
        public ICollection<CustomerAddress> Addresses { get; set; } = new List<CustomerAddress>();
        public ICollection<Order> Orders { get; set; } = new List<Order>();
        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public ICollection<WishListItem> WishListItems { get; set; } = new List<WishListItem>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        public ICollection<ReturnRequest> ReturnRequests { get; set; } = new List<ReturnRequest>();
    }

    public class CustomerAddress
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        [Required, StringLength(200)] public string FullName { get; set; } = "";
        [Required, StringLength(500)] public string Address { get; set; } = "";
        [Required, Phone, StringLength(20)] public string PhoneNumber { get; set; } = "";
        public bool IsDefault { get; set; } = false;
        public bool IsBillingDefault { get; set; } = false;
        public Customer Customer { get; set; } = null!;
    }

    // ══════════════════════════════════════════════════════════════
    //  ADMIN
    // ══════════════════════════════════════════════════════════════
    public class Admin
    {
        public int Id { get; set; }
        [Required, StringLength(100)] public string Username { get; set; } = "";
        [Required, EmailAddress, StringLength(200)] public string Email { get; set; } = "";
        [Required] public string PasswordHash { get; set; } = "";
        public string? ResetToken { get; set; }
        public DateTime? ResetTokenExpiry { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    // ══════════════════════════════════════════════════════════════
    //  CATEGORY
    // ══════════════════════════════════════════════════════════════
    public class Category
    {
        public int Id { get; set; }
        [Required, StringLength(100)] public string Name { get; set; } = "";
        public string? Description { get; set; }
        public string? IconClass { get; set; }
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }

    // ══════════════════════════════════════════════════════════════
    //  PRODUCT
    // ══════════════════════════════════════════════════════════════
    public class Product
    {
        public int Id { get; set; }
        [Required, StringLength(200)] public string Name { get; set; } = "";
        public string? Description { get; set; }
        [Required, Column(TypeName = "decimal(18,2)")] public decimal Price { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal? DiscountPrice { get; set; }
        public int Stock { get; set; } = 0;
        public string? ImageUrl { get; set; }
        public string? Brand { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;
        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public ICollection<WishListItem> WishListItems { get; set; } = new List<WishListItem>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        [NotMapped] public decimal FinalPrice => DiscountPrice.HasValue && DiscountPrice < Price ? DiscountPrice.Value : Price;
        [NotMapped] public int? DiscountPercent => DiscountPrice.HasValue && DiscountPrice < Price ? (int)Math.Round((1m - DiscountPrice.Value / Price) * 100) : null;
    }

    // ══════════════════════════════════════════════════════════════
    //  CART
    // ══════════════════════════════════════════════════════════════
    public class CartItem
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;
        public DateTime AddedAt { get; set; } = DateTime.UtcNow;
        public Customer Customer { get; set; } = null!;
        public Product Product { get; set; } = null!;
        [NotMapped] public decimal Subtotal => (Product?.FinalPrice ?? 0) * Quantity;
    }

    // ══════════════════════════════════════════════════════════════
    //  WISH LIST
    // ══════════════════════════════════════════════════════════════
    public class WishListItem
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public int ProductId { get; set; }
        public DateTime AddedAt { get; set; } = DateTime.UtcNow;
        public Customer Customer { get; set; } = null!;
        public Product Product { get; set; } = null!;
    }

    // ══════════════════════════════════════════════════════════════
    //  ENUMS
    // ══════════════════════════════════════════════════════════════
    public enum OrderStatus { ToPay, ToShip, ToReceive, ToReview, Completed, ReturnRefund, Cancelled }
    public enum PaymentMethod { Cash, DebitCard, CreditCard, GCash }
    public enum PaymentStatus { Pending, Paid, Failed, Refunded }
    public enum ReturnStatus { Pending, Approved, Rejected, Completed }

    // ══════════════════════════════════════════════════════════════
    //  ORDER
    // ══════════════════════════════════════════════════════════════
    public class Order
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string OrderNumber { get; set; } = Guid.NewGuid().ToString("N")[..10].ToUpper();
        [Column(TypeName = "decimal(18,2)")] public decimal TotalAmount { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.ToPay;
        public PaymentMethod PaymentMethod { get; set; }
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;
        public string? GCashReference { get; set; }
        public string? GCashNumber { get; set; }
        [Required] public string ShippingFullName { get; set; } = "";
        [Required] public string ShippingAddress { get; set; } = "";
        [Required] public string ShippingPhone { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? PaidAt { get; set; }
        public Customer Customer { get; set; } = null!;
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public ICollection<DeliveryTracking> DeliveryTrackings { get; set; } = new List<DeliveryTracking>();
        public Receipt? Receipt { get; set; }
    }

    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal UnitPrice { get; set; }
        public Order Order { get; set; } = null!;
        public Product Product { get; set; } = null!;
        [NotMapped] public decimal Subtotal => UnitPrice * Quantity;
    }

    // ══════════════════════════════════════════════════════════════
    //  DELIVERY TRACKING
    // ══════════════════════════════════════════════════════════════
    public class DeliveryTracking
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        [Required, StringLength(200)] public string Status { get; set; } = "";
        [StringLength(300)] public string? Location { get; set; }
        public string? Notes { get; set; }
        public DateTime TrackingTime { get; set; } = DateTime.UtcNow;
        public Order Order { get; set; } = null!;
    }

    // ══════════════════════════════════════════════════════════════
    //  RECEIPT
    // ══════════════════════════════════════════════════════════════
    public class Receipt
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public string ReceiptNumber { get; set; } = Guid.NewGuid().ToString("N")[..12].ToUpper();
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
        [Column(TypeName = "decimal(18,2)")] public decimal AmountPaid { get; set; }
        public Order Order { get; set; } = null!;
    }

    // ══════════════════════════════════════════════════════════════
    //  REVIEW
    // ══════════════════════════════════════════════════════════════
    public class Review
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public int ProductId { get; set; }
        public int OrderId { get; set; }
        [Range(1, 5)] public int Rating { get; set; }
        [StringLength(1000)] public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Customer Customer { get; set; } = null!;
        public Product Product { get; set; } = null!;
    }

    // ══════════════════════════════════════════════════════════════
    //  RETURN REQUEST
    // ══════════════════════════════════════════════════════════════
    public class ReturnRequest
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int CustomerId { get; set; }
        [Required, StringLength(1000)] public string Reason { get; set; } = "";
        public ReturnStatus Status { get; set; } = ReturnStatus.Pending;
        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ResolvedAt { get; set; }
        public string? AdminNote { get; set; }
        public Order Order { get; set; } = null!;
        public Customer Customer { get; set; } = null!;
    }

    // ══════════════════════════════════════════════════════════════
    //  ENUMS — STAFF
    // ══════════════════════════════════════════════════════════════
    public enum StaffRole
    {
        SuperAdmin,
        HRManager,
        CustomerService,
        Cashier,
        ITSupport,
        SalesAssociate,
        WarehouseStaff,
        DeliveryRider,
        TechnicianRepair
    }

    public enum WorkMode { OnSite, Online, Hybrid }
    public enum ApplicationStatus { Pending, UnderReview, Shortlisted, Rejected, Hired }
    public enum EmploymentStatus { Active, OnLeave, Resigned, Terminated }
    public enum SalaryTxType { Deposit, Withdrawal, Bonus, Deduction }

    // ── NEW: Shift Type ───────────────────────────────────────────
    public enum ShiftType
    {
        Morning,    // 08:00 – 12:00
        Afternoon,  // 13:00 – 17:00
        Evening,    // 18:00 – 22:00
        Overtime    // Beyond regular shift
    }

    // ══════════════════════════════════════════════════════════════
    //  STAFF ACCOUNT
    // ══════════════════════════════════════════════════════════════
    public class StaffAccount
    {
        public int Id { get; set; }
        [Required, StringLength(100)] public string Username { get; set; } = "";
        [Required, EmailAddress] public string Email { get; set; } = "";
        [Required] public string PasswordHash { get; set; } = "";
        [Required] public StaffRole Role { get; set; } = StaffRole.SalesAssociate;
        public StaffRole? PreviousRole { get; set; }
        public DateTime? PromotedAt { get; set; }
        public string? PromotionNote { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal DailySalaryRate { get; set; } = 0;
        [StringLength(200)] public string? FullName { get; set; }
        [StringLength(300)] public string? Department { get; set; }
        public WorkMode WorkMode { get; set; } = WorkMode.OnSite;
        public EmploymentStatus EmploymentStatus { get; set; } = EmploymentStatus.Active;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? StartDate { get; set; }
        public string? AdminNote { get; set; }
        public int? JobApplicationId { get; set; }
        public JobApplication? JobApplication { get; set; }
        public ICollection<StaffDtrEntry> DtrEntries { get; set; } = new List<StaffDtrEntry>();
        public ICollection<StaffSalaryRecord> SalaryRecords { get; set; } = new List<StaffSalaryRecord>();
        [NotMapped] public string DisplayName => !string.IsNullOrEmpty(FullName) ? FullName : Username;
    }

    // ══════════════════════════════════════════════════════════════
    //  JOB APPLICATION
    // ══════════════════════════════════════════════════════════════
    public class JobApplication
    {
        public int Id { get; set; }
        [Required, StringLength(100)] public string FullName { get; set; } = "";
        [Required, EmailAddress] public string Email { get; set; } = "";
        [Required, Phone, StringLength(20)] public string Phone { get; set; } = "";
        [Required] public StaffRole AppliedPosition { get; set; }
        [StringLength(500)] public string? Experience { get; set; }
        [StringLength(2000)] public string? WhyHireYou { get; set; }
        [StringLength(500)] public string? ResumeLink { get; set; }
        public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;
        public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
        public string? AdminNote { get; set; }
        public StaffAccount? StaffAccount { get; set; }
    }

    // ══════════════════════════════════════════════════════════════
    //  DTR — DAILY TIME RECORD
    //  Tracks Morning / Afternoon / Evening / Overtime separately.
    //  Time-In is recorded on Login, Time-Out on Logout.
    // ══════════════════════════════════════════════════════════════
    public class StaffDtrEntry
    {
        public int Id { get; set; }
        public int StaffAccountId { get; set; }

        public DateTime WorkDate { get; set; } = DateTime.UtcNow.Date;

        // ── Which shift this entry belongs to ─────────────────────
        public ShiftType Shift { get; set; } = ShiftType.Morning;

        // ── Morning  (08:00 – 12:00) ──────────────────────────────
        public TimeSpan? MorningTimeIn { get; set; }
        public TimeSpan? MorningTimeOut { get; set; }

        // ── Afternoon  (13:00 – 17:00) ────────────────────────────
        public TimeSpan? AfternoonTimeIn { get; set; }
        public TimeSpan? AfternoonTimeOut { get; set; }

        // ── Evening  (18:00 – 22:00) ──────────────────────────────
        public TimeSpan? EveningTimeIn { get; set; }
        public TimeSpan? EveningTimeOut { get; set; }

        // ── Overtime ──────────────────────────────────────────────
        public TimeSpan? OvertimeTimeIn { get; set; }
        public TimeSpan? OvertimeTimeOut { get; set; }

        // ── Stored total (set by controller) ──────────────────────
        [Column(TypeName = "decimal(5,2)")] public decimal HoursWorked { get; set; } = 0;

        // ── Computed per-shift hours [not stored] ─────────────────
        [NotMapped] public decimal MorningHours => Calc(MorningTimeIn, MorningTimeOut);
        [NotMapped] public decimal AfternoonHours => Calc(AfternoonTimeIn, AfternoonTimeOut);
        [NotMapped] public decimal EveningHours => Calc(EveningTimeIn, EveningTimeOut);
        [NotMapped] public decimal OvertimeHours => Calc(OvertimeTimeIn, OvertimeTimeOut);
        [NotMapped] public decimal TotalHours => MorningHours + AfternoonHours + EveningHours + OvertimeHours;

        // ── Status flags ──────────────────────────────────────────
        public bool IsAbsent { get; set; } = false;
        public bool IsLate { get; set; } = false;
        public bool IsHalfDay { get; set; } = false;

        [StringLength(500)] public string? Notes { get; set; }
        public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

        // ── Navigation ────────────────────────────────────────────
        public StaffAccount StaffAccount { get; set; } = null!;

        // ── Display helpers ───────────────────────────────────────
        [NotMapped] public string MorningInDisplay => Fmt(MorningTimeIn);
        [NotMapped] public string MorningOutDisplay => Fmt(MorningTimeOut);
        [NotMapped] public string AfternoonInDisplay => Fmt(AfternoonTimeIn);
        [NotMapped] public string AfternoonOutDisplay => Fmt(AfternoonTimeOut);
        [NotMapped] public string EveningInDisplay => Fmt(EveningTimeIn);
        [NotMapped] public string EveningOutDisplay => Fmt(EveningTimeOut);
        [NotMapped] public string OvertimeInDisplay => Fmt(OvertimeTimeIn);
        [NotMapped] public string OvertimeOutDisplay => Fmt(OvertimeTimeOut);

        private static decimal Calc(TimeSpan? i, TimeSpan? o)
        {
            if (!i.HasValue || !o.HasValue) return 0;
            var d = o.Value - i.Value;
            return d.TotalMinutes > 0 ? Math.Round((decimal)d.TotalHours, 2) : 0;
        }
        private static string Fmt(TimeSpan? t) =>
            t.HasValue ? DateTime.Today.Add(t.Value).ToString("hh:mm tt") : "—";
    }

    // ══════════════════════════════════════════════════════════════
    //  SALARY RECORD
    // ══════════════════════════════════════════════════════════════
    public class StaffSalaryRecord
    {
        public int Id { get; set; }
        public int StaffAccountId { get; set; }
        public SalaryTxType Type { get; set; } = SalaryTxType.Deposit;
        [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }
        [StringLength(300)] public string? Description { get; set; }
        public DateTime? PeriodStart { get; set; }
        public DateTime? PeriodEnd { get; set; }
        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
        public string? ProcessedBy { get; set; }
        public string? ReferenceNo { get; set; }
        public StaffAccount StaffAccount { get; set; } = null!;
        [NotMapped] public bool IsCredit => Type == SalaryTxType.Deposit || Type == SalaryTxType.Bonus;
    }
}