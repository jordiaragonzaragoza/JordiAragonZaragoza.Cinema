namespace JordiAragonZaragoza.Cinema.Reservation.Common.Application
{
    public static class Roles
    {
        /// <summary>Administration of users and access, and destructive operations.</summary>
        public const string Admin = "Admin";

        /// <summary>Cinema operations: showtime lifecycle (schedule, cancel, end).</summary>
        public const string Manager = "Manager";

        /// <summary>Box-office staff: sells and reserves seats on behalf of customers.</summary>
        public const string BoxOffice = "BoxOffice";

        /// <summary>Moviegoer: reserves and purchases seats and manages their own reservations.</summary>
        public const string Customer = "Customer";

        /// <summary>Read-only access.</summary>
        public const string Viewer = "Viewer";

        /// <summary>
        /// Compliance / data protection officer. Required TOGETHER with <see cref="Admin"/>
        /// for irreversible operations on personal data (removing a user).
        /// </summary>
        public const string Compliance = "Compliance";
    }
}
