using ElectronicRepairSystem.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ElectronicRepairSystem.Services;

public static class InvoicePdf
{
    // Builds the e-invoice for an appointment loaded with its Invoice, DeviceModel and Parts.
    public static byte[] Generate(Appointment appointment)
    {
        var invoice = appointment.Invoice!;

        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(text => text.FontSize(10).FontColor(Colors.Grey.Darken4));

            page.Header().Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text("Electronic Repair Workshop").FontSize(18).Bold().FontColor(Colors.Brown.Medium);
                    column.Item().Text("E-Invoice").FontColor(Colors.Grey.Darken1);
                });
                row.ConstantItem(200).AlignRight().Column(column =>
                {
                    column.Item().AlignRight().Text(invoice.Number).FontSize(14).Bold();
                    column.Item().AlignRight().Text($"Issued {invoice.IssuedAt:dd MMM yyyy, h:mm tt}");
                    column.Item().AlignRight().Text($"Appointment #{appointment.AppointmentId}");
                });
            });

            page.Content().PaddingVertical(24).Column(column =>
            {
                column.Spacing(18);

                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(billing =>
                    {
                        billing.Item().Text("Billed to").SemiBold();
                        billing.Item().Text(invoice.BillingName);
                        billing.Item().Text(invoice.BillingEmail);
                        billing.Item().Text(invoice.BillingPhone);
                    });
                    row.RelativeItem().Column(details =>
                    {
                        details.Item().Text("Appointment").SemiBold();
                        details.Item().Text(appointment.DeviceModel.DisplayName);
                        details.Item().Text(appointment.When);
                    });
                });

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.ConstantColumn(110);
                    });
                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderCell).Text("Description").SemiBold();
                        header.Cell().Element(HeaderCell).AlignRight().Text("Amount (RM)").SemiBold();
                    });

                    foreach (var part in appointment.Parts)
                    {
                        table.Cell().Element(BodyCell).Text($"{part.SparePart.PartName} replacement");
                        table.Cell().Element(BodyCell).AlignRight().Text($"{part.UnitPrice:N2}");
                    }
                    if (appointment.IsDiagnosticOnly)
                    {
                        table.Cell().Element(BodyCell).Text("In-store diagnostic (fee charged at the physical store)");
                        table.Cell().Element(BodyCell).AlignRight().Text("0.00");
                    }
                });

                column.Item().AlignRight().Width(220).Column(totals =>
                {
                    totals.Item().Row(row => TotalRow(row, "Subtotal", invoice.SubTotal));
                    totals.Item().Row(row => TotalRow(row, $"Service tax ({Invoice.TaxRate:P0})", invoice.TaxAmount));
                    totals.Item().PaddingTop(4).BorderTop(1).BorderColor(Colors.Grey.Lighten1).PaddingTop(4)
                        .DefaultTextStyle(text => text.Bold().FontSize(12))
                        .Row(row => TotalRow(row, "Total", invoice.GrandTotal));
                });

                var method = invoice.PaymentMethod == PaymentMethod.Card ? "Card" : "Pay at counter";
                var paidOn = invoice.PaymentDate is { } date ? $" on {date:dd MMM yyyy}" : "";
                column.Item().Text($"Payment: {method} - {invoice.PaymentStatus}{paidOn}");
            });

            page.Footer().AlignCenter()
                .Text("This is a computer-generated e-invoice. No signature is required.")
                .FontSize(8).FontColor(Colors.Grey.Medium);
        })).GeneratePdf();
    }

    private static IContainer HeaderCell(IContainer cell) =>
        cell.BorderBottom(1).BorderColor(Colors.Grey.Darken1).PaddingVertical(6);

    private static IContainer BodyCell(IContainer cell) =>
        cell.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(6);

    private static void TotalRow(RowDescriptor row, string label, decimal amount)
    {
        row.RelativeItem().Text(label);
        row.ConstantItem(90).AlignRight().Text($"RM {amount:N2}");
    }
}
