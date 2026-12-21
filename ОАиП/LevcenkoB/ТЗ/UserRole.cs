namespace TeacherScheduleApp
{
    public enum UserRole
    {
        Manager,
        Admin
    }

    public static class Session
    {
        public const string AdminPin = "0001";

        public static UserRole CurrentRole { get; set; } = UserRole.Manager;
        public static int CurrentManagerId { get; set; } = 0;
        public static string CurrentManagerName { get; set; } = "";

        public static bool IsAdmin => CurrentRole == UserRole.Admin;
        public static bool IsManager => CurrentRole == UserRole.Manager;
    }
}