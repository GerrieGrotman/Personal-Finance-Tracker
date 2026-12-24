using FinanceApp.BuildingBlocks.Infrastructure;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Contracts.Events;
using FinanceApp.Ledger.Application.Slices.OnClassificationDecided;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Adapters.Slices.AddAccount;
using FinanceApp.Ledger.Adapters.Slices.AddCard;
using FinanceApp.Ledger.Adapters.Slices.DownloadStatement;
using FinanceApp.Ledger.Adapters.Slices.ImportStatement;
using FinanceApp.Ledger.Adapters.Slices.ListStatements;
using FinanceApp.Ledger.Adapters.Slices.ListAccounts;
using FinanceApp.Ledger.Adapters.Slices.ListCards;
using FinanceApp.Ledger.Adapters.Slices.ListStatementGaps;
using FinanceApp.Ledger.Adapters.Slices.ListTransactions;
using FinanceApp.Ledger.Adapters.Slices.RecordBalance;
using FinanceApp.Ledger.Adapters.Slices.RemoveCard;
using FinanceApp.Ledger.Adapters.Slices.ShareAccount;
using FinanceApp.Ledger.Adapters.Slices.GetTransaction;
using FinanceApp.Ledger.Adapters.Slices.SplitTransaction;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.AddAccount;
using FinanceApp.Ledger.Application.Slices.AddCard;
using FinanceApp.Ledger.Application.Slices.DownloadStatement;
using FinanceApp.Ledger.Application.Slices.ImportStatement;
using FinanceApp.Ledger.Application.Slices.ListStatements;
using FinanceApp.Ledger.Application.Slices.ListAccounts;
using FinanceApp.Ledger.Application.Slices.ListCards;
using FinanceApp.Ledger.Application.Slices.ListStatementGaps;
using FinanceApp.Ledger.Application.Slices.ListTransactions;
using FinanceApp.Ledger.Application.Slices.RecordBalance;
using FinanceApp.Ledger.Application.Slices.RemoveCard;
using FinanceApp.Ledger.Application.Slices.ShareAccount;
using FinanceApp.Ledger.Application.Slices.GetTransaction;
using FinanceApp.Ledger.Application.Slices.SplitTransaction;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Ledger.Adapters;

public static class LedgerModule
{
    public static IServiceCollection AddLedgerModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Ledger") ?? "Data Source=finance-ledger.db";
        if (connectionString.Contains("Password=", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Refusing a Ledger connection string that contains a password. Use Azure AD for Azure SQL. Do not commit secrets.");
        }

        services.AddDbContext<LedgerDbContext>(options =>
        {
            if (IsSqlite(connectionString))
            {
                options.UseSqlite(connectionString);
            }
            else
            {
                options.UseSqlServer(SqlServerConnection.Prepare(connectionString), sql =>
                {
                    // The free Azure SQL database pauses when idle and takes up to about a minute to resume.
                    // -2 is the client timeout, including "Connection Timeout Expired ... post-login phase" while it resumes.
                    // EF Core does not retry -2 unless it is listed here.
                    sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: [-2, 40613]);
                    sql.CommandTimeout(60);
                });
            }
        });

