namespace LinkUnifier;

public enum ConfirmAnswer
{
    Yes,
    No,
    BackToSession
}

public static class UserConfirmHelper
{
    public static string YesNoHint
    {
        get
        {
            var c = RulesEngine.Current.Commands.Confirmations;
            return $"({string.Join("/", c.Yes.Take(2))} -> Да | {string.Join("/", c.No.Take(2))} -> Не)";
        }
    }

    public static string YesBackNoHint
    {
        get
        {
            var c = RulesEngine.Current.Commands.Confirmations;
            return $"({string.Join("/", c.Yes.Take(2))} -> Да, приеми и запиши | {string.Join("/", c.BackToSession.Take(2))} -> Върни ме в сесията | {string.Join("/", c.No.Take(2))} -> Не, отхвърли)";
        }
    }

    public static ConfirmAnswer AskYesNo(string question, bool defaultNo = true)
    {
        Console.Write($"{question} {YesNoHint}: ");
        string raw = (Console.ReadLine() ?? "").Trim();
        var c = RulesEngine.Current.Commands.Confirmations;

        if (c.Yes.Contains(raw, StringComparer.OrdinalIgnoreCase)) return ConfirmAnswer.Yes;
        if (c.No.Contains(raw, StringComparer.OrdinalIgnoreCase)) return ConfirmAnswer.No;
        return defaultNo ? ConfirmAnswer.No : ConfirmAnswer.Yes;
    }

    public static ConfirmAnswer AskYesBackNo(string question)
    {
        Console.WriteLine(question);
        Console.Write($"   {YesBackNoHint}: ");
        string raw = (Console.ReadLine() ?? "").Trim();
        var c = RulesEngine.Current.Commands.Confirmations;

        if (c.Yes.Contains(raw, StringComparer.OrdinalIgnoreCase)) return ConfirmAnswer.Yes;
        if (c.BackToSession.Contains(raw, StringComparer.OrdinalIgnoreCase)) return ConfirmAnswer.BackToSession;
        return ConfirmAnswer.No;
    }
}
