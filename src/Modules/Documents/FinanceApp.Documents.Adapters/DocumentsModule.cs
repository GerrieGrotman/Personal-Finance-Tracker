using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Documents.Adapters.Persistence;
using FinanceApp.Documents.Adapters.Slices.AllocateSlipLine;
using FinanceApp.Documents.Adapters.Slices.AttachSlipPages;
using FinanceApp.Documents.Adapters.Slices.CaptureSlip;
using FinanceApp.Documents.Adapters.Slices.ImportSlipReference;
using FinanceApp.Documents.Adapters.Slices.ListSlips;
using FinanceApp.Documents.Adapters.Slices.MatchSlip;
using FinanceApp.Documents.Adapters.Slices.StoreSlipPdf;
using FinanceApp.Documents.Adapters.Slices.SuggestSlipMatches;
using FinanceApp.Documents.Adapters.Storage;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Application.Slices.AllocateSlipLine;
using FinanceApp.Documents.Application.Slices.AttachSlipPages;
using FinanceApp.Documents.Application.Slices.OnTransactionsRecorded;
using FinanceApp.Documents.Application.Slices.CaptureSlip;
using FinanceApp.Documents.Application.Slices.ImportSlipReference;
using FinanceApp.Documents.Application.Slices.ListSlips;
using FinanceApp.Documents.Application.Slices.MatchSlip;
using FinanceApp.Documents.Application.Slices.StoreSlipPdf;
using FinanceApp.Documents.Application.Slices.SuggestSlipMatches;
using FinanceApp.Documents.Contracts;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Documents.Adapters;

public static class DocumentsModule
{
    public static IServiceCollection AddDocumentsModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        if (string.Equals(configuration["Documents:FileStore"], "Drive", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IDocumentFileStore, DriveDocumentFileStore>();
        }
        else if (string.Equals(configuration["Documents:FileStore"], "Local", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IDocumentFileStore, LocalDocumentFileStore>();
        }
        else
        {
            services.AddSingleton<IDocumentFileStore, MemoryDocumentFileStore>();
        }

        services.AddSingleton<IStatementFileStore, StatementFileStore>();

        var connectionString = configuration.GetConnectionString("Documents");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = configuration.GetConnectionString("Ledger");
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Data Source=finance-documents.db";
        }
        if (connectionString.Contains("Password=", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Refusing a Documents connection string that contains a password.");
        }

        services.AddDbContext<DocumentsDbContext>(options =>
        {
            if (connectionString.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
                && !connectionString.Contains("Server=", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlite(connectionString);
            }
            else
            {
                options.UseSqlServer(SqlServerConnection.Prepare(connectionString), sql =>
                {
                    sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: [-2, 40613]);
                    sql.CommandTimeout(60);
                });
            }
        });

        services.AddScoped<SqlSlipStore>();
        services.AddScoped<ISlipStore>(provider => provider.GetRequiredService<SqlSlipStore>());
        services.AddScoped<IDocumentsQueries>(provider => provider.GetRequiredService<SqlSlipStore>());
        services.AddScoped<ICommandHandler<CaptureSlipCommand, CaptureSlipResult>, CaptureSlipCommandHandler>();
        services.AddScoped<ICommandHandler<ImportSlipReferenceCommand, ImportSlipReferenceResult>, ImportSlipReferenceCommandHandler>();
        services.AddScoped<ICommandHandler<AllocateSlipLineCommand, AllocateSlipLineResult>, AllocateSlipLineCommandHandler>();
        services.AddScoped<ICommandHandler<MatchSlipCommand, MatchSlipResult>, MatchSlipCommandHandler>();
        services.AddScoped<ICommandHandler<StoreSlipPdfCommand, StoreSlipPdfResult>, StoreSlipPdfCommandHandler>();
        services.AddScoped<ICommandHandler<AttachSlipPagesCommand, AttachSlipPagesResult>, AttachSlipPagesCommandHandler>();
        services.AddScoped<OnTransactionsRecordedHandler>();
        services.AddScoped<IOutboxMessageHandler, TransactionsRecordedOutboxConsumer>();
        services.AddScoped<IScopedQueryHandler<ListSlipsQuery, IReadOnlyList<SlipListItem>>, ListSlipsQueryHandler>();
        services.AddScoped<IScopedQueryHandler<SuggestSlipMatchesQuery, SuggestSlipMatchesResult>, SuggestSlipMatchesQueryHandler>();
        services.AddScoped<IValidator<CaptureSlipCommand>, CaptureSlipValidator>();
        services.AddScoped<IValidator<ImportSlipReferenceCommand>, ImportSlipReferenceValidator>();
        services.AddScoped<IValidator<AllocateSlipLineCommand>, AllocateSlipLineValidator>();
        services.AddScoped<IValidator<MatchSlipCommand>, MatchSlipValidator>();
        services.AddScoped<IValidator<StoreSlipPdfCommand>, StoreSlipPdfValidator>();
        services.AddScoped<IValidator<AttachSlipPagesCommand>, AttachSlipPagesValidator>();
        services.AddScoped<IValidator<ListSlipsQuery>, ListSlipsValidator>();
        services.AddScoped<IValidator<SuggestSlipMatchesQuery>, SuggestSlipMatchesValidator>();
        services.AddScoped<IEndpoint, CaptureSlipEndpoint>();
        services.AddScoped<IEndpoint, ImportSlipReferenceEndpoint>();
        services.AddScoped<IEndpoint, ListSlipsEndpoint>();
        services.AddScoped<IEndpoint, AllocateSlipLineEndpoint>();
        services.AddScoped<IEndpoint, MatchSlipEndpoint>();
        services.AddScoped<IEndpoint, StoreSlipPdfEndpoint>();
        services.AddScoped<IEndpoint, AttachSlipPagesEndpoint>();
        services.AddScoped<IEndpoint, SuggestSlipMatchesEndpoint>();
        return services;
    }

    public static void EnsureCreated(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<DocumentsDbContext>().Database.EnsureCreated();
    }
}
