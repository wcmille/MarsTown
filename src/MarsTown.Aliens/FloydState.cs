namespace MarsTown.Aliens;

/// <summary>Floyd's hunt (data-model.md FloydState): it chooses the site's posture and label, not where he stands (research R10).</summary>
public enum FloydState
{
    Home,
    Hunting,
    AtSite,
}
