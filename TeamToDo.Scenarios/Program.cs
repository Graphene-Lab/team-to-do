using System.Diagnostics;
using System.Text;
using TeamToDo.Scenarios;

var cases = Cases.All().ToList();
var results = new List<Result>();

Console.WriteLine("Team To Do — suite con tre utenti (A, B, C)");
Console.WriteLine();

foreach (var testCase in cases)
{
    var watch = Stopwatch.StartNew();
    try
    {
        testCase.Run();
        results.Add(new Result(testCase, true, null, watch.Elapsed));
        Console.WriteLine($"PASS  {testCase.Id}  {testCase.Title}");
    }
    catch (Exception exception)
    {
        results.Add(new Result(testCase, false, exception.Message, watch.Elapsed));
        Console.WriteLine($"FAIL  {testCase.Id}  {testCase.Title} — {exception.Message}");
    }
}

var failed = results.Count(x => !x.Passed);
var docs = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "docs"));
Directory.CreateDirectory(docs);
var planPath = Path.Combine(docs, "test-plan.md");
var reportPath = Path.Combine(docs, "test-report.md");
File.WriteAllText(planPath, BuildPlan(cases), new UTF8Encoding(false));
File.WriteAllText(reportPath, BuildReport(results), new UTF8Encoding(false));

Console.WriteLine();
Console.WriteLine($"Totale {results.Count} · passati {results.Count - failed} · falliti {failed}");
Console.WriteLine("Piano:  " + planPath);
Console.WriteLine("Report: " + reportPath);
return failed == 0 ? 0 : 1;

static string BuildPlan(IReadOnlyList<Case> cases)
{
    var text = new StringBuilder();
    text.AppendLine("# Piano dei test — Team To Do");
    text.AppendLine();
    text.AppendLine("Suite eseguibile con tre utenti (A, B, C) collegati a un router in memoria e con un orologio");
    text.AppendLine("controllato dal test. Ogni voce è un controllo autonomo: la suite crea gli utenti, scambia i");
    text.AppendLine("comandi del protocollo e verifica lo stato su tutti i device.");
    text.AppendLine();
    text.AppendLine("Esecuzione:");
    text.AppendLine();
    text.AppendLine("```powershell");
    text.AppendLine("dotnet run --project TeamToDo.Scenarios\\TeamToDo.Scenarios.csproj");
    text.AppendLine("```");
    text.AppendLine();
    text.AppendLine("Il comando rigenera questo piano e il file `test-report.md` con l'esito.");
    text.AppendLine();
    text.AppendLine("| ID | Area | Cosa si verifica |");
    text.AppendLine("|---|---|---|");
    foreach (var testCase in cases)
        text.AppendLine($"| {testCase.Id} | {testCase.Area} | {Escape(testCase.Title)} |");
    return text.ToString();
}

static string BuildReport(IReadOnlyList<Result> results)
{
    var failed = results.Where(x => !x.Passed).ToList();
    var text = new StringBuilder();
    text.AppendLine("# Report dei test — Team To Do");
    text.AppendLine();
    text.AppendLine($"- Data: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
    text.AppendLine($"- Ambiente: {Environment.OSVersion} · .NET {Environment.Version}");
    text.AppendLine($"- Controlli: {results.Count} · passati {results.Count - failed.Count} · falliti {failed.Count}");
    text.AppendLine($"- Esito: {(failed.Count == 0 ? "**superato**" : "**fallito**")}");
    text.AppendLine();
    text.AppendLine("| ID | Area | Cosa si verifica | Esito | Dettaglio |");
    text.AppendLine("|---|---|---|---|---|");
    foreach (var result in results)
        text.AppendLine($"| {result.Case.Id} | {result.Case.Area} | {Escape(result.Case.Title)} | " +
                        $"{(result.Passed ? "✅" : "❌")} | {Escape(result.Detail ?? string.Empty)} |");

    if (failed.Count > 0)
    {
        text.AppendLine();
        text.AppendLine("## Controlli falliti");
        text.AppendLine();
        foreach (var result in failed)
            text.AppendLine($"- **{result.Case.Id}** {result.Case.Title}: {result.Detail}");
    }

    text.AppendLine();
    text.AppendLine("## Note");
    text.AppendLine();
    text.AppendLine("- La suite usa il transport in memoria: verifica il protocollo e il dominio, non la rete.");
    text.AppendLine("- Il server di produzione è stato provato a parte con due istanze reali dell'app (vedi");
    text.AppendLine("  `docs/implementation-matrix.md`).");
    text.AppendLine("- Il tempo del cronometro e le scadenze dipendono dall'orologio del test, quindi sono ripetibili.");
    return text.ToString();
}

static string Escape(string value) => (value ?? string.Empty).Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");

internal sealed record Result(Case Case, bool Passed, string Detail, TimeSpan Duration);
