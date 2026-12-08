using System.Text;
using AgendaNexus.Domain.Entities;
using AgendaNexus.Infrastructure.Exports;
using ClosedXML.Excel;
using FluentAssertions;

namespace AgendaNexus.Tests.Infrastructure;

public sealed class ContactExporterTests
{
    private static readonly Guid OwnerUserId = Guid.NewGuid();
    private readonly ContactExporter _exporter = new();

    [Fact]
    public void ExportToCsv_ShouldIncludeUtf8BomHeadersAndFormattedContacts()
    {
        var activeContact = new Contact(OwnerUserId, "Maria Silva", "maria@example.com", "11987654321", hasWhatsApp: true);
        var inactiveContact = new Contact(OwnerUserId, "João; \"Fixo\"", "joao@example.com", "2134567890", hasWhatsApp: false);
        inactiveContact.Deactivate();

        var result = _exporter.ExportToCsv([activeContact, inactiveContact]);

        result.ContentType.Should().Be("text/csv; charset=utf-8");
        result.FileName.Should().StartWith("contatos-").And.EndWith(".csv");

        result.Content.Take(3).Should().Equal(0xEF, 0xBB, 0xBF);

        var text = Encoding.UTF8.GetString(result.Content, 3, result.Content.Length - 3);
        var lines = text.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);

        lines.Should().HaveCount(3);
        lines[0].Should().Be("Nome;E-mail;Telefone;WhatsApp;Status;Criado em;Atualizado em");
        lines[1].Should().Contain("Maria Silva;maria@example.com;(11) 98765-4321;Sim;Ativo;");
        lines[2].Should().Contain("\"João; \"\"Fixo\"\"\";joao@example.com;(21) 3456-7890;Não;Inativo;");
    }

    [Fact]
    public void ExportToCsv_ShouldProtectAgainstCsvFormulaInjection()
    {
        var contact = new Contact(OwnerUserId, "=HYPERLINK(\"http://evil\")", "safe@example.com", "11987654321");

        var result = _exporter.ExportToCsv([contact]);
        var text = Encoding.UTF8.GetString(result.Content, 3, result.Content.Length - 3);

        text.Should().Contain("\"'=HYPERLINK(\"\"http://evil\"\")\"");
    }

    [Fact]
    public void ExportToExcel_ShouldGenerateValidXlsxWorkbookWithHeadersAndRows()
    {
        var contact1 = new Contact(OwnerUserId, "Maria Silva", "maria@example.com", "11987654321", hasWhatsApp: true);
        var contact2 = new Contact(OwnerUserId, "Carlos Souza", "carlos@example.com", "2134567890", hasWhatsApp: false);
        contact2.Deactivate();

        var result = _exporter.ExportToExcel([contact1, contact2]);

        result.ContentType.Should().Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        result.FileName.Should().StartWith("contatos-").And.EndWith(".xlsx");

        using var stream = new MemoryStream(result.Content);
        using var workbook = new XLWorkbook(stream);

        workbook.Worksheets.Should().ContainSingle(ws => ws.Name == "Contatos");
        var ws = workbook.Worksheet("Contatos");

        ws.Cell(1, 1).GetString().Should().Be("Nome");
        ws.Cell(1, 2).GetString().Should().Be("E-mail");
        ws.Cell(1, 3).GetString().Should().Be("Telefone");
        ws.Cell(1, 4).GetString().Should().Be("WhatsApp");
        ws.Cell(1, 5).GetString().Should().Be("Status");

        ws.Cell(2, 1).GetString().Should().Be("Maria Silva");
        ws.Cell(2, 2).GetString().Should().Be("maria@example.com");
        ws.Cell(2, 3).GetString().Should().Be("(11) 98765-4321");
        ws.Cell(2, 4).GetString().Should().Be("Sim");
        ws.Cell(2, 5).GetString().Should().Be("Ativo");

        ws.Cell(3, 1).GetString().Should().Be("Carlos Souza");
        ws.Cell(3, 3).GetString().Should().Be("(21) 3456-7890");
        ws.Cell(3, 4).GetString().Should().Be("Não");
        ws.Cell(3, 5).GetString().Should().Be("Inativo");
    }
}
