using ClosedXML.Excel;

namespace FinanceApp.Reporting.Adapters;

internal static class WorkbookFile
{
    public static string Base64(string sheetName, Action<IXLWorksheet> fill)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet(sheetName);
        fill(sheet);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return Convert.ToBase64String(stream.ToArray());
    }
}
