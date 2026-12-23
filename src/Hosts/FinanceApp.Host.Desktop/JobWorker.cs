namespace FinanceApp.Host.Desktop;

public sealed class JobWorker(JobQueue queue, IStatementParser parser, ISlipOcr ocr, IStatementPoster poster, ISlipPoster slips, IOutboxDrain drain, ITray tray)
{
    public async Task<int> PumpAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        tray.Show("Household ledger");
        var done = 0;
        foreach (var job in queue.Due(now))
        {
            try
            {
                var body = job.Kind == "ocr"
                    ? await ocr.ReadAsync(job.Payload, cancellationToken)
                    : await parser.ParseAsync(job.Payload, cancellationToken);
                if (job.Kind == "ocr")
                {
                    await slips.PostAsync(job.IdempotencyKey, body, cancellationToken);
                }
                else
                {
                    await poster.PostAsync(job.IdempotencyKey, body, cancellationToken);
                }

                queue.Complete(job.Id);
                done++;
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidOperationException)
            {
                queue.Retry(job.Id, job.Attempts + 1, now.AddMinutes(job.Attempts + 1), ex.Message);
            }
        }

        await drain.DrainAsync(cancellationToken);
        return done;
    }
}
