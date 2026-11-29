using CarServiceAndRepairManagement.Models;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CarServiceAndRepairManagement.Services;

// QR codes (QRCoder) and the downloadable receipt (QuestPDF). The receipt is built on request from the
// current state of the appointment, so the same button gives the booking receipt and, later, the final one.
public static class PdfService
{
    private const string Ink = "#1E293B", Muted = "#64748B", Hair = "#E2E8F0", Band = "#EFF6FF";

    public static byte[] QrPng(string text, int pixelsPerModule = 10)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(pixelsPerModule);
    }

    // For <img src="...">: the QR embedded in the page, no extra request.
    public static string QrDataUri(string text) => "data:image/png;base64," + Convert.ToBase64String(QrPng(text));

    // Needs Customer, Vehicle.CarModel, ServicePackage, Parts.Part and Payments loaded.
    public static byte[] Receipt(Appointment a) => Document.Create(document => document.Page(page =>
    {
        page.Size(PageSizes.A4);
        page.Margin(40);
        page.DefaultTextStyle(text => text.FontSize(10).FontColor(Ink));

        page.Header().Row(row =>
        {
            row.RelativeItem().Column(column =>
            {
                column.Item().Text(Workshop.Name).FontSize(18).SemiBold();
                column.Item().Text($"{Workshop.AddressLine1}, {Workshop.AddressLine2}").FontSize(9).FontColor(Muted);
                column.Item().Text($"{Workshop.Phone}  |  {Workshop.Email}").FontSize(9).FontColor(Muted);
                column.Item().PaddingTop(16).Text(a.IsCancelled ? "Cancelled booking" : a.IsRepair ? "Repair receipt" : "Service receipt").FontSize(14).SemiBold();
                column.Item().Text($"Reference {a.ReferenceCode}").SemiBold().LetterSpacing(0.05f);
                column.Item().Text($"Issued {DateTime.Now.Stamp()}").FontColor(Muted);
            });
            row.ConstantItem(112).Column(column =>
            {
                column.Item().Width(112).Height(112).Image(QrPng(a.ReferenceCode));
                column.Item().AlignCenter().Text(a.IsCancelled ? "E-Pass no longer valid" : "E-Pass: scan at the service desk").FontSize(7).FontColor(Muted);
            });
        });

        page.Content().PaddingVertical(20).Column(column =>
        {
            column.Spacing(16);

            column.Item().Background(Band).Padding(12).Row(row =>
            {
                Block(row.RelativeItem(), "Customer", a.Customer.FullName, a.Customer.Email, a.Customer.PhoneNumber);
                Block(row.RelativeItem(), "Vehicle", a.Vehicle.CarModel.DisplayName, a.Vehicle.PlateNumber, $"{a.Vehicle.Year}, {a.Vehicle.Color}");
                Block(row.RelativeItem(), "Appointment", a.Title, a.ScheduledAt.Stamp(), $"Status: {a.Status.Label()}");
            });

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn();
                    columns.ConstantColumn(50);
                    columns.ConstantColumn(100);
                });
                table.Header(header =>
                {
                    header.Cell().Element(Head).Text("Description");
                    header.Cell().Element(Head).AlignRight().Text("Qty");
                    header.Cell().Element(Head).AlignRight().Text("Amount");
                });

                Line(table, a.IsRepair ? "Diagnostic fee" : a.ServicePackage!.Name, "1", a.BaseCharge.Rm());
                foreach (var line in a.Parts)
                {
                    var amount = !a.IsRepair ? "Included" : a.InvoiceFinal ? (line.UnitPrice * line.Quantity).Rm() : "Pending";
                    Line(table, line.Part.Name, line.Quantity.ToString(), amount);
                }
                if (a.IsRepair && a.InvoiceFinal) Line(table, "Labour", "", (a.LaborCost ?? 0).Rm());
            });

            column.Item().AlignRight().Width(240).Column(totals =>
            {
                // Same rows as the on-screen bill (_Charges.cshtml).
                if (a.IsCancelled) Total(totals, "Booking cancelled", "-" + a.BaseCharge.Rm());
                Total(totals, "Total charge", a.TotalCharge.Rm(), bold: true);
                var discount = a.IsCancelled ? 0 : a.Payments.Sum(p => p.Discount);
                if (discount > 0) Total(totals, $"Loyalty points ({a.Payments.Sum(p => p.PointsRedeemed)})", "-" + discount.Rm());
                Total(totals, "Paid", a.Payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount).Rm());
                var refunded = a.Payments.Where(p => p.Status == PaymentStatus.Refunded).Sum(p => p.Amount);
                if (refunded > 0) Total(totals, "Refunded", refunded.Rm());
                if (a.AwaitingCounter > 0) Total(totals, "To pay at the counter", a.AwaitingCounter.Rm());
                Total(totals, "Still to pay", (a.BalanceDue + a.AwaitingCounter).Rm(), bold: true);
            });

            if (a.Payments.Count > 0)
            {
                column.Item().Text("Payments").SemiBold();
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(110);
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.ConstantColumn(70);
                        columns.ConstantColumn(80);
                    });
                    foreach (var p in a.Payments.OrderBy(p => p.CreatedAt))
                    {
                        table.Cell().Element(Cell).Text(p.CreatedAt.Stamp());
                        table.Cell().Element(Cell).Text(p.Purpose.Label());
                        table.Cell().Element(Cell).Text(p.Method.Label());
                        table.Cell().Element(Cell).Text(p.Status switch
                        {
                            PaymentStatus.Paid => "Paid",
                            PaymentStatus.Pending => "At counter",
                            PaymentStatus.Refunded => "Refunded",
                            _ => "Called off",
                        });
                        table.Cell().Element(Cell).AlignRight().Text(p.Amount.Rm());
                    }
                });
            }

            if (a.IsRepair && !a.InvoiceFinal)
                column.Item().Text("Parts and labour are added after our technician inspects the car. You will be able to download the final receipt once the invoice is ready.")
                    .FontColor(Muted);
            if (!string.IsNullOrWhiteSpace(a.MechanicNotes))
                column.Item().Column(notes =>
                {
                    notes.Item().Text("Mechanic notes").SemiBold();
                    notes.Item().Text(a.MechanicNotes);
                });
        });

        page.Footer().AlignCenter().Text($"{Workshop.Name}  |  {Workshop.Hours}  |  This receipt was generated by computer and needs no signature.")
            .FontSize(8).FontColor(Muted);
    })).GeneratePdf();

    private static void Block(IContainer container, string label, params string[] lines) => container.Column(column =>
    {
        column.Item().Text(label).FontSize(8).FontColor(Muted);
        column.Item().Text(lines[0]).SemiBold();
        foreach (var line in lines.Skip(1)) column.Item().Text(line);
    });

    private static void Line(TableDescriptor table, string description, string quantity, string amount)
    {
        table.Cell().Element(Cell).Text(description);
        table.Cell().Element(Cell).AlignRight().Text(quantity);
        table.Cell().Element(Cell).AlignRight().Text(amount);
    }

    private static void Total(ColumnDescriptor column, string label, string value, bool bold = false) => column.Item().PaddingVertical(2).Row(row =>
    {
        var left = row.RelativeItem().Text(label);
        var right = row.ConstantItem(110).AlignRight().Text(value);
        if (bold) { left.SemiBold(); right.SemiBold(); }
    });

    private static IContainer Head(IContainer cell) => cell.BorderBottom(1).BorderColor(Ink).PaddingVertical(6).DefaultTextStyle(t => t.SemiBold());

    private static IContainer Cell(IContainer cell) => cell.BorderBottom(1).BorderColor(Hair).PaddingVertical(6);
}
