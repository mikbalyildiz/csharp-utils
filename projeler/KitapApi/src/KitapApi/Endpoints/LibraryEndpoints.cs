using KitapApi.Data;
using KitapApi.Models;
using KitapApi.Services;

namespace KitapApi.Endpoints;

/// <summary>Maps all HTTP endpoints of the library API.</summary>
public static class LibraryEndpoints
{
    public static IEndpointRouteBuilder MapLibraryEndpoints(this IEndpointRouteBuilder app)
    {
        MapBooks(app.MapGroup("/api/kitaplar"));
        MapMembers(app.MapGroup("/api/uyeler"));
        MapLoans(app.MapGroup("/api/odunc"));
        return app;
    }

    private static void MapBooks(RouteGroupBuilder group)
    {
        group.MapGet("/", (LibraryRepository repo) => Results.Ok(repo.GetBooks()));

        group.MapGet("/{id:int}", (int id, LibraryRepository repo) =>
            repo.GetBook(id) is { } book ? Results.Ok(book) : NotFound($"Kitap bulunamadı: {id}"));

        group.MapPost("/", (KitapIstek request, LibraryRepository repo) =>
        {
            var errors = Validation.Validate(request);
            if (errors.Count > 0) return Results.ValidationProblem(errors);
            var book = repo.AddBook(request);
            return Results.Created($"/api/kitaplar/{book.Id}", book);
        });

        group.MapPut("/{id:int}", (int id, KitapIstek request, LibraryRepository repo) =>
        {
            var errors = Validation.Validate(request);
            if (errors.Count > 0) return Results.ValidationProblem(errors);
            return repo.UpdateBook(id, request) is { } book ? Results.Ok(book) : NotFound($"Kitap bulunamadı: {id}");
        });

        group.MapDelete("/{id:int}", (int id, LibraryRepository repo) =>
        {
            try
            {
                return repo.DeleteBook(id) ? Results.NoContent() : NotFound($"Kitap bulunamadı: {id}");
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        });
    }

    private static void MapMembers(RouteGroupBuilder group)
    {
        group.MapGet("/", (LibraryRepository repo) => Results.Ok(repo.GetMembers()));

        group.MapGet("/{id:int}", (int id, LibraryRepository repo) =>
            repo.GetMember(id) is { } member ? Results.Ok(member) : NotFound($"Üye bulunamadı: {id}"));

        group.MapPost("/", (UyeIstek request, LibraryRepository repo) =>
        {
            var errors = Validation.Validate(request);
            if (errors.Count > 0) return Results.ValidationProblem(errors);
            var member = repo.AddMember(request);
            return Results.Created($"/api/uyeler/{member.Id}", member);
        });

        group.MapPut("/{id:int}", (int id, UyeIstek request, LibraryRepository repo) =>
        {
            var errors = Validation.Validate(request);
            if (errors.Count > 0) return Results.ValidationProblem(errors);
            return repo.UpdateMember(id, request) is { } member ? Results.Ok(member) : NotFound($"Üye bulunamadı: {id}");
        });

        group.MapDelete("/{id:int}", (int id, LibraryRepository repo) =>
        {
            try
            {
                return repo.DeleteMember(id) ? Results.NoContent() : NotFound($"Üye bulunamadı: {id}");
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        });
    }

    private static void MapLoans(RouteGroupBuilder group)
    {
        group.MapGet("/", (LibraryRepository repo) => Results.Ok(repo.GetLoans()));

        group.MapPost("/", (OduncIstek request, LibraryRepository repo) =>
        {
            var errors = Validation.Validate(request);
            if (errors.Count > 0) return Results.ValidationProblem(errors);
            var result = repo.Borrow(request.KitapId, request.UyeId);
            return result.Loan is { } loan ? Results.Created($"/api/odunc/{loan.Id}", loan) : ToProblem(result);
        });

        group.MapPost("/{id:int}/iade", (int id, LibraryRepository repo) =>
        {
            var result = repo.Return(id);
            return result.Loan is { } loan ? Results.Ok(loan) : ToProblem(result);
        });
    }

    private static IResult ToProblem(LoanResult result) => result.Error switch
    {
        LoanError.BookNotFound or LoanError.MemberNotFound or LoanError.LoanNotFound => NotFound(result.Detail!),
        LoanError.MemberLimitReached => Results.Problem(result.Detail, statusCode: StatusCodes.Status422UnprocessableEntity, title: "Ödünç limiti aşıldı"),
        _ => Conflict(result.Detail!)
    };

    private static IResult NotFound(string detail) =>
        Results.Problem(detail, statusCode: StatusCodes.Status404NotFound, title: "Kayıt bulunamadı");

    private static IResult Conflict(string detail) =>
        Results.Problem(detail, statusCode: StatusCodes.Status409Conflict, title: "İşlem gerçekleştirilemedi");
}
