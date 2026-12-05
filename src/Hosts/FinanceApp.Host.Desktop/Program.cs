using FinanceApp.Host.Desktop;

var completed = await WorkerHost.RunBatchAsync(new ConsoleTray(), CancellationToken.None);
Console.WriteLine($"Completed {completed} jobs.");
