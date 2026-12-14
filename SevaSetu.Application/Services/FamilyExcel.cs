using ClosedXML.Excel;
using SevaSetu.Application.Dtos;

namespace SevaSetu.Application.Services;

public static class FamilyExcel
{
    public static byte[] Workbook(FamilyExportDto data)
    {
        using var wb = new XLWorkbook();
        Sheet(wb, "Elders",
            ["Id", "FullName", "Age", "Gender", "Address", "City", "Conditions", "Allergies", "EmergencyContact", "ConsentHealth", "ConsentPhotos"],
            data.Elders.Select(e => new object?[] { e.Id, e.FullName, e.Age, e.Gender, e.Address, e.City, e.Conditions, e.Allergies, e.EmergencyContact, e.ConsentHealth, e.ConsentPhotos }));
        Sheet(wb, "Episodes",
            ["Id", "ElderId", "ElderName", "AgencyId", "PlanTemplate", "PlanNotes", "Active", "StartDate"],
            data.Episodes.Select(e => new object?[] { e.Id, e.ElderId, e.ElderName, e.AgencyId, e.PlanTemplate, e.PlanNotes, e.Active, e.StartDate }));
        Sheet(wb, "CareLogs",
            ["Id", "LogDate", "ComfortScore", "Meals", "Mobility", "Note"],
            data.Logs.Select(l => new object?[] { l.Id, l.LogDate, l.ComfortScore, l.Meals, l.Mobility, l.Note }));
        Sheet(wb, "MAR",
            ["Id", "Drug", "Dose", "ScheduledAt", "Status", "Witness"],
            (data.Mar ?? []).Select(m => new object?[] { m.Id, m.Drug, m.Dose, m.ScheduledAt, m.Status.ToString(), m.WitnessName }));
        Sheet(wb, "Vitals",
            ["Id", "LogDate", "Systolic", "Diastolic", "Pulse", "TempC", "Sugar"],
            (data.Vitals ?? []).Select(v => new object?[] { v.Id, v.LogDate, v.Systolic, v.Diastolic, v.Pulse, v.TempC, v.Sugar }));
        Sheet(wb, "Incidents",
            ["Id", "Kind", "Note", "At"],
            (data.Incidents ?? []).Select(i => new object?[] { i.Id, i.Kind.ToString(), i.Note, i.At }));
        Sheet(wb, "Invoices",
            ["Id", "Number", "Total", "Tax", "Status", "IssuedAt"],
            (data.Invoices ?? []).Select(i => new object?[] { i.Id, i.Number, i.Total, i.Tax, i.PaymentStatus.ToString(), i.IssuedAt }));
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    static void Sheet(XLWorkbook wb, string name, string[] headers, IEnumerable<object?[]> rows)
    {
        var ws = wb.AddWorksheet(name);
        for (var c = 0; c < headers.Length; c++)
            ws.Cell(1, c + 1).Value = headers[c];
        ws.Row(1).Style.Font.Bold = true;
        var r = 2;
        foreach (var row in rows)
        {
            for (var c = 0; c < row.Length; c++)
                ws.Cell(r, c + 1).SetValue(Cell(row[c]));
            r++;
        }
        ws.Columns().AdjustToContents();
    }

    static XLCellValue Cell(object? v) => v switch
    {
        null => Blank.Value,
        string s => s,
        int n => n,
        bool b => b,
        DateTime d => d,
        _ => v.ToString() ?? ""
    };
}
