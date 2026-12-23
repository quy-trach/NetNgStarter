using System.Collections.Concurrent;
using Aspose.Cells;

namespace NetNgStarter.Application.Common.Utilities;

public static class ExcelUtility
{
    private sealed record CachedTemplate(DateTime LastWriteTimeUtc, byte[] Bytes);
    private static readonly ConcurrentDictionary<string, CachedTemplate> TemplateCache = new(StringComparer.OrdinalIgnoreCase);

    // Limit concurrent Aspose Excel/PDF rendering pipelines to prevent RAM spikes under burst traffic
    private static readonly SemaphoreSlim ExportConcurrencySemaphore = new(initialCount: 3, maxCount: 3);
    private static readonly TimeSpan ExportAcquireTimeout = TimeSpan.FromSeconds(30);
    public static ExcelResult DownloadExcel<T>(
        List<T> data,
        string subPath,
        ConfigDownload? configDownload = null,
        List<Cell>? dataCells = null,
        Dictionary<string, string>? textReplacements = null)
    {
        return GenerateDownload(
            subPath,
            designer => designer.SetDataSource("result", data),
            ws =>
            {
                dataCells?.ForEach(c =>
                {
                    ws.Cells[c.Location].PutValue(c.Value);
                    if (c.IsStyle && c.Style != null)
                    {
                        ws.Cells[c.Location].SetStyle(c.Style);
                    }
                });
                if (textReplacements != null)
                {
                    foreach (var (key, value) in textReplacements)
                    {
                        ws.Replace(key, value ?? string.Empty);
                    }
                }
            },
            configDownload);
    }

    public static ExcelResult DownloadExcel(
        List<Table> dataTable,
        List<Cell> dataCell,
        string subPath,
        ConfigDownload? configDownload = null)
    {
        return GenerateDownload(
            subPath,
            designer => dataTable?.ForEach(t => designer.SetDataSource(t.Root, t.Data)),
            ws => dataCell?.ForEach(c =>
            {
                ws.Cells[c.Location].PutValue(c.Value);
                if (c.IsStyle && c.Style != null)
                {
                    ws.Cells[c.Location].SetStyle(c.Style);
                }
            }),
            configDownload);
    }

    public static ExcelResult DownloadExcel(
        List<Table> dataTable,
        string subPath,
        ConfigDownload? configDownload = null)
        => DownloadExcel(dataTable, [], subPath, configDownload);

    public static ExcelResult DownloadExcel(
        List<Cell> dataCell,
        string subPath,
        ConfigDownload? configDownload = null)
        => DownloadExcel([], dataCell, subPath, configDownload);

    private static ExcelResult GenerateDownload(
        string path,
        Action<WorkbookDesigner>? setSources,
        Action<Worksheet>? setCells,
        ConfigDownload? configDownload)
    {
        var acquired = false;
        try
        {
            AsposeUtility.Install();
            configDownload ??= new ConfigDownload();
            if (!File.Exists(path))
            {
                return ExcelResult.Failure($"Template not found at: {path}");
            }

            acquired = ExportConcurrencySemaphore.Wait(ExportAcquireTimeout);
            if (!acquired)
            {
                return ExcelResult.Failure("Export queue is currently busy. Please try again in a few seconds.");
            }

            using var stream = new MemoryStream();
            var templateBytes = GetTemplateBytes(path);
            using var templateStream = new MemoryStream(templateBytes, writable: false);
            using var workbook = new Workbook(templateStream);
            WorkbookDesigner designer = new() { Workbook = workbook };
            Worksheet ws = designer.Workbook.Worksheets[0];

            setSources?.Invoke(designer);
            designer.Process();

            setCells?.Invoke(ws);

            EnsureTextContentIntegrity(ws, configDownload);

            if (configDownload.IsAutoFitColumn)
            {
                ws.AutoFitColumns(ws.Cells.MinDataColumn, ws.Cells.MaxColumn);
            }

            if (configDownload.IsAutoFitRows)
            {
                var autoFitterOptions = new AutoFitterOptions
                {
                    AutoFitMergedCellsType = AutoFitMergedCellsType.None
                };
                ws.AutoFitRows(autoFitterOptions);

                if (configDownload.HeaderRowIndex.HasValue || configDownload.DataStartRowIndex.HasValue)
                {
                    var startRow = configDownload.HeaderRowIndex ?? configDownload.DataStartRowIndex ?? ws.Cells.MinDataRow;
                    for (int r = startRow; r <= ws.Cells.MaxDataRow; r++)
                    {
                        var row = ws.Cells.Rows[r];
                        if (row.IsBlank) continue;

                        var minHeight = (configDownload.HeaderRowIndex.HasValue && r == configDownload.HeaderRowIndex.Value) ? 28.0 : 22.0;
                        if (row.Height < minHeight)
                        {
                            row.Height = minHeight;
                        }
                    }
                }
            }

            if (configDownload.SaveFormat == SaveFormat.Pdf)
            {
                ws.PageSetup.CenterHorizontally = true;

                if (configDownload.PageOrientation.HasValue)
                {
                    ws.PageSetup.Orientation = configDownload.PageOrientation.Value;
                }

                if (configDownload.PaperSize.HasValue)
                {
                    ws.PageSetup.PaperSize = configDownload.PaperSize.Value;
                }

                if (configDownload.FitToPagesWide)
                {
                    ws.PageSetup.FitToPagesWide = 1;
                    ws.PageSetup.FitToPagesTall = 0;
                }
            }

            // Xóa triệt để các sheet Evaluation Warning hoặc sheet phụ thừa để PDF không bị thêm trang bản quyền
            for (int i = designer.Workbook.Worksheets.Count - 1; i >= 0; i--)
            {
                var sheet = designer.Workbook.Worksheets[i];
                if (sheet.Name.Equals("Evaluation Warning", StringComparison.OrdinalIgnoreCase) ||
                    sheet.Name.Contains("Evaluation", StringComparison.OrdinalIgnoreCase) ||
                    sheet.Name.Contains("Warning", StringComparison.OrdinalIgnoreCase))
                {
                    designer.Workbook.Worksheets.RemoveAt(i);
                }
            }

            designer.Workbook.Save(stream, configDownload.SaveFormat);
            return ExcelResult.Success(stream.ToArray());
        }
        catch (Exception ex)
        {
            return ExcelResult.Failure(ex.InnerException?.Message ?? ex.Message);
        }
        finally
        {
            if (acquired)
            {
                ExportConcurrencySemaphore.Release();
            }
        }
    }

