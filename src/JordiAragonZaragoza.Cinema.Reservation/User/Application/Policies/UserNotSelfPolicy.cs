namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Policies
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Ardalis.Result;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Passes when the resource (the target user) is NOT the current user.
    /// Prevents a user from removing or revoking themselves (e.g. an Admin locking themselves out).
    /// Needs no read model: the resourceId is the target user id.
    /// </summary>
    public sealed class UserNotSelfPolicy : IAuthorizationPolicy
    {
        private readonly ILogger<UserNotSelfPolicy> logger;

        public UserNotSelfPolicy(ILogger<UserNotSelfPolicy> logger)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public string Name => Policies.UserNotSelf;

        public Task<Result> EvaluateAsync(
            Guid currentUserId,
            IReadOnlyCollection<string> currentUserRoles,
            IReadOnlyCollection<string> currentUserPermissions,
            Guid? resourceId,
            CancellationToken cancellationToken = default)
        {
            if (resourceId is null)
            {
                // Fail-closed: without a target there is nothing to compare against.
                this.logger.LogWarning(
                    "Authorization failed for user {UserId} because UserNotSelfPolicy requires a resourceId.",
                    currentUserId);

                return Task.FromResult(Result.Forbidden("Access denied."));
            }

            if (resourceId.Value == currentUserId)
            {
                this.logger.LogWarning(
                    "Authorization failed for user {UserId} on UserNotSelfPolicy because the target is the user itself.",
                    currentUserId);

                return Task.FromResult(Result.Forbidden("Access denied."));
            }

            return Task.FromResult(Result.Success());
        }
    }
}
