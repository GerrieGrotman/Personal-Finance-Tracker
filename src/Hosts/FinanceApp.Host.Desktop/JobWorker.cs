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
                if (job.Kind == "ocr")
                {
                    var prepared = await SlipPdfJob.PrepareAsync(job.Payload, ocr, cancellationToken);
                    await slips.PostAsync(job.IdempotencyKey, SlipCaptureJson.FromOcr(prepared.FileId, prepared.OcrText), cancellationToken);
                }
                else
                {
                    var raw = await parser.ParseAsync(job.Payload, cancellationToken);
                    await poster.PostAsync(job.IdempotencyKey, StatementFileAttach.WithOriginal(job.Payload, raw), cancellationToken);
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
