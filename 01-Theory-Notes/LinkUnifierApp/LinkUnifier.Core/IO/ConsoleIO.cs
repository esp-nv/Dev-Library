namespace LinkUnifier;

public sealed class ConsoleReader : IReader
{
    public string ReadLine() => Console.ReadLine() ?? "";
}

public sealed class ConsoleWriter : IWriter
{
    public void Write(string text) => Console.Write(text);
    public void WriteLine(string text = "") => Console.WriteLine(text);
}
