using System.Globalization;
using System.Text;
using FinanceTracker.Api.Data;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Dtos;
using FinanceTracker.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Services;

public interface IExportService
{
    Task<byte[]> ExportCsvAsync(OperationQuery query, CancellationToken ct = default);
}

public class ExportService(AppDbContext db) : IExportService
{
    private const char Separator = ';';

    public async Task<byte[]> ExportCsvAsync(OperationQuery query, CancellationToken ct = default)
    {
        if (!query.From.HasValue || !query.To.HasValue)
            throw new BusinessRuleException("Для экспорта необходимо указать период (from и to).");
        OperationService.ValidateQuery(query);

        var rows = await db.FinancialOperations.AsNoTracking()
            .ApplyFilter(query)
            .OrderBy(o => o.Date).ThenBy(o => o.Id)
            .Select(o => new
            {
                o.Id, o.Date, Account = o.Account.Name, o.Kind,
                Category = o.Category != null ? o.Category.Name : null,
                o.Amount, o.Comment
            })
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(Separator, "Id", "Дата", "Счёт", "Тип", "Категория", "Сумма", "Комментарий"));

        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(Separator,
                r.Id.ToString(CultureInfo.InvariantCulture),
                r.Date.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                Escape(r.Account),
                KindLabel(r.Kind),
                Escape(r.Category),
                r.Amount.ToString("0.00", CultureInfo.InvariantCulture),
                Escape(r.Comment)));
        }

        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        return encoding.GetPreamble().Concat(encoding.GetBytes(sb.ToString())).ToArray();
    }

    private static string KindLabel(OperationKind kind) => kind switch
    {
        OperationKind.Income => "Доход",
        OperationKind.Expense => "Расход",
        OperationKind.TransferOut => "Перевод (списание)",
        OperationKind.TransferIn => "Перевод (зачисление)",
        _ => kind.ToString()
    };

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (value[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
            value = "'" + value;

        if (value.IndexOfAny(new[] { Separator, '"', '\n', '\r' }) >= 0)
            return "\"" + value.Replace("\"", "\"\"") + "\"";

        return value;
    }
}
