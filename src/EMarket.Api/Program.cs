using EMarket.Api.Infrastructure;
using EMarket.BLL;
using EMarket.BLL.Common;
using EMarket.BLL.Identity;
using EMarket.DAL;
using EMarket.Shared.Constants;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Database and business logic
builder.Services.AddDalModule(builder.Configuration.GetConnectionString("DefaultConnection")!);
builder.Services.AddBll();

// JWT settings
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddScoped<IAccessTokenIssuer, JwtAccessTokenIssuer>();

JwtSettings jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()!;
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep short claim names: sub, role
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = "role"
        };
    });

// Rate limit: 10 tries per minute per IP
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Answer 429 with Retry-After header and a JSON message
    options.OnRejected = async (context, ct) =>
    {
        HttpContext http = context.HttpContext;
        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        TimeSpan retryAfter;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out retryAfter))
        {
            http.Response.Headers["Retry-After"] = ((int)retryAfter.TotalSeconds).ToString();
        }

        await http.Response.WriteAsJsonAsync(new
        {
            message = Messages.TooManyRequests,
            correlationId = http.TraceIdentifier
        }, ct);
    };

    options.AddPolicy("login", context =>
    {
        string ip = "unknown";
        if (context.Connection.RemoteIpAddress != null)
        {
            ip = context.Connection.RemoteIpAddress.ToString();
        }

        return RateLimitPartition.GetFixedWindowLimiter(ip, key => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1)
        });
    });
});

// Email settings and site address
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));
builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("App"));

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Adds the Authorize button
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the access token only"
    });

    // Sends the token with every request
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
    });
});

var app = builder.Build();

// Create the first admin if there is none
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<AdminSeeder>().SeedAsync();
}

// First: catches errors from everything below
app.UseMiddleware<ErrorHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRateLimiter();

app.UseAuthentication();   // who are you
app.UseAuthorization();    // what can you do

app.MapControllers();

app.Run();
