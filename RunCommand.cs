using System.IO;

namespace GestionnaireDesTaches98;

public sealed record RunCommand(string FileName, string Arguments)
{
    public static RunCommand Parse(string input)
    {
        string text = input.Trim();
        if (text.StartsWith('"'))
        {
            string[] quoteParts = text.Split('"', 3);
            string arguments = "";
            if (quoteParts.Length == 3)
            {
                arguments = quoteParts[2].Trim();
            }
            return new RunCommand(quoteParts[1], arguments);
        }

        if (File.Exists(text) || Directory.Exists(text) || !text.Contains(' '))
        {
            return new RunCommand(text, "");
        }

        int firstSpace = text.IndexOf(' ');
        return new RunCommand(text[..firstSpace], text[(firstSpace + 1)..].TrimStart());
    }
}
