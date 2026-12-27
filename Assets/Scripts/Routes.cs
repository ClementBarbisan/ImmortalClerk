using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The ways across the world. On foot, travellers only go where there is land all the way, around the bays; ships sail
/// around the coasts, and their crew walks the last part. Only flight goes straight ahead. The grid is finer than the
/// lands' one, so that a narrow strait stops those who have no ships.
/// </summary>
public partial class Territory
{
    private const int RouteCols = 160;
    /// <summary>A city this near the coast (in cells) is on it.</summary>
    private const int Shore = 3;
    /// <summary>How much longer a step on land is for a ship's crew than a step at sea.</summary>
    private const float Ashore = 3f;

    private int _routeRows;
    /// <summary>The land each cell belongs to, or -1 at sea: one can walk between two cells of the same land.</summary>
    private int[] _landOf;

    private int[] LandOf
    {
        get
        {
            if (_landOf != null)
                return _landOf;
            _routeRows = Mathf.Max(4, Mathf.RoundToInt(RouteCols / Mathf.Max(0.1f, _map.Aspect)));
            int[] lands = new int[RouteCols * _routeRows];
            for (int i = 0; i < lands.Length; i++)
                lands[i] = AllLand(i) ? -2 : -1;
            Stack<int> next = new Stack<int>();
            int land = 0;
            for (int i = 0; i < lands.Length; i++)
            {
                if (lands[i] != -2)
                    continue;
                lands[i] = land;
                next.Push(i);
                while (next.Count > 0)
                {
                    int cell = next.Pop(), x = cell % RouteCols, y = cell / RouteCols;
                    for (int side = 0; side < 4; side++)
                    {
                        int nx = x + (side == 0 ? 1 : side == 1 ? -1 : 0), ny = y + (side == 2 ? 1 : side == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= RouteCols || ny >= _routeRows || lands[ny * RouteCols + nx] != -2)
                            continue;
                        lands[ny * RouteCols + nx] = land;
                        next.Push(ny * RouteCols + nx);
                    }
                }
                land++;
            }
            return _landOf = lands;
        }
    }

    /// <summary>True if no part of a cell is under water: those on foot never cut across a bay.</summary>
    private bool AllLand(int cell)
    {
        Vector2 middle = RoutePoint(cell);
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (BiomeMap.IsWater(_map.BiomeAt(middle + new Vector2(dx * 0.45f / RouteCols, dy * 0.45f / _routeRows))))
                    return false;
        return true;
    }

    private Vector2 RoutePoint(int cell) =>
        new Vector2((cell % RouteCols + 0.5f) / RouteCols, (cell / RouteCols + 0.5f) / _routeRows);

    private int RouteCell(Vector2 at) =>
        Mathf.Clamp(Mathf.FloorToInt(at.y * _routeRows), 0, _routeRows - 1) * RouteCols +
        Mathf.Clamp(Mathf.FloorToInt(at.x * RouteCols), 0, RouteCols - 1);

    public bool AtSea(Vector2 at) => LandOf[RouteCell(at)] < 0;

    /// <summary>The cell on land nearest to a place, or -1 when it is out at sea.</summary>
    private int Ground(Vector2 at)
    {
        int[] lands = LandOf;
        int cell = RouteCell(at), best = -1, x = cell % RouteCols, y = cell / RouteCols, least = int.MaxValue;
        for (int dy = -Shore; dy <= Shore; dy++)
        {
            for (int dx = -Shore; dx <= Shore; dx++)
            {
                int nx = x + dx, ny = y + dy, far = dx * dx + dy * dy;
                if (nx < 0 || ny < 0 || nx >= RouteCols || ny >= _routeRows || far >= least || lands[ny * RouteCols + nx] < 0)
                    continue;
                least = far;
                best = ny * RouteCols + nx;
            }
        }
        return best;
    }

    public Vector2 CityAt(Civilisation civ) => _cityAt.TryGetValue(civ, out Vector2 at) ? at : new Vector2(0.5f, 0.5f);

    /// <summary>True if there is land all the way between two places.</summary>
    public bool CanWalk(Vector2 a, Vector2 b)
    {
        int from = Ground(a), to = Ground(b);
        return from >= 0 && to >= 0 && LandOf[from] == LandOf[to];
    }

    /// <summary>
    /// A place on land for nomads to camp: away from the cities, and within a walk of where they are (anywhere when
    /// null). False on a land too small for them.
    /// </summary>
    public bool FindCamp(Vector2? from, out Vector2 at)
    {
        for (int attempt = 0; attempt < 200; attempt++)
        {
            at = new Vector2(Random.Range(0.06f, 0.94f), Random.Range(0.1f, 0.9f));
            if (AtSea(at) || (from != null && !CanWalk(from.Value, at)))
                continue;
            bool free = true;
            foreach (Vector2 city in _cityAt.Values)
                free &= Mathf.Abs(city.x - at.x) > 0.085f || Mathf.Abs(city.y - at.y) > 0.07f;
            if (free)
                return true;
        }
        at = Vector2.zero;
        return false;
    }

    /// <summary>How a people travels to a place: the drawing of its travellers. Without ships or flight, only on foot.</summary>
    public string WayTo(Civilisation civ, Vector2 place)
    {
        return Learned(civ, "aeronautic") ? "balloon"
            : Learned(civ, "navigation") && !CanWalk(CityAt(civ), place) ? "boat"
            : OnFoot(civ);
    }

    public string OnFoot(Civilisation civ) => Learned(civ, "herding") ? "caravan" : "walkers";

