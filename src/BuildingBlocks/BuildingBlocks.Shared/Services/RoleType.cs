namespace BuildingBlocks.Shared.Services
{
    public static class RoleType
    {
        public const string AdminRole = "Admin";            // مدير المنصة (ITCODEVANCE)
        public const string HotelAdminRole = "HotelAdmin";  // مالك / مدير الفندق
        public const string EmployeeRole = "Employee";      // موظف الاستقبال والتشغيل
        public const string CustomerRole = "Customer";      // الضيف
        public const string ServiceRole = "Service";        // خدمة داخلية تستدعي أخرى (رمز قصير بـ property_id)

        // أدوار لوحة التحكم - تُستخدم في [Authorize(Roles = RoleType.Staff)]
        public const string Staff = AdminRole + "," + HotelAdminRole + "," + EmployeeRole + "," + ServiceRole;

        // إدارة الفندق نفسه (بياناته وغرفه) - بلا الموظف
        public const string Managers = AdminRole + "," + HotelAdminRole;
    }
}