        services.AddScoped<IAccountRepository, SqlAccountRepository>();
        services.AddScoped<ICardRepository, SqlCardRepository>();
        services.AddSingleton<INumberProtector, Security.AesGcmNumberProtector>();
        services.AddScoped<ITransactionRepository, SqlTransactionRepository>();
        services.AddScoped<IAccountShareRepository, SqlAccountShareRepository>();
        services.AddScoped<IBalanceSnapshotRepository, SqlBalanceSnapshotRepository>();
        services.AddScoped<IStatementRepository, SqlStatementRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IIntegrationEventOutbox, EfLedgerOutbox>();
        services.AddScoped<ILedgerQueries, EfLedgerQueries>();
        services.AddScoped<IAllocationWriter, SqlAllocationWriter>();
        services.AddScoped<OnClassificationDecidedHandler>();
        services.AddScoped<IClassificationDecidedHandler, ClassificationDecidedConsumer>();
        services.AddScoped<IOutboxMessageHandler, ClassificationDecidedOutboxConsumer>();
        services.AddScoped<IModuleOutbox, LedgerOutboxDrainer>();
        services.AddScoped<IAccountAccessQueries, EfAccountAccessQueries>();
        services.AddScoped<ICommandHandler<AddAccountCommand, AddAccountResult>, AddAccountCommandHandler>();
        services.AddScoped<ICommandHandler<AddCardCommand, AddCardResult>, AddCardCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveCardCommand, RemoveCardResult>, RemoveCardCommandHandler>();
        services.AddScoped<ICommandHandler<ImportStatementCommand, ImportStatementResult>, ImportStatementCommandHandler>();
        services.AddScoped<ICommandHandler<ShareAccountCommand, ShareAccountResult>, ShareAccountCommandHandler>();
        services.AddScoped<ICommandHandler<RecordBalanceCommand, RecordBalanceResult>, RecordBalanceCommandHandler>();
        services.AddScoped<ICommandHandler<SplitTransactionCommand, SplitTransactionResult>, SplitTransactionCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListAccountsQuery, IReadOnlyList<AccountListItemDto>>, ListAccountsQueryHandler>();
        services.AddScoped<IScopedQueryHandler<ListCardsQuery, IReadOnlyList<CardListItemDto>>, ListCardsQueryHandler>();
        services.AddScoped<IScopedQueryHandler<ListTransactionsQuery, IReadOnlyList<TransactionListItemDto>>, ListTransactionsQueryHandler>();
        services.AddScoped<IScopedQueryHandler<GetTransactionQuery, TransactionDetailDto?>, GetTransactionQueryHandler>();
        services.AddScoped<IScopedQueryHandler<ListStatementGapsQuery, IReadOnlyList<StatementGapDto>>, ListStatementGapsQueryHandler>();
        services.AddScoped<IScopedQueryHandler<ListStatementsQuery, IReadOnlyList<StatementListItemDto>>, ListStatementsQueryHandler>();
        services.AddScoped<IScopedQueryHandler<DownloadStatementQuery, DownloadStatementResult?>, DownloadStatementQueryHandler>();
        services.AddScoped<IValidator<AddAccountCommand>, AddAccountValidator>();
        services.AddScoped<IValidator<ListAccountsQuery>, ListAccountsValidator>();
        services.AddScoped<IValidator<AddCardCommand>, AddCardValidator>();
        services.AddScoped<IValidator<RemoveCardCommand>, RemoveCardValidator>();
        services.AddScoped<IValidator<ImportStatementCommand>, ImportStatementValidator>();
        services.AddScoped<IValidator<ListTransactionsQuery>, ListTransactionsValidator>();
        services.AddScoped<IValidator<GetTransactionQuery>, GetTransactionValidator>();
        services.AddScoped<IValidator<ListStatementGapsQuery>, ListStatementGapsValidator>();
        services.AddScoped<IValidator<ListStatementsQuery>, ListStatementsValidator>();
        services.AddScoped<IValidator<DownloadStatementQuery>, DownloadStatementValidator>();
        services.AddScoped<IValidator<ShareAccountCommand>, ShareAccountValidator>();
        services.AddScoped<IValidator<RecordBalanceCommand>, RecordBalanceValidator>();
        services.AddScoped<IValidator<SplitTransactionCommand>, SplitTransactionValidator>();
        services.AddScoped<IValidator<ListCardsQuery>, ListCardsValidator>();
        services.AddScoped<IEndpoint, AddAccountEndpoint>();
        services.AddScoped<IEndpoint, ListAccountsEndpoint>();
        services.AddScoped<IEndpoint, AddCardEndpoint>();
        services.AddScoped<IEndpoint, RemoveCardEndpoint>();
        services.AddScoped<IEndpoint, ListCardsEndpoint>();
        services.AddScoped<IEndpoint, Slices.RevealNumber.RevealAccountNumberEndpoint>();
        services.AddScoped<IEndpoint, Slices.RevealNumber.RevealCardNumberEndpoint>();
        services.AddScoped<IEndpoint, Slices.MatchNumber.MatchNumberEndpoint>();
        services.AddScoped<IEndpoint, ImportStatementEndpoint>();
        services.AddScoped<IEndpoint, ListTransactionsEndpoint>();
        services.AddScoped<IEndpoint, GetTransactionEndpoint>();
        services.AddScoped<IEndpoint, ListStatementGapsEndpoint>();
        services.AddScoped<IEndpoint, ListStatementsEndpoint>();
        services.AddScoped<IEndpoint, DownloadStatementEndpoint>();
        services.AddScoped<IEndpoint, ShareAccountEndpoint>();
        services.AddScoped<IEndpoint, RecordBalanceEndpoint>();
        services.AddScoped<IEndpoint, SplitTransactionEndpoint>();
        return services;
    }

    public static void EnsureCreated(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.EnsureCreated();
    }

    private static bool IsSqlite(string connectionString) =>
        connectionString.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
        && !connectionString.Contains("Server=", StringComparison.OrdinalIgnoreCase);
}
