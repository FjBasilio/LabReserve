var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
    builder.Services.AddScoped<LabReserve.Repositories.UsuarioRepository>();
    builder.Services.AddScoped<LabReserve.Repositories.RecursoRepository>();
    builder.Services.AddScoped<LabReserve.Repositories.ReservaRepository>();
    builder.Services.AddScoped<LabReserve.Repositories.ReporteRepository>();
    builder.Services.Configure<LabReserve.Models.EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
    builder.Services.AddTransient<LabReserve.Services.IEmailService, LabReserve.Services.EmailService>();
    builder.Services.AddTransient<LabReserve.Data.DbInitializer>();

    builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/Login";
        });

var app = builder.Build();

// Initialize Database
using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<LabReserve.Data.DbInitializer>();
    try { initializer.Initialize(); } catch (Exception ex) { Console.WriteLine("DB Init failed: " + ex.Message); }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
