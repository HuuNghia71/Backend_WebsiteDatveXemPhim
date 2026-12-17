using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ================= DbContext =================
builder.Services.AddDbContext<WebsiteDatVeXemPhimContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ================= JWT Authentication =================
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Chưa cấu hình 'Jwt:Key' trong appsettings.json.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

builder.Services.AddAuthorization();

// ================= Repository =================
// Đăng ký Repository khi tạo trong 03_Repositories:
// builder.Services.AddScoped<IPhimRepository, PhimRepository>();

// ================= Service =================
// Đăng ký Service khi tạo trong 02_Services:
// builder.Services.AddScoped<IPhimService, PhimService>();

// ================= Controller & Swagger =================
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ================= External =================
// Đăng ký HttpClient cho dịch vụ bên ngoài (nếu có):
// builder.Services.AddHttpClient<IExternalService, ExternalService>(client =>
// {
//     client.BaseAddress = new Uri("https://localhost:7000/");
//     client.Timeout = TimeSpan.FromSeconds(5);
// });

// ================= CORS =================
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:4200", // Angular
                "http://localhost:5173", // Vite (React/Vue)
                "http://localhost:3000"  // Next.js / React
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowFrontend");

// ================= Middleware Xác thực & Phân quyền =================
// Bắt buộc gọi UseAuthentication trước UseAuthorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
