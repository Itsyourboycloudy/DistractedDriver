using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Splines;

// A lane follows one authored road in one direction. Junctions connect its endpoints.
public sealed class CityTraffic : MonoBehaviour
{
    public sealed class Junction
    {
        public Vector3 center;
        public readonly List<Lane> exits = new List<Lane>();
        public TrafficCar occupant;
    }

    public sealed class Lane
    {
        public Vector3[] points;
        public Junction end;
        public Lane reverse;
    }

    readonly List<Junction> junctions = new List<Junction>();
    readonly List<Lane> lanes = new List<Lane>();
    const float LaneOffset = 3.65f;

    void Awake()
    {
        var roads = FindObjectsByType<SplineRoadMesh>(FindObjectsSortMode.None);
        foreach (var renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            if (renderer.name.StartsWith("intersection_", System.StringComparison.OrdinalIgnoreCase) ||
                renderer.name.StartsWith("3W_Intersection_"))
                junctions.Add(new Junction { center = renderer.bounds.center });

        foreach (var road in roads.OrderBy(r => r.name))
        {
            var spline = road.GetComponent<SplineContainer>();
            float length = spline.CalculateLength();
            int count = Mathf.Max(3, Mathf.CeilToInt(length / 3) + 1);
            var centers = new Vector3[count];
            for (int i = 0; i < count; i++)
                centers[i] =
                    spline.EvaluatePosition(Mathf.Lerp(road.trimStart, 1 - road.trimEnd, i / (float)(count - 1)));
            Connect(centers, Endpoint(centers[0]), Endpoint(centers[count - 1]));
        }

        // Some adjacent intersection tiles touch directly with no spline between them.
        for (int i = 0; i < junctions.Count; i++)
            for (int j = i + 1; j < junctions.Count; j++)
            {
                var a = junctions[i];
                var b = junctions[j];
                float distance = Vector3.Distance(a.center, b.center);
                if (distance < 35 || distance > 42 || a.exits.Exists(l => l.end == b))
                    continue;
                Connect(new[] { Vector3.Lerp(a.center, b.center, .42f), Vector3.Lerp(a.center, b.center, .58f) }, a, b);
            }
        var bays = FindObjectsByType<PickupZone>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                       .Select(z => z.GetComponent<BoxCollider>())
                       .Concat(FindObjectsByType<DropoffZone>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                                   .Select(z => z.GetComponent<BoxCollider>()))
                       .Select(BayBounds)
                       .ToArray();

        // Reserve both active and future fares. Removing a directed lane still allows
        // the opposite lane on the same road when it clears the boarding area.
        lanes.RemoveAll(l => l.points.Any(p => bays.Any(b => b.Contains(p))));
        foreach (var j in junctions)
            j.exits.RemoveAll(l => !lanes.Contains(l));
        while (lanes.RemoveAll(l => l.end.exits.Count == 0) > 0)
            foreach (var j in junctions)
                j.exits.RemoveAll(l => !lanes.Contains(l));

        var spawns = new List<Vector3>();
        foreach (var car in GetComponentsInChildren<TrafficCar>())
            car.Join(lanes, spawns);
    }

    static Bounds BayBounds(BoxCollider box)
    {
        // Collider.bounds is empty for inactive fare triggers.
        var size = box.size * .5f;
        var bounds = new Bounds(box.transform.TransformPoint(box.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3((i & 1) == 0 ? size.x : -size.x, (i & 2) == 0 ? size.y : -size.y,
                                     (i & 4) == 0 ? size.z : -size.z);
            bounds.Encapsulate(box.transform.TransformPoint(box.center + corner));
        }
        bounds.Expand(new Vector3(5f, 12f, 5f));
        return bounds;
    }

    Junction Endpoint(Vector3 point)
    {
        var closest = junctions.OrderBy(j => (j.center - point).sqrMagnitude).FirstOrDefault();
        if (closest != null && Vector3.Distance(closest.center, point) < 23)
            return closest;
        var bend = new Junction { center = point };
        junctions.Add(bend);
        return bend;
    }

    void Connect(Vector3[] centers, Junction a, Junction b)
    {
        var forward = CreateLane(centers, b);
        System.Array.Reverse(centers);
        var back = CreateLane(centers, a);
        forward.reverse = back;
        back.reverse = forward;
        a.exits.Add(forward);
        b.exits.Add(back);
    }

    Lane CreateLane(Vector3[] centers, Junction end)
    {
        var lane = new Lane { points = new Vector3[centers.Length], end = end };
        for (int i = 0; i < centers.Length; i++)
        {
            var tangent = centers[Mathf.Min(i + 1, centers.Length - 1)] - centers[Mathf.Max(0, i - 1)];
            lane.points[i] = centers[i] + Vector3.Cross(Vector3.up, tangent).normalized * LaneOffset;
        }
        lanes.Add(lane);
        return lane;
    }
}
