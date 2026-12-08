using System.Globalization;
using System.Text;
using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Interfaces;
using AgendaNexus.Domain.Entities;
using ClosedXML.Excel;

namespace AgendaNexus.Infrastructure.Exports;

public sealed class ContactExporter : IContactExporter
{
    private const string CsvContentType = "text/csv; charset=utf-8";
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static readonly char[] FormulaTriggerChars = ['=', '+', '-', '@', '\t', '\r'];
    private static readonly TimeZoneInfo BrasiliaTimeZone = ResolveBrasiliaTimeZone();

    public ExportFileResult ExportToCsv(IReadOnlyCollection<Contact> contacts)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Nome;E-mail;Telefone;WhatsApp;Status;Criado em;Atualizado em");

        foreach (var contact in contacts)
        {
            sb.Append(EscapeCsvField(contact.Name)).Append(';');
            sb.Append(EscapeCsvField(contact.Email)).Append(';');
            sb.Append(EscapeCsvField(FormatBrazilianPhone(contact.Phone))).Append(';');
            sb.Append(contact.HasWhatsApp ? "Sim" : "Não").Append(';');
            sb.Append(contact.IsActive ? "Ativo" : "Inativo").Append(';');
            sb.Append(FormatDateTime(contact.CreatedAt)).Append(';');
            sb.AppendLine(FormatDateTime(contact.UpdatedAt));
        }

        // UTF-8 com BOM para abertura direta no Excel em pt-BR sem quebrar acentuação
        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var bytes = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, bytes, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, bytes, preamble.Length, body.Length);

        var fileName = $"contatos-{GetTimestampSuffix()}.csv";
        return new ExportFileResult(bytes, CsvContentType, fileName);
    }

    public ExportFileResult ExportToExcel(IReadOnlyCollection<Contact> contacts)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Contatos");

        var headers = new[] { "Nome", "E-mail", "Telefone", "WhatsApp", "Status", "Criado em", "Atualizado em" };
        for (var col = 0; col < headers.Length; col++)
        {
            var cell = worksheet.Cell(1, col + 1);
            cell.Value = headers[col];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#312E81");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }

        worksheet.Row(1).Height = 26;

        var rowIndex = 2;
        foreach (var contact in contacts)
        {
            worksheet.Cell(rowIndex, 1).Value = SanitizeSpreadsheetText(contact.Name);
            worksheet.Cell(rowIndex, 2).Value = SanitizeSpreadsheetText(contact.Email);
            worksheet.Cell(rowIndex, 3).Value = FormatBrazilianPhone(contact.Phone);
            worksheet.Cell(rowIndex, 4).Value = contact.HasWhatsApp ? "Sim" : "Não";
            worksheet.Cell(rowIndex, 5).Value = contact.IsActive ? "Ativo" : "Inativo";
            worksheet.Cell(rowIndex, 6).Value = FormatDateTime(contact.CreatedAt);
            worksheet.Cell(rowIndex, 7).Value = FormatDateTime(contact.UpdatedAt);

            if (rowIndex % 2 == 1)
            {
                worksheet.Range(rowIndex, 1, rowIndex, headers.Length).Style.Fill.BackgroundColor =
                    XLColor.FromHtml("#F8FAFC");
            }

            rowIndex++;
        }

        var lastRow = Math.Max(1, rowIndex - 1);
        var tableRange = worksheet.Range(1, 1, lastRow, headers.Length);
        tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        tableRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");
        tableRange.Style.Border.InsideBorder = XLBorderStyleValues.Hair;
        tableRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#E2E8F0");
        tableRange.SetAutoFilter();

        // Larguras explícitas para evitar dependência de fontes do SO em containers Linux
        worksheet.Column(1).Width = 32;
        worksheet.Column(2).Width = 36;
        worksheet.Column(3).Width = 20;
        worksheet.Column(4).Width = 14;
        worksheet.Column(5).Width = 14;
        worksheet.Column(6).Width = 20;
        worksheet.Column(7).Width = 20;

        worksheet.SheetView.FreezeRows(1);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        var fileName = $"contatos-{GetTimestampSuffix()}.xlsx";
        return new ExportFileResult(stream.ToArray(), ExcelContentType, fileName);
    }

    public static string FormatBrazilianPhone(string phone)
    {
        var digits = Contact.NormalizePhone(phone);

        return digits.Length switch
        {
            11 => $"({digits[..2]}) {digits[2..7]}-{digits[7..]}",
            10 => $"({digits[..2]}) {digits[2..6]}-{digits[6..]}",
            _ => phone
        };
    }

    private static string EscapeCsvField(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var sanitized = SanitizeSpreadsheetText(value);
        if (sanitized.Contains(';') || sanitized.Contains('"') || sanitized.Contains('\n') || sanitized.Contains('\r'))
        {
            return $"\"{sanitized.Replace("\"", "\"\"")}\"";
        }

        return sanitized;
    }

    private static string SanitizeSpreadsheetText(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        return FormulaTriggerChars.Contains(value[0]) ? $"'{value}" : value;
    }

    private static string FormatDateTime(DateTime? utcDate)
    {
        if (!utcDate.HasValue)
            return string.Empty;

        var utc = DateTime.SpecifyKind(utcDate.Value, DateTimeKind.Utc);
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, BrasiliaTimeZone);
        return local.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
    }

    private static string GetTimestampSuffix()
    {
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BrasiliaTimeZone);
        return localNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
    }

    private static TimeZoneInfo ResolveBrasiliaTimeZone()
    {
        foreach (var id in new[] { "America/Sao_Paulo", "E. South America Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
                // Tenta próximo identificador conforme SO (Linux/Windows)
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("BRT", TimeSpan.FromHours(-3), "Brasilia", "Brasilia");
    }
}
