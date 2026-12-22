namespace JordiAragonZaragoza.Cinema.Reservation.User.Application.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Ardalis.Result;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using Microsoft.Extensions.Logging;

    using ExecutionContext = JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces.ExecutionContext;

    public class AuthorizationService : IAuthorizationService
    {
        private readonly UserAuthorizationResolver userAuthorizationResolver;
        private readonly IPolicyEnforcer policyEnforcer;
        private readonly ILogger<AuthorizationService> logger;

        private readonly IExecutionContextService executionContextService;

        public AuthorizationService(
            IExecutionContextService executionContextService,
            UserAuthorizationResolver userAuthorizationResolver,
            IPolicyEnforcer policyEnforcer,
            ILogger<AuthorizationService> logger)
        {
            this.executionContextService = executionContextService ?? throw new ArgumentNullException(nameof(executionContextService));
            this.userAuthorizationResolver = userAuthorizationResolver ?? throw new ArgumentNullException(nameof(userAuthorizationResolver));
            this.policyEnforcer = policyEnforcer ?? throw new ArgumentNullException(nameof(policyEnforcer));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<Result> ValidateScopeAsync(Guid userId, ScopeContext scope, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(scope);

            var authorization = await this.userAuthorizationResolver.ResolveAsync(userId, scope, cancellationToken);
            if (authorization is null)
            {
                this.logger.LogWarning(
                    "User with ID {UserId} has no assignment covering tenant {TenantId}, partition {PartitionId}, and cinema {DomainId}.",
                    userId,
                    scope.TenantId,
                    scope.PartitionId,
                    scope.DomainId);

                return Result.Forbidden("Access denied.");
            }

            return Result.Success();
        }

        public Task<Result> AuthorizeSystemInitiatedAsync(CancellationToken cancellationToken = default)
        {
            var currentContext = this.executionContextService.CurrentContext;
            if (currentContext is null)
            {
                return Task.FromResult(Result.Unauthorized("No execution context."));
            }

            // The executor type is set by the infrastructure (the API middleware always uses Service,
            // the workers use Worker); it never comes from client input. The actor is irrelevant here:
            // a reactor propagates the actor of the original event (usually a user).
            // Not running inside a worker is an expected outcome when the command also declares [Authorize]
            // (a user takes that path), so it is only logged at debug level: the caller decides whether it is a denial.
            if (currentContext.ExecutorType != ExecutorType.Worker)
            {
                this.logger.LogDebug(
                    "Actor {ActorId} is not running inside a worker (executor {Executor} of type {ExecutorType}): the system-initiated path does not apply.",
                    currentContext.ActorId,
                    currentContext.Executor,
                    currentContext.ExecutorType.Name);

                return Task.FromResult(Result.Forbidden("Access denied."));
            }

            return Task.FromResult(Result.Success());
        }

        public async Task<Result> AuthorizeAccessAdministrationAsync(
            IAccessAdministrationRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var currentContext = this.executionContextService.CurrentContext;
            if (currentContext is null)
            {
                return Result.Unauthorized("No user is currently authenticated.");
            }

            // The system is trusted (it is audited through the execution context); any other actor that is not a
            // user can not administer access.
            if (currentContext.ActorType == ActorType.System)
            {
                return Result.Success();
            }

            if (currentContext.ActorType != ActorType.User)
            {
                return Result.Forbidden("Access denied.");
            }

            var userId = currentContext.GetUserActorId();
            var scopeContext = currentContext.ScopeContext;

            var authorization = await this.userAuthorizationResolver.ResolveAsync(userId, scopeContext, cancellationToken);
            if (authorization is null)
            {
                this.logger.LogWarning(
                    "User with ID {UserId} has no assignment covering tenant {TenantId}, partition {PartitionId}, and cinema {DomainId}.",
                    userId,
                    scopeContext.TenantId,
                    scopeContext.PartitionId,
                    scopeContext.DomainId);

                return Result.Forbidden("Access denied.");
            }

            var denial = AccessAdministrationEvaluator.FindDenial(
                scopeContext,
                request.TargetScope,
                authorization.Roles,
                authorization.Permissions,
                request.RolesToGrant,
                request.PermissionsToGrant);

            if (denial is not null)
            {
                this.logger.LogWarning(
                    "User with ID {UserId} can not administer access: {Reason}.",
                    userId,
                    denial);

                return Result.Forbidden("Access denied.");
            }

            return Result.Success();
        }

        public async Task<Result> AuthorizeAsync(
            IReadOnlyCollection<AuthorizationRequirement> requirements,
            Guid? resourceId,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(requirements);

            var currentContext = this.executionContextService.CurrentContext;
            if (currentContext is null)
            {
                return Result.Unauthorized("No user is currently authenticated.");
            }

            return currentContext.ActorType switch
            {
                var t when t == ActorType.User
                    => await this.AuthorizeUserAsync(
                        currentContext,
                        requirements,
                        resourceId,
                        cancellationToken),

                // System/Worker: Internally initiated action.
                // The actor is your own system reacting to an event or executing
                // a scheduled task — it is trusted because the action is audited
                // completely via ExecutionContext
                var t when t == ActorType.System
                    => Result.Success(),

                // External: Call from outside the platform without a JWT.
                // Only arrives here from [AllowAnonymous] endpoints (webhooks, registration).
                // These endpoints should NOT be decorated with [Authorize] — if they arrive here,
                // it's an endpoint configuration error, not a legitimate use case.
                var t when t == ActorType.External
                    => Result.Forbidden(
                        "External actors cannot invoke operations that require " +
                        "authorization. Endpoints accepting external actors must " +
                        "not declare [Authorize] on their commands/queries."),

                _ => Result.Unauthorized($"Unknown ActorType '{currentContext.ActorType.Name}'."),
            };
        }

        private async Task<Result> AuthorizeUserAsync(
            ExecutionContext currentContext,
            IReadOnlyCollection<AuthorizationRequirement> requirements,
            Guid? resourceId,
            CancellationToken cancellationToken)
        {
            var userId = currentContext.GetUserActorId();
            var scopeContext = currentContext.ScopeContext;

            var authorization = await this.userAuthorizationResolver.ResolveAsync(
                userId, scopeContext, cancellationToken);

            if (authorization is null)
            {
                this.logger.LogWarning(
                    "User with ID {UserId} has no assignment covering tenant {TenantId}, partition {PartitionId}, and cinema {DomainId}.",
                    userId,
                    scopeContext.TenantId,
                    scopeContext.PartitionId,
                    scopeContext.DomainId);

                return Result.Forbidden("Access denied.");
            }

            // One requirement per [Authorize] attribute: all of them must be satisfied (AND).
            foreach (var requirement in requirements)
            {
                var result = await this.EvaluateRequirementAsync(
                    userId,
                    scopeContext,
                    authorization,
                    requirement,
                    resourceId,
                    cancellationToken);

                if (!result.IsSuccess)
                {
                    return result;
                }
            }

            return Result.Success();
        }

        private async Task<Result> EvaluateRequirementAsync(
            Guid userId,
            ScopeContext scopeContext,
            EffectiveAuthorization authorization,
            AuthorizationRequirement requirement,
            Guid? resourceId,
            CancellationToken cancellationToken)
        {
            // Inside one requirement: ALL permissions, ANY of the roles, ALL policies.
            var missingPermissions = requirement.GetMissingPermissions(authorization.Permissions);
            if (missingPermissions.Count > 0)
            {
                this.logger.LogWarning(
                    "User with ID {UserId} tenant {TenantId}, partition {PartitionId}, and cinema {DomainId} is missing required permissions for taking this action: {MissingPermissions}.",
                    userId,
                    scopeContext.TenantId,
                    scopeContext.PartitionId,
                    scopeContext.DomainId,
                    string.Join(", ", missingPermissions));

                return Result.Forbidden("Access denied.");
            }

            if (!requirement.IsRoleRequirementSatisfied(authorization.Roles))
            {
                this.logger.LogWarning(
                    "User with ID {UserId} tenant {TenantId}, partition {PartitionId}, and cinema {DomainId} holds none of the roles accepted for taking this action: {AcceptedRoles}.",
                    userId,
                    scopeContext.TenantId,
                    scopeContext.PartitionId,
                    scopeContext.DomainId,
                    string.Join(", ", requirement.AnyOfRoles));

                return Result.Forbidden("Access denied.");
            }

            foreach (var policy in requirement.AllOfPolicies)
            {
                var policyResult = await this.policyEnforcer.AuthorizeAsync(
                    policy,
                    userId,
                    authorization.Roles,
                    authorization.Permissions,
                    resourceId,
                    cancellationToken);

                if (!policyResult.IsSuccess)
                {
                    this.logger.LogWarning(
                        "Policy {Policy} denied user with ID {UserId} on tenant {TenantId}, partition {PartitionId}, and cinema {DomainId} with status {Status}.",
                        policy,
                        userId,
                        scopeContext.TenantId,
                        scopeContext.PartitionId,
                        scopeContext.DomainId,
                        policyResult.Status);

                    return policyResult;
                }
            }

            return Result.Success();
        }
    }
}
