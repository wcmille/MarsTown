namespace MarsTown.Scene;

/// <summary>Colors taken from the approved mockup (docs/mockups/2026-12-16/Main.dc.html).</summary>
public static class Palette
{
    public static readonly Rgba Background = new(0x0b, 0x0e, 0x1a);
    public static readonly Rgba GroundTop = new(0xa3, 0x5a, 0x40);
    public static readonly Rgba GroundLeft = new(0x5a, 0x2a, 0x20);
    public static readonly Rgba GroundRight = new(0x40, 0x20, 0x1a);
    public static readonly Rgba GroundGrid = new(0xff, 0xff, 0xff, 0x14);
    public static readonly Rgba Edge = new(0x00, 0x00, 0x00, 0x88);

    public static readonly Rgba LabelBox = new(0x0d, 0x10, 0x20, 0xe0);
    public static readonly Rgba LabelText = new(0xff, 0xff, 0xff);
    public static readonly Rgba LabelBorder = new(0x9a, 0xa3, 0xb2);

    public static readonly Rgba BuildingTop = new(0x9f, 0xb0, 0xc8);
    public static readonly Rgba BuildingLeft = new(0x72, 0x7f, 0x90);
    public static readonly Rgba BuildingRight = new(0x53, 0x5c, 0x68);
    public static readonly Rgba Hologram = new(0x5c, 0xc8, 0xff);
    public static readonly Rgba Blueprint = new(0x9f, 0xb0, 0xd0);
    public static readonly Rgba FloorLineSolid = new(0xff, 0xff, 0xff, 0x70);
    public static readonly Rgba FloorLineOutline = new(0xbf, 0xe9, 0xff, 0xc0);

    /// <summary>The painted panel on a roof and its stenciled number (012 FR-024): told apart by light and dark.</summary>
    public static readonly Rgba RoofPanel = new(0xe8, 0xe4, 0xd8);
    public static readonly Rgba RoofPanelEdge = new(0x6b, 0x66, 0x58);
    public static readonly Rgba RoofNumber = new(0x17, 0x19, 0x20);

    public static readonly Rgba BarBorder = new(0xff, 0xff, 0xff, 0x44);
    public static readonly Rgba InProgress = new(0xff, 0xcf, 0x3d);
    public static readonly Rgba Done = new(0x5d, 0xd6, 0xa2);
    public static readonly Rgba PercentText = new(0xff, 0xe9, 0xa6);

    public static readonly Rgba CoreTop = new(0x4a, 0x58, 0x70);
    public static readonly Rgba CoreLeft = new(0x35, 0x3d, 0x4c);
    public static readonly Rgba CoreRight = new(0x26, 0x2e, 0x3a);
    public static readonly Rgba CoreBody = new(0x2a, 0x9f, 0xd0);
    public static readonly Rgba CoreLid = new(0x7f, 0xe4, 0xff);
    public static readonly Rgba CoreGlow = new(0xe8, 0xfb, 0xff);
    public static readonly Rgba CoreLabel = new(0xbf, 0xf3, 0xff);

    public static readonly Rgba Door = new(0x1b, 0x12, 0x20);
    public static readonly Rgba Cutaway = new(0xff, 0x9a, 0x3d);
    public static readonly Rgba Stale = new(0xff, 0xcf, 0x3d);
    public static readonly Rgba TickerStrip = new(0x12, 0x17, 0x2a);
    public static readonly Rgba Plaza = new(0x46, 0x4b, 0x54);
    public static readonly Rgba Placeholder = new(0x80, 0x80, 0x80);
    public static readonly Rgba Caption = new(0xff, 0xe9, 0xa6);
    public static readonly Rgba Shadow = new(0x00, 0x00, 0x00, 0x66);
    public static readonly Rgba Helmet = new(0xe8, 0xee, 0xf6);
    public static readonly Rgba Visor = new(0x1b, 0x2a, 0x44);

    // Feature 012, from docs/mockups/2026-12-16/Stages.dc.html.
    public static readonly Rgba Window = new(0xff, 0xe2, 0x7a);
    public static readonly Rgba FlagPole = new(0xe8, 0xee, 0xf6);
    public static readonly Rgba Stake = new(0xff, 0xcf, 0x3d);
    public static readonly Rgba StakeFlag = new(0xff, 0x9a, 0x3d);
    public static readonly Rgba BlueprintGrid = new(0x9f, 0xb0, 0xd0, 0x80);

    /// <summary>A feature's lot (012 US6, D2): a slightly darker ground tone with a plain thin edge, never the only difference.</summary>
    public static readonly Rgba Lot = new(0x8c, 0x4c, 0x36);
    public static readonly Rgba LotEdge = new(0x5a, 0x2a, 0x20);

    // The inside of a cutaway (012 FR-023): pale warm panels no exterior or stage wall uses, a baseboard and a trim.
    public static readonly Rgba InteriorPanelLeft = new(0xd8, 0xc4, 0xa0);
    public static readonly Rgba InteriorPanelRight = new(0xc4, 0xb0, 0x8c);
    public static readonly Rgba InteriorEdge = new(0x6b, 0x5a, 0x40);
    public static readonly Rgba InteriorBaseboard = new(0x5a, 0x46, 0x32);
    public static readonly Rgba InteriorTrim = new(0xf3, 0xea, 0xd6);

    /// <summary>The faint floor lines on a cutaway's back walls.</summary>
    public static readonly Rgba InteriorFloorLine = InteriorEdge with { A = 0x66 };

    /// <summary>The floor inside a cutaway building: the lot's ground tone, slightly lighter (012 FR-021).</summary>
    public static readonly Rgba CutawayFloor = new(0x9e, 0x5c, 0x42);

    /// <summary>
    /// The one bright red of an anonymous agent's body (017 FR-006, D5; docs/mockups/2026-12-22/Anonymous.html); no
    /// named agent, object or state uses it.
    /// </summary>
    public static readonly Rgba Anonymous = new(0xff, 0x2a, 0x2a);

    private static readonly Dictionary<string, Rgba> AgentColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Hodor"] = new(0x8a, 0xa1, 0xff),
        ["Floyd"] = new(0xff, 0x7a, 0x59),
        ["Wright"] = new(0x6f, 0xd3, 0xa8),
        ["Scrooge"] = new(0xe6, 0xd9, 0xa0),
        ["Carol"] = new(0xf0, 0x8f, 0xc0),
        ["Xavier"] = new(0x9e, 0x7c, 0xcc),
        ["Picard"] = new(0xe8, 0xc5, 0x47),
    };

    private static readonly Rgba[] OtherAgentColors =
    [
        new(0x7f, 0xd8, 0xe6), new(0xd8, 0xa0, 0x6a), new(0xb5, 0xd8, 0x6a), new(0xc9, 0x9a, 0xe6),
    ];

    /// <summary>An agent's color: fixed for the named characters, else by its place in the agent list.</summary>
    public static Rgba Agent(string name, int index) =>
        AgentColors.TryGetValue(name, out var color) ? color : OtherAgentColors[index % OtherAgentColors.Length];

    /// <summary>The color scaled toward black by <paramref name="percent"/> of its brightness.</summary>
    public static Rgba Shade(Rgba c, int percent) =>
        new((byte)(c.R * percent / 100), (byte)(c.G * percent / 100), (byte)(c.B * percent / 100), c.A);
}
