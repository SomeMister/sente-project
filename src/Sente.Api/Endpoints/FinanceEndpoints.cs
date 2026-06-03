using MediatR;
using Sente.Modules.Finance.Application;
using Sente.Modules.Finance.Application.Commands;
using Sente.Modules.Finance.Application.Queries;

namespace Sente.Api.Endpoints;

public static class FinanceEndpoints
{
    public static IEndpointRouteBuilder MapFinanceEndpoints(this IEndpointRouteBuilder app)
    {
        var settlements = app.MapGroup("/api/finance/settlements").WithTags("Finance");

        settlements.MapGet("/", async (IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetSettlementsQuery(), ct)));

        settlements.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            var s = await mediator.Send(new GetSettlementQuery(id), ct);
            return s is null ? Results.NotFound() : Results.Ok(s);
        });

        settlements.MapPost("/{id:guid}/pay", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                await mediator.Send(new MarkSettlementAsPaidCommand(id), ct);
                return Results.NoContent();
            }
            catch (NotFoundException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Results.UnprocessableEntity(new { error = ex.Message });
            }
        });

        var settings = app.MapGroup("/api/finance/settings").WithTags("Finance");

        settings.MapGet("/", async (IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetAppSettingsQuery(), ct)));

        settings.MapPut("/", async (UpdateCreditLimitRequest req, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new UpdateCreditLimitCommand(req.CreditLimit), ct);
            return Results.NoContent();
        });

        return app;
    }
}

public record UpdateCreditLimitRequest(decimal CreditLimit);
