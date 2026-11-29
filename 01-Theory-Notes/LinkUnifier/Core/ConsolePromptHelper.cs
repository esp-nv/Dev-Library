using System;

namespace LinkUnifier;

public static class ConsolePromptHelper
{
    public static void PrintGlobalCommands()
    {
        Console.WriteLine(" 99. 🧹 Изчисти екрана (или C)");
        Console.WriteLine(" 00. 🔄 Прекомпилирай и рестартирай LinkUnifier");
    }

    public static string ReadChoice(
        string prompt,
        AppContextPaths? paths = null,
        AuditStats? stats = null,
        LinkUnifierConfig? cfg = null)
    {
        while (true)
        {
            Console.Write(prompt);
            string input = (Console.ReadLine() ?? "").Trim();

            if (input == "99" ||
                input.Equals("C", StringComparison.OrdinalIgnoreCase) ||
                input.Equals("CLS", StringComparison.OrdinalIgnoreCase) ||
                input.Equals("CLEAR", StringComparison.OrdinalIgnoreCase))
            {
                Console.Clear();
                Console.Write("\x1b[3J");
                return "__CLEAR__";
            }

            if (input == "00")
            {
                if (paths != null && stats != null && cfg != null)
                {
                    MenuDispatcher.SaveAll(paths, stats, cfg);
                    Program.RestartProject(paths.ProjectDir);
                }
                else
                {
                    Program.RestartProject(Program.ResolveProjectDirectory());
                }
                return "__RESTART__";
            }

            return input;
        }
    }
}