    /// <summary>Whether a people can get to a place on the map.</summary>
    private bool CanGo(Civilisation civ, Vector2 place)
    {
        return Diplomacy.Instance == null || Diplomacy.Instance.CanSendExpeditions(civ) || CanWalk(CityAt(civ), place);
    }

    /// <summary>
    /// The way from a place to another, on foot or by ship, as points on the map (0..1). Null when there is none.
    /// </summary>
    public List<Vector2> Route(Vector2 a, Vector2 b, bool ship)
    {
        int[] lands = LandOf;
        int from = ship ? RouteCell(a) : Ground(a), to = ship ? RouteCell(b) : Ground(b);
        if (from < 0 || to < 0 || (!ship && lands[from] != lands[to]))
            return null;
        float[] cost = new float[lands.Length];
        int[] before = new int[lands.Length];
        for (int i = 0; i < cost.Length; i++)
            cost[i] = float.MaxValue;
        cost[from] = 0f;
        before[from] = -1;
        // The cells to look at, the nearest to the goal first (a heap).
        List<(float key, int cell)> open = new List<(float, int)>();
        float Left(int cell)
        {
            int dx = Mathf.Abs(cell % RouteCols - to % RouteCols), dy = Mathf.Abs(cell / RouteCols - to / RouteCols);
            return Mathf.Max(dx, dy) + 0.414f * Mathf.Min(dx, dy);
        }
        Push(open, (Left(from), from));
        while (open.Count > 0)
        {
            (float key, int cell) = Pop(open);
            if (cell == to)
                break;
            if (key > cost[cell] + Left(cell) + 0.001f)
                continue;
            int x = cell % RouteCols, y = cell / RouteCols;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if ((dx == 0 && dy == 0) || nx < 0 || ny < 0 || nx >= RouteCols || ny >= _routeRows)
                        continue;
                    int near = ny * RouteCols + nx;
                    // On foot, never across the water, not even at a corner.
                    if (!ship && (lands[near] < 0 || lands[y * RouteCols + nx] < 0 || lands[ny * RouteCols + x] < 0))
                        continue;
                    float step = cost[cell] + (dx != 0 && dy != 0 ? 1.414f : 1f) * (lands[near] < 0 ? 1f : ship ? Ashore : 1f);
                    if (step >= cost[near])
                        continue;
                    cost[near] = step;
                    before[near] = cell;
                    Push(open, (step + Left(near), near));
                }
            }
        }
        List<Vector2> way = new List<Vector2>();
        for (int cell = to; cell >= 0; cell = before[cell])
            way.Add(RoutePoint(cell));
        way.Reverse();
        way = Straighten(way);
        // To the very places, but those on foot stop at the shore.
        if (ship || !BiomeMap.IsWater(_map.BiomeAt(a)))
            way.Insert(0, a);
        if (ship || !BiomeMap.IsWater(_map.BiomeAt(b)))
            way.Add(b);
        return way;
    }

    /// <summary>Takes out the points one can do without: the way keeps to the land, or to the sea.</summary>
    private List<Vector2> Straighten(List<Vector2> way)
    {
        List<Vector2> straight = new List<Vector2> { way[0] };
        for (int i = 0; i < way.Count - 1;)
        {
            int next = i + 1;
            while (next + 1 < way.Count && Clear(way[i], way[next + 1]))
                next++;
            straight.Add(way[next]);
            i = next;
        }
        if (straight.Count == 1)
            straight.Add(way[0]);
        // Rounder turns, where there is room for it.
        for (int pass = 0; pass < 2; pass++)
        {
            List<Vector2> round = new List<Vector2> { straight[0] };
            for (int i = 1; i < straight.Count - 1; i++)
            {
                Vector2 a = Vector2.Lerp(straight[i], straight[i - 1], 0.25f), b = Vector2.Lerp(straight[i], straight[i + 1], 0.25f);
                if (Clear(a, b))
                {
                    round.Add(a);
                    round.Add(b);
                }
                else
                    round.Add(straight[i]);
            }
            round.Add(straight[straight.Count - 1]);
            straight = round;
        }
        return straight;
    }

    /// <summary>True if a straight line stays on land, or at sea, all along.</summary>
    private bool Clear(Vector2 a, Vector2 b)
    {
        bool sea = AtSea(a);
        int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(a.x - b.x) * RouteCols, Mathf.Abs(a.y - b.y) * _routeRows) * 12f);
        for (int i = 1; i <= steps; i++)
            if (AtSea(Vector2.Lerp(a, b, (float)i / steps)) != sea)
                return false;
        return true;
    }

    private static void Push(List<(float key, int cell)> heap, (float key, int cell) item)
    {
        heap.Add(item);
        for (int i = heap.Count - 1; i > 0 && heap[(i - 1) / 2].key > heap[i].key; i = (i - 1) / 2)
            (heap[i], heap[(i - 1) / 2]) = (heap[(i - 1) / 2], heap[i]);
    }

    private static (float key, int cell) Pop(List<(float key, int cell)> heap)
    {
        (float key, int cell) top = heap[0];
        heap[0] = heap[heap.Count - 1];
        heap.RemoveAt(heap.Count - 1);
        for (int i = 0; ;)
        {
            int least = i, left = i * 2 + 1;
            if (left < heap.Count && heap[left].key < heap[least].key)
                least = left;
            if (left + 1 < heap.Count && heap[left + 1].key < heap[least].key)
                least = left + 1;
            if (least == i)
                return top;
            (heap[i], heap[least]) = (heap[least], heap[i]);
            i = least;
        }
    }
}
