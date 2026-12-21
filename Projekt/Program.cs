using Projekt.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddControllers();
builder.Services.AddSingleton<KrajService>();
builder.Services.AddSingleton<UporabnikService>();
builder.Services.AddSingleton<IzletService>();
builder.Services.AddSingleton<PlanService>();
builder.Services.AddSingleton<StroskiIzletaService>();
builder.Services.AddSingleton<SpominiService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapControllers();

app.Run();
