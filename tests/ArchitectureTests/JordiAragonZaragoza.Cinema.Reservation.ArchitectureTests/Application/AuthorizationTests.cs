namespace JordiAragonZaragoza.Cinema.Reservation.ArchitectureTests.Application
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Runtime.CompilerServices;
    using AwesomeAssertions;
    using JordiAragonZaragoza.Cinema.Reservation.Common.Application;
    using JordiAragonZaragoza.SharedKernel.Application.Attributes;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts.Interfaces;
    using Xunit;

    /// <summary>
    /// Keeps the strings used in [Authorize] consistent with the declared constants and policies,
    /// and guarantees that every command declares how it is authorized.
    /// These tests would be vacuous if the assemblies were not loaded or the constant classes not
    /// detected, so each one also asserts that it actually found something to check.
    /// </summary>
    public sealed class AuthorizationTests
    {
        private const string SolutionAssemblyPrefix = "JordiAragonZaragoza.";
        private const string ReservationAssemblyPrefix = "JordiAragonZaragoza.Cinema.Reservation";

        private static readonly Lazy<IReadOnlyList<Assembly>> SolutionAssemblies = new(LoadSolutionAssemblies);

        [Fact]
        public void AllAuthorizeRolesMustExistInKnownConstants()
        {
            var knownRoles = CollectConstantsFrom(typeof(Roles));
            knownRoles.Should().NotBeEmpty("the Roles constants class must declare at least one role");

            foreach (var attribute in GetDeclaredAuthorizeAttributes())
            {
                foreach (var role in SplitValues(attribute.Roles))
                {
                    knownRoles.Should().Contain(
                        role,
                        $"role '{role}' used in [Authorize] is not declared in Roles constants");
                }
            }
        }

        [Fact]
        public void AllAuthorizePermissionsMustExistInKnownConstants()
        {
            // Constants classes: static classes named '*Permissions' in any Cinema.Reservation assembly.
            // A class with another suffix (for instance a misspelled '*Permisions') is NOT detected.
            var knownPermissions = GetSolutionTypes()
                .Where(type => type.Assembly.GetName().Name!.StartsWith(ReservationAssemblyPrefix, StringComparison.Ordinal))
                .Where(type => type.IsAbstract && type.IsSealed)
                .Where(type => type.Name.EndsWith("Permissions", StringComparison.Ordinal))
                .SelectMany(CollectConstantsFrom)
                .ToHashSet(StringComparer.Ordinal);

            knownPermissions.Should().NotBeEmpty(
                "static classes named '*Permissions' must declare the permission constants (check the class names)");

            foreach (var attribute in GetDeclaredAuthorizeAttributes())
            {
                foreach (var permission in SplitValues(attribute.Permissions))
                {
                    knownPermissions.Should().Contain(
                        permission,
                        $"permission '{permission}' used in [Authorize] is not declared in any *Permissions class");
                }
            }
        }

        [Fact]
        public void AllAuthorizePoliciesMustExistInKnownConstants()
        {
            var knownPolicies = CollectConstantsFrom(typeof(Policies));
            knownPolicies.Should().NotBeEmpty("the Policies constants class must declare at least one policy");

            foreach (var attribute in GetDeclaredAuthorizeAttributes())
            {
                foreach (var policy in SplitValues(attribute.Policies))
                {
                    knownPolicies.Should().Contain(
                        policy,
                        $"policy '{policy}' used in [Authorize] is not declared in Policies constants");
                }
            }
        }

        // PolicyEnforcer throws InvalidOperationException at runtime when a declared policy has no
        // implementation. This catches it at build time (it does not check the DI registration).
        // Limitation: the policy Name is read from an instance created WITHOUT running its constructor,
        // so Name must not depend on injected dependencies (a constant expression is the norm).
        [Fact]
        public void AllAuthorizePoliciesMustHaveAnImplementation()
        {
            var implementedPolicies = GetSolutionTypes()
                .Where(type => type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false })
                .Where(type => typeof(IAuthorizationPolicy).IsAssignableFrom(type))
                .Select(type => ((IAuthorizationPolicy)RuntimeHelpers.GetUninitializedObject(type)).Name)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var attribute in GetDeclaredAuthorizeAttributes())
            {
                foreach (var policy in SplitValues(attribute.Policies))
                {
                    implementedPolicies.Should().Contain(
                        policy,
                        $"policy '{policy}' used in [Authorize] has no IAuthorizationPolicy implementation");
                }
            }
        }

        // A command without any declaration runs for ANY actor, including an External (unauthenticated) one.
        // Forcing one explicit declaration keeps the default closed for new commands:
        //  - [Authorize]: initiated by a user.
        //  - [SystemInitiated]: dispatched by the system. Alone it is system only; together with [Authorize]
        //    it can be run by the system OR by an authorized user.
        //  - [AllowExternalActor]: public, for instance a registration (invocable without authentication).
        [Fact]
        public void AllCommandsMustDeclareHowTheyAreAuthorized()
        {
            var undeclared = GetCommands()
                .Where(command => !command.GetCustomAttributes<AuthorizeAttribute>().Any())
                .Where(command => !command.GetCustomAttributes<SystemInitiatedAttribute>().Any())
                .Where(command => !command.GetCustomAttributes<AllowExternalActorAttribute>().Any())
                .Select(command => command.FullName)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            undeclared.Should().BeEmpty(
                "every command must declare [Authorize] (user), [SystemInitiated] (system) or [AllowExternalActor] (public)");
        }

        // [Authorize] always rejects External actors, so a public command can not carry it, and a public command
        // is not a system-only one.
        [Fact]
        public void PublicCommandsMustNotDeclareAnythingElse()
        {
            var contradictory = GetCommands()
                .Where(command => command.GetCustomAttributes<AllowExternalActorAttribute>().Any())
                .Where(command => command.GetCustomAttributes<AuthorizeAttribute>().Any()
                    || command.GetCustomAttributes<SystemInitiatedAttribute>().Any())
                .Select(command => command.FullName)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            contradictory.Should().BeEmpty(
                "a command marked [AllowExternalActor] can not also declare [Authorize] or [SystemInitiated]");
        }

        // A command that carries a target scope (tenant plus partition or cinema) changes who can do what over it.
        // Without IAccessAdministrationRequest nothing checks that the scope is inside the one of the caller, and
        // an administrator of one cinema could grant themselves access over the whole tenant.
        [Fact]
        public void CommandsThatTargetAScopeMustBeAccessAdministrationRequests()
        {
            var offenders = GetCommands()
                .Where(command => HasProperty(command, "TenantId")
                    && (HasProperty(command, "PartitionId") || HasProperty(command, "CinemaId")))
                .Where(command => !typeof(IAccessAdministrationRequest).IsAssignableFrom(command))
                .Select(command => command.FullName)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            offenders.Should().BeEmpty(
                "a command that targets a scope must implement IAccessAdministrationRequest so its scope and what it grants are checked");
        }

        private static bool HasProperty(Type type, string name)
            => type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance) is not null;

        private static List<Type> GetCommands()
        {
            var commands = GetSolutionTypes()
                .Where(type => type is { IsClass: true, IsAbstract: false })
                .Where(type => type.GetInterfaces().Any(IsCommandInterface))
                .ToList();

            commands.Should().NotBeEmpty("no command was found: the solution assemblies were probably not loaded");

            return commands;
        }

        private static bool IsCommandInterface(Type type)
            => type.Name == "ICommand" || type.Name.StartsWith("ICommand`", StringComparison.Ordinal);

        private static List<AuthorizeAttribute> GetDeclaredAuthorizeAttributes()
        {
            var attributes = GetSolutionTypes()
                .SelectMany(type => type.GetCustomAttributes<AuthorizeAttribute>())
                .ToList();

            attributes.Should().NotBeEmpty("no [Authorize] attribute was found: the solution assemblies were probably not loaded");

            return attributes;
        }

        private static string[] SplitValues(string? commaSeparated)
            => commaSeparated?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];

        private static HashSet<string> CollectConstantsFrom(Type type)
            => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                .Select(field => (string)field.GetRawConstantValue()!)
                .ToHashSet(StringComparer.Ordinal);

        private static IEnumerable<Type> GetSolutionTypes()
            => SolutionAssemblies.Value.SelectMany(GetLoadableTypes);

        private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                return exception.Types.OfType<Type>();
            }
        }

        // AppDomain.GetAssemblies() only returns assemblies already loaded by the runtime, which
        // depends on what previous code touched. Load every solution assembly copied to the output folder.
        private static List<Assembly> LoadSolutionAssemblies()
        {
            var loadedNames = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetName().Name)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var path in Directory.EnumerateFiles(AppContext.BaseDirectory, $"{SolutionAssemblyPrefix}*.dll"))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                if (loadedNames.Contains(name))
                {
                    continue;
                }

                try
                {
                    _ = Assembly.LoadFrom(path);
                    _ = loadedNames.Add(name);
                }
                catch (Exception exception) when (exception is BadImageFormatException or FileLoadException)
                {
                    // Not a managed assembly or not loadable: irrelevant for this check.
                }
            }

            return AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic)
                .Where(assembly => assembly.GetName().Name?.StartsWith(SolutionAssemblyPrefix, StringComparison.Ordinal) == true)
                .ToList();
        }
    }
}
