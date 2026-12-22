using System.Security.Cryptography;

namespace MarsTown.Projects.Provisioning;

/// <summary>The embedded content of the provisioned files (research R6): read from the assembly, never downloaded.</summary>
public static class Templates
{
    public const string Picard = "picard.md";
    public const string Floyd = "floyd.md";
    public const string Carol = "carol.md";
    public const string Scrooge = "scrooge.md";
    public const string Hodor = "hodor.md";
    public const string Xavier = "xavier.md";
    public const string Wright = "wright.md";
    public const string AgentWorkplaces = "Agent_Workplaces.md";
    public const string QualityCSharp = "Quality_CSharp.md";
    public const string AgentStandard = "Agent_Standard.md";
    public const string Characters = "Characters.md";
    public const string AgentProject = "Agent_Project.md";
    public const string ReportTemplate = "colony-report-template.md";
    public const string Shim = "marstown.ps1";
    public const string LogQuota = "log-quota.ps1";
    public const string Hook = "marstown-hook.ps1";
    public const string HookSettings = "settings.local.json";
    public const string PicardSkill = "picard-orchestration.md";
    public const string GeminiInstructions = "GEMINI.md";

    /// <summary>The bytes of an embedded template, as embedded.</summary>
    public static byte[] Bytes(string name)
    {
        using var stream = typeof(Templates).Assembly.GetManifestResourceStream($"templates/{name}")
            ?? throw new InvalidOperationException($"template '{name}' is not embedded");
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    /// <summary>The lowercase hex SHA-256 of some bytes.</summary>
    public static string Sha256(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
}
