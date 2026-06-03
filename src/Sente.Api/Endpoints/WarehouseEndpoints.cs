using ClosedXML.Excel;
using MediatR;
using Microsoft.Data.Sqlite;
using Sente.Modules.Warehouse.Application;
using Sente.Modules.Warehouse.Application.Commands;
using Sente.Modules.Warehouse.Application.Queries;

namespace Sente.Api.Endpoints;

public static class WarehouseEndpoints
{
    public static IEndpointRouteBuilder MapWarehouseEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/wz-documents").WithTags("Warehouse");

        group.MapGet("/", async (IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetWzDocumentsQuery(), ct)));

        group.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            var doc = await mediator.Send(new GetWzDocumentQuery(id), ct);
            return doc is null ? Results.NotFound() : Results.Ok(doc);
        });

        group.MapPost("/", async (CreateWzDocumentRequest req, IMediator mediator, CancellationToken ct) =>
        {
            var id = await mediator.Send(new CreateWzDocumentCommand(req.ContractorEmail), ct);
            return Results.Created($"/api/wz-documents/{id}", new { id });
        });

        group.MapPost("/{id:guid}/items", async (
            Guid id, AddItemRequest req, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                await mediator.Send(new AddWzLineItemCommand(id, req.ProductName, req.UnitPrice, req.Quantity), ct);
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

        group.MapDelete("/{id:guid}/items/{itemId:guid}", async (
            Guid id, Guid itemId, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                await mediator.Send(new RemoveWzLineItemCommand(id, itemId), ct);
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

        group.MapPost("/{id:guid}/approve", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            try
            {
                await mediator.Send(new ApproveWzDocumentCommand(id), ct);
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
            catch (SqliteException)
            {
                return Results.Conflict(new { error = "Document is already being processed. Please retry." });
            }
        });

        group.MapGet("/contractors", async (IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetContractorEmailsQuery(), ct)));

        group.MapGet("/export", async (string? ids, IMediator mediator, CancellationToken ct) =>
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

            var selected = await mediator.Send(new GetWzDocumentsByIdsQuery(guidIds), ct);

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("WZ Documents");

            ws.Cell(1, 1).Value = "Number";
            ws.Cell(1, 2).Value = "Issue Date";
            ws.Cell(1, 3).Value = "Contractor Email";
            ws.Cell(1, 4).Value = "Status";
            ws.Cell(1, 5).Value = "Total Amount";
            ws.Cell(1, 6).Value = "Items Count";

            for (int i = 0; i < selected.Count; i++)
            {
                var d = selected[i];
                ws.Cell(i + 2, 1).Value = d.Number;
                ws.Cell(i + 2, 2).Value = d.IssueDate.ToString("yyyy-MM-dd");
                ws.Cell(i + 2, 3).Value = d.ContractorEmail;
                ws.Cell(i + 2, 4).Value = d.Status;
                ws.Cell(i + 2, 5).Value = (double)d.TotalAmount;
                ws.Cell(i + 2, 6).Value = d.ItemsList.Count;
            }

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            return Results.File(stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "wz-documents.xlsx");
        });

        return app;
    }
}

public record CreateWzDocumentRequest(string ContractorEmail);
public record AddItemRequest(string ProductName, decimal UnitPrice, int Quantity);
