namespace JordiAragonZaragoza.Cinema
{
    using Aspire.Hosting;
    using Aspire.Hosting.ApplicationModel;
    using Aspire.Hosting.Dotnet;
    using JordiAragonZaragoza.Cinema.SharedKernel;
    using Microsoft.Extensions.Configuration;

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S1118:Utility classes should not have public constructors", Justification = "Program class should not have a protected constructor or the static keyword because is used for functional and integration test.")]
    public sealed class Program
    {
        public static void Main(string[] args)
        {
            IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

            IResourceBuilder<KurrentDBResource> kurrentdb = builder.AddKurrentDB(Constants.ReservationBusinessModelStore)
                                   .WithImageRegistry("docker.io")
                                   .WithImage(Constants.KurrentDbImage, Constants.KurrentDbArmImageTag);

            _ = !IsSystemTesting(builder)
                ? kurrentdb.WithDataVolume()
                         .WithLifetime(ContainerLifetime.Persistent)
                : kurrentdb.WithContainerRuntimeArgs("--tmpfs", "/var/lib/kurrentdb")
                         .WithLifetime(ContainerLifetime.Session);

            IResourceBuilder<DotnetProjectResource> kurrentdbSeeder = builder.AddDotnetProject(Constants.ReservationWorkerSeeder, "../JordiAragonZaragoza.Cinema.Reservation.Worker.Seeder/JordiAragonZaragoza.Cinema.Reservation.Worker.Seeder.csproj")
                                          .WithReference(kurrentdb)
                                          .WaitFor(kurrentdb);

            IResourceBuilder<PostgresServerResource> postgresServer = builder.AddPostgres(Constants.PostgresServer)
                                        .WithImageTag(Constants.PostgresImageTag)
                                        .WithPgAdmin(pgAdmin => pgAdmin.WithImageTag(Constants.PgAdminTag));

            _ = !IsSystemTesting(builder)
                ? postgresServer.WithDataVolume()
                              .WithLifetime(ContainerLifetime.Persistent)
                : postgresServer.WithContainerRuntimeArgs("--tmpfs", "/var/lib/postgresql")
                              .WithLifetime(ContainerLifetime.Session);

            IResourceBuilder<RedisResource> cache = builder.AddRedis(Constants.RedisCache)
                               .WithImageTag(Constants.RedisImageTag)
                               .WithRedisInsight(redisInsight => redisInsight.WithImageTag(Constants.RedisInsightImageTag));

            _ = !IsSystemTesting(builder)
                ? cache.WithDataVolume()
                     .WithLifetime(ContainerLifetime.Persistent)
                : cache.WithContainerRuntimeArgs("--tmpfs", "/data")
                     .WithLifetime(ContainerLifetime.Session);

            IResourceBuilder<PostgresDatabaseResource> reservationReadModelDb = postgresServer.AddDatabase(Constants.ReservationReadModelStore);

            IResourceBuilder<DotnetProjectResource> reservationWorkerReadModelMigrator = builder.AddDotnetProject(Constants.ReservationWorkerReadModelMigrator, "../JordiAragonZaragoza.Cinema.Reservation.Worker.ReadModelMigrator/JordiAragonZaragoza.Cinema.Reservation.Worker.ReadModelMigrator.csproj")
                                                          .WithReference(reservationReadModelDb)
                                                          .WaitFor(postgresServer);
#pragma warning disable ASPIRECERTIFICATES001
            IResourceBuilder<KeycloakResource> keycloak = builder.AddKeycloak(Constants.Keycloak, 8080)
                                  .WithoutHttpsCertificate()
                                  .WithOtlpExporter()
                                  .WithImageTag(Constants.KeycloakImageTag)
                                  .WithRealmImport("../../containers/keycloak");
#pragma warning restore ASPIRECERTIFICATES001

            _ = !IsSystemTesting(builder)
                ? keycloak.WithDataVolume()
                        .WithLifetime(ContainerLifetime.Persistent)
                : keycloak.WithLifetime(ContainerLifetime.Session);

            IResourceBuilder<DotnetProjectResource> reservationApiCommand = builder.AddDotnetProject(Constants.ReservationApiCommand, "../JordiAragonZaragoza.Cinema.Reservation.Api.Command/JordiAragonZaragoza.Cinema.Reservation.Api.Command.csproj")
                     .WithReference(kurrentdb)
                     .WaitForCompletion(kurrentdbSeeder)
                     .WithReference(reservationReadModelDb)
                     .WaitForCompletion(reservationWorkerReadModelMigrator)
                     .WithReference(cache)
                     .WithKeycloakAuthentication(keycloak);

            IResourceBuilder<DotnetProjectResource> reservationApiQuery = builder.AddDotnetProject(Constants.ReservationApiQuery, "../JordiAragonZaragoza.Cinema.Reservation.Api.Query/JordiAragonZaragoza.Cinema.Reservation.Api.Query.csproj")
                     .WithReference(reservationReadModelDb)
                     .WaitForCompletion(reservationWorkerReadModelMigrator)
                     .WithReference(cache)
                     .WithKeycloakAuthentication(keycloak);

            _ = builder.AddDotnetProject(Constants.ReservationWorkerProjector, "../JordiAragonZaragoza.Cinema.Reservation.Worker.Projector/JordiAragonZaragoza.Cinema.Reservation.Worker.Projector.csproj")
                                          .WithReference(kurrentdb)
                                          .WaitFor(kurrentdb)
                                          .WithReference(reservationReadModelDb)
                                          .WaitForCompletion(reservationWorkerReadModelMigrator)
                                          .WithReference(cache);

            _ = builder.AddDotnetProject(Constants.ReservationWorkerReactor, "../JordiAragonZaragoza.Cinema.Reservation.Worker.Reactor/JordiAragonZaragoza.Cinema.Reservation.Worker.Reactor.csproj")
                     .WithReference(kurrentdb)
                     .WaitForCompletion(kurrentdbSeeder)

                     // TODO: Temporal coupling: Projections required to execute for some batch-job policies.
                     .WithReference(reservationReadModelDb)
                     .WaitForCompletion(reservationWorkerReadModelMigrator)
                     .WithReference(cache);

            _ = builder.AddDotnetProject(Constants.ReservationMcpGateway, "../JordiAragonZaragoza.Cinema.Reservation.Mcp.Gateway/JordiAragonZaragoza.Cinema.Reservation.Mcp.Gateway.csproj")
                     .WithReference(reservationApiQuery)
                     .WaitFor(reservationApiQuery)
                     .WithReference(reservationApiCommand)
                     .WaitFor(reservationApiCommand)
                     .WithKeycloakAuthentication(keycloak);

            builder.Build().Run();
        }

        private static bool IsSystemTesting(IDistributedApplicationBuilder builder)
        {
            return builder.Configuration.GetValue<bool>("IsTesting");
        }
    }
}