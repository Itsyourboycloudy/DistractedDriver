using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public sealed class TrafficCar : MonoBehaviour
{
    [Range(5, 20)]
    public float cruiseSpeed = 12;
    Rigidbody body;
    BoxCollider hull;
    CityTraffic.Lane lane;
    CityTraffic.Junction reserved;
    int waypoint;
    float speed;
    Vector3 extents, centerOffset;
    readonly Queue<Vector3> turn = new Queue<Vector3>();
    readonly RaycastHit[] hits = new RaycastHit[32];
    readonly Collider[] overlaps = new Collider[32];

    public void Join(List<CityTraffic.Lane> lanes, List<Vector3> spawns)
    {
        body = GetComponent<Rigidbody>();
        hull = GetComponent<BoxCollider>();
        extents = Vector3.Scale(hull.size, transform.lossyScale) * .5f;
        centerOffset = Vector3.Scale(hull.center, transform.lossyScale);
        var center = transform.TransformPoint(hull.center);
        float nearest = float.PositiveInfinity;
        foreach (var candidate in lanes)
            for (int i = 0; i < candidate.points.Length - 1; i++)
            {
                var delta = candidate.points[i + 1] - candidate.points[i];
                if (spawns.Exists(p => (p - candidate.points[i]).sqrMagnitude < 18 * 18))
                    continue;
                float distance = (center - candidate.points[i]).sqrMagnitude;
                if (Vector3.Dot(delta, transform.forward) < 0)
                    distance += 225;
                if (distance >= nearest)
                    continue;
                nearest = distance;
                lane = candidate;
                waypoint = i + 1;
            }
        if (lane == null)
            return;
        var start = lane.points[waypoint - 1];
        spawns.Add(start);
        body.rotation = Quaternion.LookRotation(lane.points[waypoint] - start);
        body.position = AtRoadHeight(start) - body.rotation * centerOffset;
    }

    Vector3 AtRoadHeight(Vector3 p)
    {
        p.y += extents.y + .05f;
        return p;
    }

    void FixedUpdate()
    {
        if (lane == null)
            return;
        var center = body.position + body.rotation * centerOffset;
        if (reserved != null && turn.Count == 0 && Vector3.Distance(center, reserved.center) > 25)
        {
            reserved.occupant = null;
            reserved = null;
        }
        float allowance = cruiseSpeed;
        if (turn.Count == 0 && Vector3.Distance(center, lane.points[lane.points.Length - 1]) < 12 &&
            reserved != lane.end)
        {
            var node = lane.end;
            if ((node.occupant != null && node.occupant != this) || TaxiApproaching(node.center))
                allowance =
                    Mathf.Min(allowance,
                              Mathf.Max(0, Vector3.Distance(center, AtRoadHeight(lane.points[lane.points.Length - 1])) -
                                               extents.z - 1));
            else
            {
                if (reserved != null)
                    reserved.occupant = null;
                reserved = node;
                node.occupant = this;
            }
        }
        var goal = AtRoadHeight(turn.Count > 0 ? turn.Peek() : lane.points[waypoint]);
        var delta = goal - center;
        if (delta.sqrMagnitude < .025f)
        {
            if (turn.Count > 0)
                turn.Dequeue();
            else if (waypoint + 1 < lane.points.Length)
                waypoint++;
            else if (reserved == lane.end)
                BeginTurn();
            return;
        }
        var direction = delta.normalized;
        Quaternion rotation =
            Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z)),
                                     130 * Time.fixedDeltaTime);
        float sight = 3 + speed * speed / 12 + speed * .4f;
        var probe = new Vector3(extents.x + .12f, extents.y * .72f, extents.z);
        float clearance = sight;
        int count = Physics.BoxCastNonAlloc(center, probe, direction, hits, rotation, sight,
                                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (hits[i].rigidbody != body)
                clearance = Mathf.Min(clearance, hits[i].distance);
        int near = Physics.OverlapBoxNonAlloc(center + direction * .15f, probe, overlaps, rotation,
                                              Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < near; i++)
            if (overlaps[i].attachedRigidbody != body)
                clearance = 0;
        float safe = Mathf.Max(0, clearance - 2);
        allowance = Mathf.Min(allowance, Mathf.Sqrt(12 * safe));
        speed = Mathf.MoveTowards(speed, allowance, (allowance < speed ? 8 : 3) * Time.fixedDeltaTime);
        float step = Mathf.Min(speed * Time.fixedDeltaTime, Mathf.Min(safe, delta.magnitude));
        if (step <= .0001f)
            return;
        body.MoveRotation(rotation);
        body.MovePosition(center + direction * step - rotation * centerOffset);
    }

    bool TaxiApproaching(Vector3 junction)
    {
        var taxi = CarController.Instance;
        if (taxi == null)
            return false;
        var offset = junction - taxi.transform.position;
        offset.y = 0;
        var velocity = taxi.GetComponent<Rigidbody>().linearVelocity;
        velocity.y = 0;
        return offset.sqrMagnitude < 13 * 13 ||
               (velocity.sqrMagnitude > 2 && Vector3.Dot(offset, velocity) > 0 &&
                (offset - Vector3.ClampMagnitude(velocity * 1.6f, offset.magnitude)).sqrMagnitude < 10 * 10);
    }

    void BeginTurn()
    {
        var exits = lane.end.exits;
        int first = Random.Range(0, exits.Count);
        var next = exits[first];
        if (next == lane.reverse && exits.Count > 1)
            next = exits[(first + 1) % exits.Count];
        var a = lane.points[lane.points.Length - 1];
        var b = next.points[0];
        var incoming = (a - lane.points[lane.points.Length - 2]).normalized;
        var outgoing = (next.points[1] - b).normalized;
        float handle = Vector3.Distance(a, b) * .45f;
        for (int i = 1; i <= 10; i++)
        {
            float t = i / 10f, u = 1 - t;
            turn.Enqueue(u * u * u * a + 3 * u * u * t * (a + incoming * handle) +
                         3 * u * t * t * (b - outgoing * handle) + t * t * t * b);
        }
        lane = next;
        waypoint = 1;
    }

    void OnDisable()
    {
        if (reserved != null && reserved.occupant == this)
            reserved.occupant = null;
        reserved = null;
    }
}
