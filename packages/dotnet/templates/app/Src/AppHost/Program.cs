using AppHost.Extension;

var builder = DistributedApplication.CreateBuilder(args);

// Password of every development account, in appsettings.Development.json
var password = builder.AddParameter("password", secret: true);
var gatewayClientSecret = builder.AddParameter("gateway-client-secret", secret: true);

// Create the containers the applications need
var postgres = builder.AddPostgresContainer(password);
var redis = builder.AddRedisContainer(password);
var rabbitMq = builder.AddRabbitMqContainer(password);
var keycloak = builder.AddKeycloakContainer(password, gatewayClientSecret);

// Create the applications
var migrator = builder.AddMigrator(postgres)
    .WaitFor(postgres);

var api = builder.AddApi(postgres, redis)
    .WaitFor(redis)
    .WaitForStart(keycloak)
    // The API refuses to start on a database that is not up to date
    .WaitForCompletion(migrator);

builder.AddWorker(postgres, redis, rabbitMq)
    .WaitFor(redis)
    .WaitFor(rabbitMq)
    // Same as the API
    .WaitForCompletion(migrator);

var gateway = builder.AddGateway(api, redis, gatewayClientSecret)
    .WaitFor(api)
    .WaitFor(redis)
    .WaitForStart(keycloak);

// Called by the Keycloak container when a session ends: resolved for the container network, not for the browser
keycloak.WithEnvironment(
    name: "BFF_BACKCHANNEL_URL",
    value: ReferenceExpression.Create($"{gateway.GetEndpoint("http")}/bff/backchannel"));

builder.Build().Run();
