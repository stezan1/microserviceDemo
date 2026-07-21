var builder = DistributedApplication.CreateBuilder(args);

var sqlServer = builder.AddSqlServer("sql");

var identityDb = sqlServer.AddDatabase("identitydb");
var inventoryDb = sqlServer.AddDatabase("inventorydb");
var productDb = sqlServer.AddDatabase("productdb");
var orderDb = sqlServer.AddDatabase("orderdb");

var rabbitmq = builder.AddRabbitMQ("messaging").WithManagementPlugin();

var productService = builder.AddProject<Projects.ProductService>("productservice")
    .WithReference(rabbitmq)
    .WithReference(productDb);

var orderService = builder.AddProject<Projects.OrderService>("orderservice")
    .WithReference(productService)
    .WithReference(rabbitmq)
    .WithReference(orderDb);

var inventoryService = builder.AddProject<Projects.InventoryService>("inventoryservice")
    .WithReference(rabbitmq)
    .WithReference(inventoryDb);

var identityService = builder.AddProject<Projects.IdentityService>("identityservice")
    .WithReference(identityDb);

var apiGateway = builder.AddProject<Projects.ApiGateway>("apigateway")
    .WithReference(productService)
    .WithReference(orderService)
    .WithReference(identityService);


builder.Build().Run();
