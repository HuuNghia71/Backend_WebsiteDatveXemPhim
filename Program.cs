using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._02_Services._02_Implementation;
using Backend_WebsiteDatveXemPhim._03_Repositories._01_Interface;
using Backend_WebsiteDatveXemPhim._03_Repositories._02_Implementation;
using Backend_WebsiteDatveXemPhim._06_Data;
using Backend_WebsiteDatveXemPhim._07_Hubs;
using Backend_WebsiteDatveXemPhim.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ================= DbContext =================
builder.Services.AddDbContext<WebsiteDatVeXemPhimContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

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
builder.Services.AddScoped<ITaiKhoanRepository, TaiKhoanRepository>();
builder.Services.AddScoped<ITheLoaiRepository, TheLoaiRepository>();
builder.Services.AddScoped<IPhimRepository, PhimRepository>();
builder.Services.AddScoped<IPhongChieuRepository, PhongChieuRepository>();
builder.Services.AddScoped<ISuatChieuRepository, SuatChieuRepository>();
builder.Services.AddScoped<ISanPhamRepository, SanPhamRepository>();
builder.Services.AddScoped<IGiuGheRepository, GiuGheRepository>();
builder.Services.AddScoped<IThanhToanRepository, ThanhToanRepository>();
builder.Services.AddScoped<IDonDatVeAdminRepository, DonDatVeAdminRepository>();
builder.Services.AddScoped<IKhachHangPortalRepository, KhachHangPortalRepository>();
builder.Services.AddScoped<IThanhToanAdminRepository, ThanhToanAdminRepository>();
builder.Services.AddScoped<IKhuyenMaiAdminRepository, KhuyenMaiAdminRepository>();
builder.Services.AddScoped<IKhachHangAdminRepository, KhachHangAdminRepository>();
builder.Services.AddScoped<IDanhGiaAdminRepository, DanhGiaAdminRepository>();
builder.Services.AddScoped<IThongKeAdminRepository, ThongKeAdminRepository>();

// ================= Service =================
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITheLoaiService, TheLoaiService>();
builder.Services.AddScoped<IPhimService, PhimService>();
builder.Services.AddScoped<IPhongChieuService, PhongChieuService>();
builder.Services.AddScoped<ISuatChieuService, SuatChieuService>();
builder.Services.AddScoped<ISanPhamService, SanPhamService>();
builder.Services.AddScoped<IGiuGheService, GiuGheService>();
builder.Services.AddScoped<IThanhToanService, ThanhToanService>();
builder.Services.AddScoped<IDonDatVeAdminService, DonDatVeAdminService>();
builder.Services.AddScoped<IKhachHangPortalService, KhachHangPortalService>();
builder.Services.AddScoped<IThanhToanAdminService, ThanhToanAdminService>();
builder.Services.AddScoped<IKhuyenMaiAdminService, KhuyenMaiAdminService>();
builder.Services.AddScoped<IKhachHangAdminService, KhachHangAdminService>();
builder.Services.AddScoped<IDanhGiaAdminService, DanhGiaAdminService>();
builder.Services.AddScoped<IThongKeAdminService, ThongKeAdminService>();
builder.Services.AddHttpClient<MoMoGatewayService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(12);
});
builder.Services.AddHttpClient<GoogleTokenVerifierService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});

// ================= Controller, SignalR & Swagger =================
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddHostedService<ExpiredHoldCleanupBackgroundService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Website Đặt Vé Xem Phim API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập JWT token (chỉ cần dán token, Swagger tự thêm tiền tố Bearer)."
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
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

// ================= Seed dữ liệu mặc định (Tài khoản Admin) =================
await DbSeeder.SeedAdminAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// ================= Static Files (Ảnh poster, sản phẩm, combo...) =================
var uploadsRoot = Path.Combine(app.Environment.ContentRootPath, "wwwroot", "uploads");
Directory.CreateDirectory(Path.Combine(uploadsRoot, "posters"));
Directory.CreateDirectory(Path.Combine(uploadsRoot, "backdrops"));
Directory.CreateDirectory(Path.Combine(uploadsRoot, "products"));
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsRoot),
    RequestPath = "/uploads"
});

app.UseCors("AllowFrontend");

// ================= Middleware Xác thực & Phân quyền =================
// Bắt buộc gọi UseAuthentication trước UseAuthorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<SeatMapHub>("/api/hubs/seat-map");

app.Run();
