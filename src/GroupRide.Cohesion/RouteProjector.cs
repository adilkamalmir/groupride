using System.Text.Json;

namespace GroupRide.Cohesion;

public readonly record struct RouteProjection(double AlongRouteMeters, double LateralOffRouteMeters);

/// <summary>
/// Projects GPS coordinates onto a planned route polyline and slices route segments
/// for Green/Yellow/Red pack-ribbon rendering.
/// </summary>
public class RouteProjector
{
    public IReadOnlyList<GeoPoint> ParsePolyline(string? routePolyline)
    {
        if (string.IsNullOrWhiteSpace(routePolyline))
            return Array.Empty<GeoPoint>();

        var trimmed = routePolyline.Trim();
        if (trimmed.StartsWith('['))
        {
            try
            {
                using var doc = JsonDocument.Parse(trimmed);
                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    var pts = new List<GeoPoint>();
                    foreach (var el in doc.RootElement.EnumerateArray())
                    {
                        if (el.TryGetProperty("lat", out var latEl) && el.TryGetProperty("lng", out var lngEl))
                            pts.Add(new GeoPoint(latEl.GetDouble(), lngEl.GetDouble()));
                    }
                    return pts;
                }
            }
            catch
            {
                return Array.Empty<GeoPoint>();
            }
        }

        return DecodeGooglePolyline(trimmed);
    }

    public double TotalDistanceMeters(IReadOnlyList<GeoPoint> route)
    {
        if (route.Count < 2) return 0;
        double total = 0;
        for (var i = 1; i < route.Count; i++)
            total += GeoMath.HaversineMeters(route[i - 1].Lat, route[i - 1].Lng, route[i].Lat, route[i].Lng);
        return total;
    }

    public RouteProjection Project(IReadOnlyList<GeoPoint> route, double lat, double lng)
    {
        if (route.Count == 0) return new RouteProjection(0, 0);
        if (route.Count == 1)
        {
            var d = GeoMath.HaversineMeters(route[0].Lat, route[0].Lng, lat, lng);
            return new RouteProjection(0, d);
        }

        // Equirectangular local tangent-plane scale around query point
        const double metersPerDegLat = 111_320.0;
        var cosLat = Math.Cos(lat * Math.PI / 180.0);
        var metersPerDegLng = Math.Max(1.0, metersPerDegLat * cosLat);

        var px = lng * metersPerDegLng;
        var py = lat * metersPerDegLat;

        double cumulative = 0;
        double bestDistSq = double.MaxValue;
        double bestAlong = 0;

        for (var i = 0; i < route.Count - 1; i++)
        {
            var a = route[i];
            var b = route[i + 1];
            var segLen = GeoMath.HaversineMeters(a.Lat, a.Lng, b.Lat, b.Lng);

            var ax = a.Lng * metersPerDegLng;
            var ay = a.Lat * metersPerDegLat;
            var bx = b.Lng * metersPerDegLng;
            var by = b.Lat * metersPerDegLat;

            var dx = bx - ax;
            var dy = by - ay;
            var lenSq = dx * dx + dy * dy;

            var t = lenSq <= 1e-9
                ? 0.0
                : Math.Clamp(((px - ax) * dx + (py - ay) * dy) / lenSq, 0.0, 1.0);

            var projX = ax + t * dx;
            var projY = ay + t * dy;
            var distSq = (px - projX) * (px - projX) + (py - projY) * (py - projY);

            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                bestAlong = cumulative + t * segLen;
            }

            cumulative += segLen;
        }

        return new RouteProjection(bestAlong, Math.Sqrt(bestDistSq));
    }

    public IReadOnlyList<GeoPoint> Slice(IReadOnlyList<GeoPoint> route, double startMeters, double endMeters)
    {
        if (route.Count < 2) return Array.Empty<GeoPoint>();
        var total = TotalDistanceMeters(route);
        if (total <= 0) return Array.Empty<GeoPoint>();

        var s = Math.Clamp(Math.Min(startMeters, endMeters), 0, total);
        var e = Math.Clamp(Math.Max(startMeters, endMeters), 0, total);

        var result = new List<GeoPoint>();
        double acc = 0;
        var started = false;

        for (var i = 0; i < route.Count - 1; i++)
        {
            var a = route[i];
            var b = route[i + 1];
            var segLen = GeoMath.HaversineMeters(a.Lat, a.Lng, b.Lat, b.Lng);
            var segEnd = acc + segLen;

            if (!started && segEnd >= s)
            {
                var t = segLen <= 1e-6 ? 0 : (s - acc) / segLen;
                result.Add(Lerp(a, b, t));
                started = true;
            }

            if (started)
            {
                if (segEnd >= e)
                {
                    var t = segLen <= 1e-6 ? 1 : (e - acc) / segLen;
                    var endPt = Lerp(a, b, t);
                    if (result.Count == 0 || !SamePoint(result[^1], endPt))
                        result.Add(endPt);
                    break;
                }

                if (!SamePoint(result[^1], b))
                    result.Add(b);
            }

            acc = segEnd;
        }

        if (result.Count == 1)
            result.Add(result[0]);

        return result;
    }

    private static GeoPoint Lerp(GeoPoint a, GeoPoint b, double t) =>
        new(a.Lat + (b.Lat - a.Lat) * t, a.Lng + (b.Lng - a.Lng) * t);

    private static bool SamePoint(GeoPoint a, GeoPoint b) =>
        Math.Abs(a.Lat - b.Lat) < 1e-7 && Math.Abs(a.Lng - b.Lng) < 1e-7;

    private static IReadOnlyList<GeoPoint> DecodeGooglePolyline(string encoded)
    {
        var points = new List<GeoPoint>();
        int index = 0, lat = 0, lng = 0;
        while (index < encoded.Length)
        {
            int b, shift = 0, result = 0;
            do
            {
                if (index >= encoded.Length) return points;
                b = encoded[index++] - 63;
                result |= (b & 0x1f) << shift;
                shift += 5;
            } while (b >= 0x20);
            lat += (result & 1) != 0 ? ~(result >> 1) : (result >> 1);

            shift = 0;
            result = 0;
            do
            {
                if (index >= encoded.Length) return points;
                b = encoded[index++] - 63;
                result |= (b & 0x1f) << shift;
                shift += 5;
            } while (b >= 0x20);
            lng += (result & 1) != 0 ? ~(result >> 1) : (result >> 1);

            points.Add(new GeoPoint(lat / 1e5, lng / 1e5));
        }
        return points;
    }
}
