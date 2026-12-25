namespace AgentCommunication.Protocol.Skills;

/// <summary>Де поруч із програмами лежить скіл Claude Code (X32); Host його встановлює, а Cli називає агентові шлях.</summary>
public static class SkillLocation
{
    private const string FolderName = "skill";
    private const string FileName = "SKILL.md";

    public static string BuildPath(string programFolder)
    {
        return Path.Combine(programFolder, FolderName, FileName);
    }
}
