using ClinicApp.Application;
using ClinicApp.Persistence;
using ClinicApp.Shared;
using ClinicApp.Shared.Extensions;
using ClinicApp.Shared.Messaging;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Service Registrations
builder.Services.AddSharedServices(builder.Configuration);
builder.Services.AddRabbitMqMessaging(builder.Configuration);
builder.Services.AddPersistenceServices(builder.Configuration);
builder.Services.AddApplicationServices();
builder.Services.AddVersionExt();

// Swagger with Cem & Furkan branding and hierarchical tags
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Cem & Furkan - ClinicApp API",
        Version = "v1",
        Description = "ClinicApp Modular Monolith API - Developed by Cem & Furkan",
        Contact = new OpenApiContact
        {
            Name = "Cem & Furkan",
            Email = "contact@clinicapp.com"
        }
    });

    // Hierarchical tag groups for Auth module
    options.TagActionsBy(api =>
    {
        if (api.RelativePath?.Contains("/auth/users") == true)
            return new[] { "Auth > Users" };
        if (api.RelativePath?.Contains("/auth/roles") == true)
            return new[] { "Auth > Roles" };
        if (api.RelativePath?.Contains("/auth/groups") == true && !api.RelativePath.Contains("group-"))
            return new[] { "Auth > Groups" };
        if (api.RelativePath?.Contains("/auth/permissions") == true)
            return new[] { "Auth > Permissions" };
        if (api.RelativePath?.Contains("/auth/group-roles") == true)
            return new[] { "Auth > GroupRoles" };
        if (api.RelativePath?.Contains("/auth/group-users") == true)
            return new[] { "Auth > GroupUsers" };
        
        return new[] { api.GroupName ?? "Other" };
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Cem & Furkan - ClinicApp API v1");
        options.DocumentTitle = "Cem & Furkan - ClinicApp API";
    });
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

// API Versioning
var apiVersionSet = app.AddVersionSetExt();

// Map Module Endpoints (Fully Modular)
app.MapAuthModule(apiVersionSet);

app.Run();
