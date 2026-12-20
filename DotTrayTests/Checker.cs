namespace DotTrayTests;

using System.Diagnostics;

public sealed class Checker
{
    private static readonly Lock ConsoleLock = new Lock();

    private int passed;
    private int failed;
    private int skipped;

    public void Check(string name, Action test)
    {
        try
        {
            test();
            Pass(name);
        }
        catch (Exception ex)
        {
            Fail(name, ex);
        }
    }

    public void Check(string name, bool condition)
    {
        if (condition) Pass(name);
        else Fail(name, "the condition is false");
    }

    public async Task CheckAsync(string name, Func<Task> test)
    {
        try
        {
            await test();
            Pass(name);
        }
        catch (SkipException ex)
        {
            Skip(name, ex.Message);
        }
        catch (Exception ex)
        {
            Fail(name, ex);
        }
    }

    public void Throws<TException>(string name, Action test) where TException : Exception => Check(name, () => ExpectThrows<TException>(test));

    public Task ThrowsAsync<TException>(string name, Func<Task> test) where TException : Exception => CheckAsync(name, () => ExpectThrowsAsync<TException>(test));

    public void Pass(string name)
    {
        Interlocked.Increment(ref passed);
        WriteLine(ConsoleColor.Green, "PASS", name);
    }

    public void Fail(string name, Exception ex) => Fail(name, $"{ex.GetType().Name}: {ex.Message}");

    public void Fail(string name, string reason)
    {
        Interlocked.Increment(ref failed);
        WriteLine(ConsoleColor.Red, "FAIL", $"{name}: {reason}");
    }

    public void Skip(string name, string reason)
    {
        Interlocked.Increment(ref skipped);
        WriteLine(ConsoleColor.Yellow, "SKIP", $"{name}: {reason}");
    }

    public void PrintSummary()
    {
        var failedCount = Volatile.Read(ref failed);
        WriteLine(failedCount == 0 ? ConsoleColor.Green : ConsoleColor.Red, "DONE", $"{Volatile.Read(ref passed)} passed, {failedCount} failed, {Volatile.Read(ref skipped)} skipped");
    }

    public static void Info(string text) => WriteLine(ConsoleColor.DarkGray, "    ", text);

    public static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void SkipIf(bool condition, string reason)
    {
        if (condition) throw new SkipException(reason);
    }

    public static void ExpectThrows<TException>(Action action) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"expected {typeof(TException).Name}, got {ex.GetType().Name}: {ex.Message}");
        }

        throw new InvalidOperationException($"expected {typeof(TException).Name}, nothing was thrown");
    }

    public static async Task ExpectThrowsAsync<TException>(Func<Task> action) where TException : Exception
    {
        try
        {
            await action();
        }
        catch (TException)
        {
            return;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"expected {typeof(TException).Name}, got {ex.GetType().Name}: {ex.Message}");
        }

        throw new InvalidOperationException($"expected {typeof(TException).Name}, nothing was thrown");
    }

    public static bool WaitUntil(Func<bool> condition, TimeSpan timeout)
    {
        var watch = Stopwatch.StartNew();

        while (!condition())
        {
            if (watch.Elapsed > timeout) return false;
            Thread.Sleep(10);
        }

        return true;
    }

    public static bool Near(float actual, float expected) => MathF.Abs(actual - expected) <= 0.01f;

    private static void WriteLine(ConsoleColor color, string label, string text)
    {
        lock (ConsoleLock)
        {
            var previous = Console.ForegroundColor;

            Console.ForegroundColor = color;
            Console.Write($"  {label} ");
            Console.ForegroundColor = previous;
            Console.WriteLine(text);
        }
    }

    private sealed class SkipException : Exception
    {
        public SkipException(string reason) : base(reason) { }
    }
}