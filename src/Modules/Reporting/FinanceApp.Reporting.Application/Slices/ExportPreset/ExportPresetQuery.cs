using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Reporting.Application.Slices.ExportPreset;

[RequiresRight(Right.View)]
internal sealed record ExportPresetQuery(string Preset, int TaxYear) : IQuery<PresetFile>;

internal sealed record PresetFile(byte[] Content, string FileName);
