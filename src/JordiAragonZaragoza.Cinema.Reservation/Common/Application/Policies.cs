namespace JordiAragonZaragoza.Cinema.Reservation.Common.Application
{
    public static class Policies
    {
        /// <summary>The user owns the reservation (resource) or is an Admin.</summary>
        public const string ReservationOwnerOrAdmin = "ReservationOwnerOrAdmin";

        /// <summary>The target user (resource) is not the current user: nobody removes or revokes themselves.</summary>
        public const string UserNotSelf = "UserNotSelf";
    }
}
