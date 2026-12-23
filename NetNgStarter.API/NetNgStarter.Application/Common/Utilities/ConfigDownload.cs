using Aspose.Cells;

namespace NetNgStarter.Application.Common.Utilities;

public class ConfigDownload
{
    public bool IsAutoFitColumn { get; set; } = true;
    public bool IsAutoFitRows { get; set; } = true;
    public SaveFormat SaveFormat { get; set; } = SaveFormat.Xlsx;
    public PageOrientationType? PageOrientation { get; set; }
    public PaperSizeType? PaperSize { get; set; }
    public bool FitToPagesWide { get; set; } = false;
    public int? HeaderRowIndex { get; set; }
    public int? DataStartRowIndex { get; set; }

    public ConfigDownload()
    {
    }

    public ConfigDownload(bool isAutoFitColumn)
    {
        IsAutoFitColumn = isAutoFitColumn;
    }

    public ConfigDownload(SaveFormat saveFormat)
    {
        SaveFormat = saveFormat;
    }

    public ConfigDownload(bool isAutoFitColumn, SaveFormat saveFormat)
    {
        IsAutoFitColumn = isAutoFitColumn;
        SaveFormat = saveFormat;
    }
}
