using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Reporting.Application.Slices.ExportTransactions;

namespace FinanceApp.Reporting.Application.Slices.ExportPreset;

[RequiresRight(Right.View)]
internal sealed record ExportPresetQuery(string Preset, int TaxYear) : IQuery<ExportFile>;
