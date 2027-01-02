using BepCoSan.ApiChecks;

var stage = args.ElementAtOrDefault(0) ?? "N15";
var baseUrl = args.ElementAtOrDefault(1) ?? "https://localhost:7182";
try
{
    if (stage.Equals("LICH", StringComparison.OrdinalIgnoreCase))
    {
        SchedulerChecks.Run();
        return;
    }
    await using var checks = new ApiChecks(baseUrl);
    await checks.InitializeAsync();
    switch (stage.ToUpperInvariant())
    {
        case "N15": await checks.FridgeAsync(); break;
        case "N16": await checks.ShoppingAsync(); break;
        case "N17": await checks.CookingAsync(); break;
        case "MAM": await checks.MealAsync(); break;
        case "BUOINAU": await checks.CookingSessionAsync(); break;
        case "KHACH": await checks.CustomerAsync(); break;
        default: throw new InvalidOperationException("Unknown check stage.");
    }
    Console.WriteLine($"PASS: {stage} real HTTP/SQL checks completed; fixture cleanup follows.");
}
catch (Exception exception)
{
    // Our assertions identify cases/statuses, never echo request bodies, tokens or passwords.
    Console.Error.WriteLine($"FAIL: {exception.GetType().Name}: {exception.Message}");
    Environment.ExitCode = 1;
}
