namespace MarsTown.Aliens;

/// <summary>
/// Which fix commits are on main (009 US6, research R18): the subset of <c>commits</c> that are ancestors of the local
/// <c>main</c> (else <c>master</c>); null when main cannot be read. Read-only.
/// </summary>
public interface IMainHistory
{
    IReadOnlySet<string>? OnMain(IReadOnlyCollection<string> commits);
}
