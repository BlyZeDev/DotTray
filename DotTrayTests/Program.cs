[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")]
namespace DotTrayTests;

sealed class Program // These tests are mostly written by AI to focus on implementation itself
{
    static async Task Main()
    {
        Console.WriteLine("1: DotTray Tests");
        Console.WriteLine("2: DotTray Direct Tests");
        Console.WriteLine();

        Console.Write("Zahl: ");
        var key = Console.ReadKey();

        Console.WriteLine();
        Console.WriteLine();

        switch (key.KeyChar)
        {
            case '1': await DotTrayTest.TestAsync(); break;
            case '2': await DotTrayDirectTest.TestAsync(); break;
        }
    }
}