    private static byte[] GetTemplateBytes(string path)
    {
        var lastWriteUtc = File.GetLastWriteTimeUtc(path);
        if (TemplateCache.TryGetValue(path, out var cached) && cached.LastWriteTimeUtc == lastWriteUtc)
        {
            return cached.Bytes;
        }

        var bytes = File.ReadAllBytes(path);
        TemplateCache[path] = new CachedTemplate(lastWriteUtc, bytes);
        return bytes;
    }

    private static void EnsureTextContentIntegrity(Worksheet ws, ConfigDownload configDownload)
    {
        var dataStartRow = configDownload.DataStartRowIndex ?? ws.Cells.MinDataRow;

        // 1. Auto-widen narrow columns when long text values are present (skips merged cells)
        if (configDownload.IsAutoFitColumn)
        {
            for (int c = ws.Cells.MinDataColumn; c <= ws.Cells.MaxDataColumn; c++)
            {
                int maxLen = 0;
                for (int r = dataStartRow; r <= ws.Cells.MaxDataRow; r++)
                {
                    var cell = ws.Cells[r, c];
                    if (cell.IsMerged) continue;

                    var val = cell.StringValue;
                    if (!string.IsNullOrEmpty(val) && val.Length > maxLen)
                    {
                        maxLen = val.Length;
                    }
                }

                if (maxLen > 25 && ws.Cells.Columns[c].Width < 30)
                {
                    ws.Cells.Columns[c].Width = Math.Min(maxLen + 2, 42);
                }
            }
        }

        // 2. Enable text wrapping on non-merged data cells to prevent overflow
        if (configDownload.IsAutoFitColumn || configDownload.IsAutoFitRows)
        {
            for (int r = dataStartRow; r <= ws.Cells.MaxDataRow; r++)
            {
                var row = ws.Cells.Rows[r];
                if (row.IsBlank) continue;

                for (int c = ws.Cells.MinDataColumn; c <= ws.Cells.MaxDataColumn; c++)
                {
                    var cell = ws.Cells[r, c];
                    if (cell.IsMerged) continue;

                    if (!string.IsNullOrEmpty(cell.StringValue))
                    {
                        var style = cell.GetStyle();
                        if (!style.IsTextWrapped)
                        {
                            style.IsTextWrapped = true;
                            cell.SetStyle(style);
                        }
                    }
                }
            }
        }
    }
}

public class ExcelResult
{
    public string? Error { get; set; }
    public bool IsSuccess { get; set; }
    public Worksheet? Ws { get; set; }
    public Worksheet? WsTemp { get; set; }
    public byte[]? Result { get; set; }

    public static ExcelResult Success(Worksheet ws, Worksheet wsTemp) => new() { IsSuccess = true, Ws = ws, WsTemp = wsTemp };
    public static ExcelResult Success(byte[] data) => new() { IsSuccess = true, Result = data };
    public static ExcelResult Failure(string error) => new() { IsSuccess = false, Error = error };
}

public record Cell
{
    public string Location { get; set; }
    public object Value { get; set; }
    public Style? Style { get; set; }
    public bool IsStyle { get; private set; }

    public Cell(string location, object value)
    {
        Location = location;
        Value = value;
        IsStyle = false;
    }

    public Cell(int row, int column, object value)
    {
        Location = CellsHelper.CellIndexToName(row, column);
        Value = value;
        IsStyle = false;
    }

    public Cell(string location, object value, Style style)
    {
        Location = location;
        Value = value;
        Style = style;
        IsStyle = true;
    }

    public Cell(int row, int column, object value, Style style)
    {
        Location = CellsHelper.CellIndexToName(row, column);
        Value = value;
        Style = style;
        IsStyle = true;
    }
}

public record Table(string Root, object Data);
