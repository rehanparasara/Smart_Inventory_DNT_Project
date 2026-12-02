using SmartInventory.DataAccess;
using SmartInventory.Filters;
using SmartInventory.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Static access to appsettings.json (shop profile + loyalty rules).
SmartInventory.Common.ConfigAccessor.Current = builder.Configuration;

// ----------------------------------------------------------------------------
// MVC + global session-authorisation filter (every action is protected unless
// it is decorated with [SkipSessionAuthorize])
// ----------------------------------------------------------------------------
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new SessionAuthorizeAttribute());
});

// ----------------------------------------------------------------------------
// Session state: cart, logged-in user identity and role are kept in session
// ----------------------------------------------------------------------------
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".SmartInventory.Session";
});
builder.Services.AddHttpContextAccessor();

// ----------------------------------------------------------------------------
// ADO.NET data-access layer (one Db helper + typed repositories)
// ----------------------------------------------------------------------------
builder.Services.AddScoped<Db>();
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<CategoryRepository>();
builder.Services.AddScoped<SupplierRepository>();
builder.Services.AddScoped<ProductRepository>();
builder.Services.AddScoped<CustomerRepository>();
builder.Services.AddScoped<InvoiceRepository>();
builder.Services.AddScoped<StockRepository>();
builder.Services.AddScoped<ReportRepository>();
builder.Services.AddScoped<DashboardRepository>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();

app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
