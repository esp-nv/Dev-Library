namespace LinkUnifier;

public interface IReader
{
    string ReadLine();
}

public interface IWriter
{
    void Write(string text);
    void WriteLine(string text = "");
}
