using AgendaNexus.Application.DTOs;
using AgendaNexus.Domain.Entities;

namespace AgendaNexus.Application.Interfaces;

public interface IContactExporter
{
    ExportFileResult ExportToCsv(IReadOnlyCollection<Contact> contacts);
    ExportFileResult ExportToExcel(IReadOnlyCollection<Contact> contacts);
}
