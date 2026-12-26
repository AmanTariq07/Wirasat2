using System.Globalization;
using System.Net;
using System.Text;

namespace Wirasat.Core.Reports;

public interface IReportWriter
{
    string Extension { get; }
    string Build(CaseResult result);
    void Save(CaseResult result, string path);
}

/// <summary>Shared file handling; subclasses only decide the format.</summary>
public abstract class ReportWriter : IReportWriter
{
    protected const string Disclaimer =
        "Educational tool only. This is not a fatwa or legal advice. Confirm every case with a qualified scholar or lawyer.";

    public abstract string Extension { get; }
    public abstract string Build(CaseResult result);

    public void Save(CaseResult result, string path)
    {
        try
        {
            File.WriteAllText(path, Build(result), new UTF8Encoding(true));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new CaseFileException($"Could not write the report: {ex.Message}", ex);
        }
    }
}

public sealed class CsvReportWriter : ReportWriter
{
    public override string Extension => ".csv";

    public override string Build(CaseResult result)
    {
        var csv = new StringBuilder("Rules,Relation,People,Share each,Rupees each,Reason\r\n");
        var rows = result.Compare();
        for (int i = 0; i < result.Outcomes.Count; i++)
        {
            foreach (var row in rows)
            {
                var cell = row.Cells[i];
                if (cell is null) continue;
                csv.Append(string.Join(",",
                    Quote(result.Outcomes[i].RulesName), Quote(row.Relation), row.Count,
                    Quote(cell.PerPerson.ToString()),
                    cell.AmountEach.ToString("0.00", CultureInfo.InvariantCulture),
                    Quote(cell.Reason)));
                csv.Append("\r\n");
            }
        }
        return csv.ToString();
    }

    private static string Quote(string text) => "\"" + text.Replace("\"", "\"\"") + "\"";
}

public sealed class HtmlReportWriter : ReportWriter
{
    public override string Extension => ".html";

    public override string Build(CaseResult result)
    {
        static string E(string text) => WebUtility.HtmlEncode(text);
        static string Money(decimal value) => value.ToString("N2", CultureInfo.InvariantCulture);
        static string Bar(Fraction share) =>
            $"<div class=\"bar\" style=\"width:{share.Numerator * 100 / share.Denominator}%\"></div>";
        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Wirasat report</title><style>")
            .Append("body{font-family:Segoe UI,Arial,sans-serif;margin:32px;color:#1d2733;background:#fff}")
            .Append("table{border-collapse:collapse;width:100%;margin-bottom:24px}")
            .Append("th,td{border:1px solid #bbb;padding:6px 10px;text-align:left;vertical-align:top}")
            .Append("h1{background:#0f4c46;color:#fff;padding:16px 20px;border-radius:8px}h2{color:#148470}")
            .Append("th{background:#0f4c46;color:#fff}.yes{background:#e5f5e8}.no{background:#eee;color:#666}")
            .Append(".bar{height:6px;background:#148470;border-radius:3px;margin-top:4px}</style></head><body>");

        html.Append($"<h1>{E(result.Case.Name)}</h1>");
        html.Append($"<p>Amount shared among heirs: <b>Rs {Money(result.Estate.Distributable)}</b>")
            .Append($" (will paid: Rs {Money(result.Estate.BequestPaid)})</p>");
        if (result.Estate.Warning is not null) html.Append($"<p>{E(result.Estate.Warning)}</p>");

        var rows = result.Compare();
        for (int i = 0; i < result.Outcomes.Count; i++)
        {
            var outcome = result.Outcomes[i];
            html.Append($"<h2>{E(outcome.RulesName)}</h2>");
            if (outcome.Distribution is null)
            {
                html.Append($"<p>{E(outcome.Error ?? "Not available.")}</p>");
                continue;
            }

            html.Append("<table><tr><th>Relative</th><th>People</th><th>Share each</th><th>Rupees each</th><th>Why</th></tr>");
            foreach (var row in rows)
            {
                var cell = row.Cells[i];
                if (cell is null) continue;
                html.Append($"<tr class=\"{(cell.Inherits ? "yes" : "no")}\"><td>{E(row.Relation)}</td>")
                    .Append($"<td>{row.Count}</td><td>{cell.PerPerson}{Bar(cell.PerPerson)}</td><td>{Money(cell.AmountEach)}</td>")
                    .Append($"<td>{E(cell.Reason)}</td></tr>");
            }
            html.Append("</table>");
            foreach (var note in outcome.Distribution.Notes) html.Append($"<p>{E(note)}</p>");
        }

        html.Append($"<p><i>{E(Disclaimer)}</i></p></body></html>");
        return html.ToString();
    }
}
