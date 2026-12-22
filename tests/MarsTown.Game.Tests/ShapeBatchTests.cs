using MarsTown.Scene;
using Microsoft.Xna.Framework.Graphics;

namespace MarsTown.Game.Tests;

/// <summary>The shape batch reuses its buffers from frame to frame (performance G7).</summary>
public class ShapeBatchTests
{
    private static readonly Rgba Amber = new(255, 207, 61);
    private static readonly Rgba Black = new(0, 0, 0);

    private static readonly PolygonPrimitive Roof =
        new("b", "building", "roof", [new(0, 0), new(10, 0), new(10, 10), new(0, 10)], Fill.Solid, Amber, Black, false);

    private static readonly LinePrimitive Road = new("r", "road", "road", new Point2(0, 0), new Point2(20, 5), Amber, false, true);

    [Fact]
    public void Every_draw_call_after_the_first_frame_gets_the_same_vertex_array()
    {
        var arrays = new List<VertexPositionColor[]>();
        var batch = new ShapeBatch((_, vertices, _) => arrays.Add(vertices));
        var camera = Camera.Default.Pan(Direction.Left);

        Frame(batch, camera);
        arrays.Clear();
        Frame(batch, camera);
        Frame(batch, camera);

        Assert.Equal(4, arrays.Count);
        Assert.Single(arrays.Distinct());
    }

    [Fact]
    public void A_frame_of_solid_polygons_and_plain_lines_allocates_nothing_after_the_first()
    {
        var batch = new ShapeBatch((_, _, _) => { });
        var camera = Camera.Default.Pan(Direction.Left);
        Frame(batch, camera);
        Frame(batch, camera);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Frame(batch, camera);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
    }

    /// <summary>Two runs: the roof's triangles, then its outline and the road as lines.</summary>
    private static void Frame(ShapeBatch batch, Camera camera)
    {
        batch.Polygon(Roof, camera);
        batch.Line(Road, camera);
        batch.Flush();
    }
}
