using Aspose.Cells;

namespace NetNgStarter.Application.Common.Utilities;

public static class AsposeUtility
{
    private static volatile bool _licenseAttempted;
    private static volatile bool _isWarmedUp;
    private static readonly object _licenseLock = new();
    private static readonly object _warmupLock = new();

    public static void Install()
    {
        if (_licenseAttempted)
        {
            return;
        }

        lock (_licenseLock)
        {
            if (_licenseAttempted)
            {
                return;
            }

            try
            {
                var filePath = Path.Combine(AppContext.BaseDirectory, "Resources", "Other", "Aspose.Total.lic");
                if (File.Exists(filePath))
                {
                    var cellLicense = new License();
                    cellLicense.SetLicense(filePath);
                }
            }
            catch (Exception)
            {
                // Silently fallback if license is missing or invalid in local dev
            }
            finally
            {
                _licenseAttempted = true;
            }
        }
    }

    /// <summary>
    /// Pre-warms Aspose.Cells, SkiaSharp native assets, Windows font index cache,
    /// and JIT-compiled Excel/PDF rendering pipelines once on application startup.
    /// Eliminates the 4-5s cold-start lag on the first user export request.
    /// </summary>
    public static void WarmUp()
    {
        if (_isWarmedUp)
        {
            return;
        }

        lock (_warmupLock)
        {
            if (_isWarmedUp)
            {
                return;
            }

            Install();

            using var workbook = new Workbook();
            var ws = workbook.Worksheets[0];

            // Exercise common NetNgStarter template fonts & Vietnamese Unicode metrics
            var styleTnr = workbook.CreateStyle();
            styleTnr.Font.Name = "Times New Roman";
            styleTnr.Font.Size = 11;
            styleTnr.IsTextWrapped = true;

            var styleCalibri = workbook.CreateStyle();
            styleCalibri.Font.Name = "Calibri";
            styleCalibri.Font.Size = 11;
            styleCalibri.IsTextWrapped = true;

            ws.Cells["A1"].PutValue("NetNgStarter — Điện Nước & Dịch vụ");
            ws.Cells["A1"].SetStyle(styleTnr);
            ws.Cells["B1"].PutValue("&=result.Label");
            ws.Cells["B1"].SetStyle(styleCalibri);

            var designer = new WorkbookDesigner { Workbook = workbook };
            designer.SetDataSource("result", new List<WarmupRow> { new("3,800 đ / kWh") });
            designer.Process();

            ws.AutoFitColumns(0, 1);
            ws.AutoFitRows(new AutoFitterOptions
            {
                AutoFitMergedCellsType = AutoFitMergedCellsType.None
            });

            using (var xlsxStream = new MemoryStream())
            {
                workbook.Save(xlsxStream, SaveFormat.Xlsx);
            }

            using (var pdfStream = new MemoryStream())
            {
                workbook.Save(pdfStream, SaveFormat.Pdf);
            }

            _isWarmedUp = true;
        }
    }

    private sealed record WarmupRow(string Label);
}
