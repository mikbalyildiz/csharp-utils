using KitapApi.Data;
using KitapApi.Endpoints;
using KitapApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    return new LoanPolicy
    {
        LoanDays = config.GetValue("Library:LoanDays", LoanPolicy.DefaultLoanDays),
        MaxActiveLoans = config.GetValue("Library:MaxActiveLoans", LoanPolicy.DefaultMaxActiveLoans),
        DailyLateFee = config.GetValue("Library:DailyLateFee", LoanPolicy.DefaultDailyLateFee)
    };
});
builder.Services.AddSingleton(sp => new LibraryRepository(
    sp.GetRequiredService<IConfiguration>()["Library:DataFile"],
    sp.GetRequiredService<LoanPolicy>(),
    sp.GetRequiredService<TimeProvider>()));

var app = builder.Build();

// Unhandled errors and malformed request bodies are returned as ProblemDetails.
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapLibraryEndpoints();

app.Run();

// Exposed for WebApplicationFactory in integration tests.
public partial class Program;
