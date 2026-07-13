var builder = DistributedApplication.CreateBuilder(args);


var productService =  builder.AddProject<Projects.ProductService>("productservice");
builder.AddProject<Projects.OrderService>("orderservice").WithReference(productService);

builder.Build().Run();
