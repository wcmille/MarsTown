namespace MarsTown.Projects.Provisioning;

/// <summary>What a rollback and uninstall share: a removal or restore that fails is recorded as left behind.</summary>
internal static class LeftBehind
{
    /// <summary>Runs <paramref name="action"/>; on an I/O or access failure adds <paramref name="path"/> to <paramref name="leftBehind"/> and returns false.</summary>
    public static bool Attempt(List<string> leftBehind, string path, Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            leftBehind.Add(path);
            return false;
        }
    }
}
