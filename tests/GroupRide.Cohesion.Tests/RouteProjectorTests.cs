using GroupRide.Cohesion;
using Xunit;

namespace GroupRide.Cohesion.Tests;

public class RouteProjectorTests
{
    private readonly RouteProjector _projector = new();

    [Fact]
    public void ParsePolyline_ParsesJsonArray()
    {
        var json = "[{\"lat\":45.4000,\"lng\":-75.7000},{\"lat\":45.4100,\"lng\":-75.7000}]";
        var pts = _projector.ParsePolyline(json);

        Assert.Equal(2, pts.Count);
        Assert.Equal(45.4000, pts[0].Lat, 4);
        Assert.Equal(-75.7000, pts[0].Lng, 4);
    }

    [Fact]
    public void TotalDistanceAndProject_ComputesAlongAndLateralOffRoute()
    {
        // Straight north ~1.11 km line along lng -75.7000
        var route = new List<GeoPoint>
        {
            new(45.4000, -75.7000),
            new(45.4100, -75.7000)
        };

        var total = _projector.TotalDistanceMeters(route);
        Assert.InRange(total, 1050, 1150);

        // Midpoint on route -> ~556m along, ~0m lateral
        var onRoute = _projector.Project(route, 45.4050, -75.7000);
        Assert.InRange(onRoute.AlongRouteMeters, 520, 590);
        Assert.InRange(onRoute.LateralOffRouteMeters, 0, 5);

        // ~200m east of midpoint -> ~556m along, ~180-230m lateral
        var offRoute = _projector.Project(route, 45.4050, -75.6974);
        Assert.InRange(offRoute.AlongRouteMeters, 520, 590);
        Assert.InRange(offRoute.LateralOffRouteMeters, 180, 230);
    }

    [Fact]
    public void Slice_ReturnsInterpolatedSpanSubPolyline()
    {
        var route = new List<GeoPoint>
        {
            new(45.4000, -75.7000),
            new(45.4100, -75.7000)
        };

        var slice = _projector.Slice(route, 250, 750);
        Assert.True(slice.Count >= 2);
        var sliceLen = _projector.TotalDistanceMeters(slice);
        Assert.InRange(sliceLen, 480, 520);
    }
}
