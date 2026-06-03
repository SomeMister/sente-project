using ClosedXML.Excel;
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

        settlements.MapGet("/export", async (string? ids, IMediator mediator, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(ids))
                return Results.BadRequest(new { error = "ids parameter is required." });

            var guidIds = new List<Guid>();
            foreach (var part in ids.Split(','))
            {
                if (!Guid.TryParse(part.Trim(), out var guid))
                    return Results.BadRequest(new { error = $"Invalid GUID: '{part.Trim()}'." });
                guidIds.Add(guid);
            }

            var selected = await mediator.Send(new GetSettlementsByIdsQuery(guidIds), ct);

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Settlements");

            ws.Cell(1, 1).Value = "WZ Number";
            ws.Cell(1, 2).Value = "Contractor Email";
            ws.Cell(1, 3).Value = "Amount";
            ws.Cell(1, 4).Value = "Status";
            ws.Cell(1, 5).Value = "Created At";

            for (int i = 0; i < selected.Count; i++)
            {
                var s = selected[i];
                ws.Cell(i + 2, 1).Value = s.WzDocumentNumber;
                ws.Cell(i + 2, 2).Value = s.ContractorEmail;
                ws.Cell(i + 2, 3).Value = (double)s.Amount;
                ws.Cell(i + 2, 4).Value = s.Status;
                ws.Cell(i + 2, 5).Value = s.CreatedAt.ToString("yyyy-MM-dd HH:mm");
            }

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            return Results.File(stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "settlements.xlsx");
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
