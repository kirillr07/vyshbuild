using System.Net;
using System.Text;
using Gateway.Clients;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
public class DashboardController(IFileAnalysisClient fileAnalysisClient) : ControllerBase
{
    [HttpGet("/assignments/{assignmentId}/view")]
    public async Task<IActionResult> AssignmentView(string assignmentId, CancellationToken cancellationToken)
    {
        var data = await fileAnalysisClient.GetAssignmentReportsAsync(assignmentId, cancellationToken);
        var rows = new StringBuilder();

        foreach (var r in data.Reports)
        {
            var color = r.IsSuccess ? "#166534;background:#dcfce7" : "#991b1b;background:#fee2e2";
            rows.Append(
                $"<tr><td>{Enc(r.StudentName)}</td>" +
                $"<td><b style='padding:2px 8px;border-radius:4px;color:{color}'>{Enc(r.Status)}</b></td>" +
                $"<td><pre style='margin:0'>{Enc(r.Details)}</pre></td>" +
                $"<td>{r.CheckedAt:yyyy-MM-dd HH:mm:ss} UTC</td>" +
                $"<td><a href='/reports/{r.ReportId}/card'>Карточка</a></td></tr>");
        }

        var html = $"""
            <!DOCTYPE html><html lang="ru"><meta charset="utf-8"><title>{Enc(data.AssignmentId)}</title>
            <body style="font-family:sans-serif;max-width:900px;margin:24px auto">
            <h2>Задание: {Enc(data.AssignmentId)}</h2>
            <p>Всего: {data.TotalSubmissions} | Зелёных: {data.SuccessCount} | Красных: {data.FailedCount}</p>
            <table border="1" cellpadding="8" cellspacing="0" width="100%" style="border-collapse:collapse">
            <tr><th>Студент</th><th>Статус</th><th>Лог</th><th>Время</th><th>Отчёт</th></tr>
            {rows}
            </table></body></html>
            """;

        return Content(html, "text/html; charset=utf-8");
    }

    [HttpGet("/reports/{reportId:guid}/card")]
    public async Task<IActionResult> BuildCard(Guid reportId, CancellationToken cancellationToken)
    {
        var r = await fileAnalysisClient.GetReportByIdAsync(reportId, cancellationToken);
        var color = r.IsSuccess ? "#166534;background:#dcfce7" : "#991b1b;background:#fee2e2";
        var html = $"""
            <!DOCTYPE html><html lang="ru"><meta charset="utf-8"><title>Билд {Enc(r.StudentName)}</title>
            <body style="font-family:sans-serif;max-width:600px;margin:24px auto">
            <div style="border:2px solid #ccc;border-radius:8px;padding:16px">
            <p style="padding:8px;border-radius:4px;font-weight:bold;color:{color}">{Enc(r.Status)}</p>
            <p><b>Студент:</b> {Enc(r.StudentName)}</p>
            <p><b>Задание:</b> {Enc(r.AssignmentId)}</p>
            <p><b>Время:</b> {r.CheckedAt:yyyy-MM-dd HH:mm:ss} UTC</p>
            <p><b>Лог:</b></p>
            <pre style="background:#f3f4f6;padding:10px">{Enc(r.Details)}</pre>
            <a href="/assignments/{Uri.EscapeDataString(r.AssignmentId)}/view">← Назад к сводке</a>
            </div></body></html>
            """;

        return Content(html, "text/html; charset=utf-8");
    }

    private static string Enc(string s) => WebUtility.HtmlEncode(s);
}
