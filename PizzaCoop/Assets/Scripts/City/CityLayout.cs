using System.Collections.Generic;
using UnityEngine;

/// <summary>What a block of the district is.</summary>
public enum BlockKind { Buildings, Park, Alley, ParkPath, Jump }

/// <summary>Which hazard prefab a <see cref="HazardSpec"/> is.</summary>
public enum HazardKind { Pothole, SpeedBump, Cone, Oil, Ramp }

/// <summary>A building: footprint on the ground plane (x, z), height and which building prefab.</summary>
public struct BuildingSpec
{
    public Rect Footprint;
    public float Height;
    public int Variant;
}

/// <summary>A tree, lamp or hydrant at a position.</summary>
public struct PropSpec
{
    public Vector2 Position;
    public int Variant;
    public float Yaw;
}

/// <summary>A hazard on the ground: kind, position, the way the road runs there, extra turn and the road's half width.</summary>
public struct HazardSpec
{
    public HazardKind Kind;
    public Vector2 Position;
    public Vector2 Direction;
    public float Yaw;
    public float HalfWidth;
}

/// <summary>A traffic car at its start: its loop, distance along it, speed, model and colour (an index into the route tuning's colours).</summary>
public struct CarSpec
{
    public CityLoop Loop;
    public float S;
    public float Speed;
    public CarKind Kind;
    public int ColorIndex;
}

/// <summary>What is in one block: buildings, paved alley and paths, parks, canal, trees and street furniture.</summary>
public class CityBlock
{
    /// <summary>The block's square, sidewalks included.</summary>
    public Rect Bounds;
    /// <summary>What kind of block it is.</summary>
    public BlockKind Kind;
    /// <summary>Buildings (solid).</summary>
    public readonly List<BuildingSpec> Buildings = new List<BuildingSpec>();
    /// <summary>Asphalt alleys through the block.</summary>
    public readonly List<Rect> Alleys = new List<Rect>();
    /// <summary>Paved paths through a park (asphalt for the truck).</summary>
    public readonly List<Rect> Paths = new List<Rect>();
    /// <summary>Grass.</summary>
    public readonly List<Rect> Parks = new List<Rect>();
    /// <summary>Canals: ground that slows the truck; a ramp has to clear them.</summary>
    public readonly List<Rect> Canals = new List<Rect>();
    /// <summary>Trees (solid trunks).</summary>
    public readonly List<PropSpec> Trees = new List<PropSpec>();
    /// <summary>Lamps and hydrants (solid).</summary>
    public readonly List<PropSpec> Furniture = new List<PropSpec>();
    /// <summary>Everything the truck can crash into in this block: building footprints and prop boxes.</summary>
    public readonly List<Rect> Solids = new List<Rect>();
}

/// <summary>
/// The district as data, generated from a seed (the same city every run): a grid of blocks between streets,
/// the pieces in each block, shortcuts, hazards and traffic loops, plus the questions the truck and the
/// crash code ask (what is the ground here, how high, what is solid near here).
/// Implements story-007 (design/game-brief.md, MVP feature 4, revised after play). It holds no scene objects.
/// Positions are (x, z) in world metres; the district's corner is the origin and it spans +x and +z.
/// </summary>
public class CityLayout
{
    private readonly CityTuning _t;
    private readonly RouteTuning _route;
    private readonly List<HazardSpec> _ramps = new List<HazardSpec>();

    /// <summary>The blocks, indexed [x, z].</summary>
    public CityBlock[,] Blocks { get; }

    /// <summary>The walls round the district (solid), outside its edge.</summary>
    public IReadOnlyList<Rect> Walls { get; }

    /// <summary>Every hazard, ramps included.</summary>
    public List<HazardSpec> Hazards { get; } = new List<HazardSpec>();

    /// <summary>Every traffic car at its start.</summary>
    public List<CarSpec> Cars { get; } = new List<CarSpec>();

    /// <summary>Every traffic loop.</summary>
    public List<CityLoop> Loops { get; } = new List<CityLoop>();

    /// <summary>Where the truck starts: in a street's right-hand lane, facing +Z.</summary>
    public Vector2 Start { get; }

    /// <summary>Bushes on the sidewalks by the buildings and along the park edges (decorative: not in any block's solids). Empty unless asked for.</summary>
    public List<PropSpec> Bushes { get; } = new List<PropSpec>();

    /// <summary>Hay bales lying in the parks (decorative: not in any block's solids). Empty unless asked for.</summary>
    public List<PropSpec> HayBales { get; } = new List<PropSpec>();

    /// <summary>Storm drains along the street edges (decorative: not in any block's solids).</summary>
    public List<PropSpec> StormDrains { get; } = new List<PropSpec>();

    /// <summary>
    /// Generates the district. The variant counts are how many building and furniture prefabs there are to choose from;
    /// <paramref name="stormDrainVariants"/> is how many storm-drain looks there are (0 = no drains). The drains use their own generator.
    /// </summary>
    public CityLayout(CityTuning tuning, RouteTuning route, int buildingVariants, int furnitureVariants, int stormDrainVariants = 0, bool placeDecor = false)
    {
        _t = tuning;
        _route = route;
        RouteRandom rng = new RouteRandom(tuning.seed);

        float pitch = tuning.Pitch;
        Start = new Vector2(StreetCenter(tuning.blocksX / 2) + tuning.laneOffset, pitch * ((tuning.blocksZ - 1) / 2) + tuning.streetWidth + tuning.blockSize / 2f);

        float w = tuning.boundaryWallThickness, sx = tuning.SizeX, sz = tuning.SizeZ;
        Walls = new[]
        {
            new Rect(-w, -w, sx + 2f * w, w), new Rect(-w, sz, sx + 2f * w, w),
            new Rect(-w, 0f, w, sz), new Rect(sx, 0f, w, sz),
        };

        // Which block is what: the shortcut blocks are picked by a seeded shuffle, the rest are parks or buildings
        Blocks = new CityBlock[tuning.blocksX, tuning.blocksZ];
        List<int> order = new List<int>();
        for (int i = 0; i < tuning.blocksX * tuning.blocksZ; i++) order.Add(i);
        for (int i = order.Count - 1; i > 0; i--)
        {
            int j = rng.Index(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
        int next = 0;
        for (int i = 0; i < order.Count; i++)
        {
            int bx = order[i] % tuning.blocksX, bz = order[i] / tuning.blocksX;
            BlockKind kind = next < tuning.jumpBlocks ? BlockKind.Jump
                : next < tuning.jumpBlocks + tuning.parkPathBlocks ? BlockKind.ParkPath
                : next < tuning.jumpBlocks + tuning.parkPathBlocks + tuning.alleyBlocks ? BlockKind.Alley
                : rng.Next() < tuning.parkChance ? BlockKind.Park : BlockKind.Buildings;
            next++;
            Blocks[bx, bz] = new CityBlock { Bounds = new Rect(bx * pitch + tuning.streetWidth, bz * pitch + tuning.streetWidth, tuning.blockSize, tuning.blockSize), Kind = kind };
        }

        foreach (CityBlock block in Blocks) FillBlock(block, ref rng, buildingVariants);
        foreach (CityBlock block in Blocks) AddFurniture(block, ref rng, furnitureVariants);
        AddStreetHazards(ref rng);
        AddLoops(ref rng);
        if (stormDrainVariants > 0) AddStormDrains(stormDrainVariants);
        if (placeDecor) AddDecor();
    }

    /// <summary>Centre line coordinate of street number i (along either axis).</summary>
    public float StreetCenter(int i) => i * _t.Pitch + _t.streetWidth / 2f;

    /// <summary>What the ground is at a point: outside the district is wall (a building).</summary>
    public SurfaceKind KindAt(Vector2 p)
    {
        if (p.x < 0f || p.y < 0f || p.x >= _t.SizeX || p.y >= _t.SizeZ) return SurfaceKind.Building;
        int bx = Mathf.FloorToInt(p.x / _t.Pitch), bz = Mathf.FloorToInt(p.y / _t.Pitch);
        if (p.x - bx * _t.Pitch < _t.streetWidth || p.y - bz * _t.Pitch < _t.streetWidth) return SurfaceKind.Asphalt;

        CityBlock block = Blocks[bx, bz];
        foreach (BuildingSpec building in block.Buildings)
            if (building.Footprint.Contains(p)) return SurfaceKind.Building;
        if (Contains(block.Canals, p)) return SurfaceKind.Park;
        if (Contains(block.Alleys, p) || Contains(block.Paths, p)) return SurfaceKind.Asphalt;
        return Contains(block.Parks, p) ? SurfaceKind.Park : SurfaceKind.Sidewalk;
    }

    /// <summary>Height of the ground at a point: up the slope of a ramp, 0 elsewhere.</summary>
    public float HeightAt(Vector2 p)
    {
        foreach (HazardSpec ramp in _ramps)
        {
            Vector2 offset = p - ramp.Position;
            float along = Vector2.Dot(offset, ramp.Direction);
            float across = Vector2.Dot(offset, new Vector2(ramp.Direction.y, -ramp.Direction.x));
            if (along >= 0f && along <= _route.rampLength && Mathf.Abs(across) <= ramp.HalfWidth)
                return along / _route.rampLength * _route.rampHeight;
        }
        return 0f;
    }

    /// <summary>The nearest point on a street's right-hand lane to a position, and the heading of that lane (clockwise from +Z).</summary>
    public void NearestRoad(Vector2 p, out Vector2 point, out float heading)
    {
        float cx = StreetCenter(Mathf.Clamp(Mathf.RoundToInt((p.x - _t.streetWidth / 2f) / _t.Pitch), 0, _t.blocksX));
        float cz = StreetCenter(Mathf.Clamp(Mathf.RoundToInt((p.y - _t.streetWidth / 2f) / _t.Pitch), 0, _t.blocksZ));
        float half = _t.streetWidth / 2f;
        if (Mathf.Abs(p.x - cx) <= Mathf.Abs(p.y - cz))
        {
            point = new Vector2(cx + _t.laneOffset, Mathf.Clamp(p.y, half, _t.SizeZ - half));
            heading = 0f;
        }
        else
        {
            point = new Vector2(Mathf.Clamp(p.x, half, _t.SizeX - half), cz - _t.laneOffset);
            heading = Mathf.PI / 2f;
        }
    }

    /// <summary>Adds to the list every solid box (building, trunk, lamp, wall) that may touch the area.</summary>
    public void CollectSolids(Rect area, List<Rect> solids)
    {
        solids.Clear();
        foreach (Rect wall in Walls)
            if (wall.Overlaps(area)) solids.Add(wall);
        int x0 = Mathf.Clamp(Mathf.FloorToInt(area.xMin / _t.Pitch), 0, _t.blocksX - 1), x1 = Mathf.Clamp(Mathf.FloorToInt(area.xMax / _t.Pitch), 0, _t.blocksX - 1);
        int z0 = Mathf.Clamp(Mathf.FloorToInt(area.yMin / _t.Pitch), 0, _t.blocksZ - 1), z1 = Mathf.Clamp(Mathf.FloorToInt(area.yMax / _t.Pitch), 0, _t.blocksZ - 1);
        for (int bx = x0; bx <= x1; bx++)
            for (int bz = z0; bz <= z1; bz++)
                foreach (Rect solid in Blocks[bx, bz].Solids)
                    if (solid.Overlaps(area)) solids.Add(solid);
    }

    // ---- Blocks ----

    private void FillBlock(CityBlock block, ref RouteRandom rng, int buildingVariants)
    {
        Rect inner = Grow(block.Bounds, -_t.sidewalkWidth);
        bool alongX = rng.Next() < 0.5f;
        switch (block.Kind)
        {
            case BlockKind.Buildings:
                AddLots(block, inner, _t.lotsPerSide, _t.lotsPerSide, ref rng, buildingVariants);
                break;
            case BlockKind.Park:
                block.Parks.Add(inner);
                AddTrees(block, inner, ref rng);
                break;
            case BlockKind.Alley:
            {
                Rect strip = Strip(block.Bounds, alongX, _t.alleyWidth);
                block.Alleys.Add(strip);
                // The two rows of buildings either side of the alley
                Rect low = alongX ? Rect.MinMaxRect(inner.xMin, inner.yMin, inner.xMax, strip.yMin) : Rect.MinMaxRect(inner.xMin, inner.yMin, strip.xMin, inner.yMax);
                Rect high = alongX ? Rect.MinMaxRect(inner.xMin, strip.yMax, inner.xMax, inner.yMax) : Rect.MinMaxRect(strip.xMax, inner.yMin, inner.xMax, inner.yMax);
                AddLots(block, low, alongX ? _t.lotsPerSide : 1, alongX ? 1 : _t.lotsPerSide, ref rng, buildingVariants);
                AddLots(block, high, alongX ? _t.lotsPerSide : 1, alongX ? 1 : _t.lotsPerSide, ref rng, buildingVariants);
                AddAlleyHazards(strip, alongX, ref rng);
                break;
            }
            case BlockKind.ParkPath:
            case BlockKind.Jump:
            {
                block.Parks.Add(inner);
                block.Paths.Add(Strip(block.Bounds, alongX, _t.parkPathWidth));
                if (block.Kind == BlockKind.Jump)
                {
                    block.Canals.Add(Strip(block.Bounds, !alongX, _t.canalWidth));
                    // The ramp's lip is at the canal's near edge, pointing across it
                    Vector2 direction = (alongX ? Vector2.right : Vector2.up) * (rng.Next() < 0.5f ? 1f : -1f);
                    Vector2 origin = block.Bounds.center - direction * (_t.canalWidth / 2f + _route.rampLength);
                    HazardSpec ramp = new HazardSpec { Kind = HazardKind.Ramp, Position = origin, Direction = direction, HalfWidth = _t.parkPathWidth / 2f };
                    Hazards.Add(ramp);
                    _ramps.Add(ramp);
                }
                AddTrees(block, inner, ref rng);
                break;
            }
        }
    }

    // Buildings in a grid of lots filling a rectangle
    private void AddLots(CityBlock block, Rect area, int countX, int countZ, ref RouteRandom rng, int variants)
    {
        float lotX = area.width / countX, lotZ = area.height / countZ;
        for (int ix = 0; ix < countX; ix++)
            for (int iz = 0; iz < countZ; iz++)
            {
                Rect footprint = new Rect(area.xMin + ix * lotX, area.yMin + iz * lotZ, lotX, lotZ);
                block.Buildings.Add(new BuildingSpec { Footprint = footprint, Height = rng.Range(_t.buildingHeightMin, _t.buildingHeightMax), Variant = rng.Index(variants) });
                block.Solids.Add(footprint);
            }
    }

    // Trees on a jittered grid, clear of the paths and the canal
    private void AddTrees(CityBlock block, Rect park, ref RouteRandom rng)
    {
        float spacing = _t.treeSpacing, half = _t.treeTrunkHalfSize;
        for (float x = park.xMin + spacing / 2f; x < park.xMax; x += spacing)
            for (float z = park.yMin + spacing / 2f; z < park.yMax; z += spacing)
            {
                Vector2 position = new Vector2(x + rng.Range(-0.3f, 0.3f) * spacing, z + rng.Range(-0.3f, 0.3f) * spacing);
                float yaw = rng.Range(0f, 360f);
                if (!park.Contains(position) || NearAny(block.Paths, position, _t.treeSpacing / 3f) || NearAny(block.Canals, position, _t.treeSpacing / 3f)) continue;
                block.Trees.Add(new PropSpec { Position = position, Variant = 0, Yaw = yaw });
                block.Solids.Add(new Rect(position.x - half, position.y - half, 2f * half, 2f * half));
            }
    }

    // Lamps and hydrants along the four sidewalks, clear of alley and path mouths and the canal
    private void AddFurniture(CityBlock block, ref RouteRandom rng, int variants)
    {
        float inset = _t.furnitureInset, edge = _t.furnitureSpacing / 2f;
        Rect b = block.Bounds;
        for (int side = 0; side < 4; side++)
            for (float t = edge; t <= b.width - edge; t += _t.furnitureSpacing)
            {
                Vector2 position = side == 0 ? new Vector2(b.xMin + inset, b.yMin + t)
                    : side == 1 ? new Vector2(b.xMax - inset, b.yMin + t)
                    : side == 2 ? new Vector2(b.xMin + t, b.yMin + inset)
                    : new Vector2(b.xMin + t, b.yMax - inset);
                int variant = rng.Index(variants);
                if (NearAny(block.Alleys, position, 2f) || NearAny(block.Paths, position, 2f) || NearAny(block.Canals, position, 2f)) continue;
                block.Furniture.Add(new PropSpec { Position = position, Variant = variant });
                float half = variant == 0 ? _t.furnitureHalfSize : _t.hydrantHalfSize;   // variant 0 is the lamp, 1 the hydrant
                block.Solids.Add(new Rect(position.x - half, position.y - half, 2f * half, 2f * half));
            }
    }

    // ---- Hazards ----

    // One roll per street segment (the stretch between two crossings): maybe a hazard in one of its two lanes
    private void AddStreetHazards(ref RouteRandom rng)
    {
        float half = _t.streetWidth / 2f;
        for (int axis = 0; axis < 2; axis++)
        {
            int streets = axis == 0 ? _t.blocksX : _t.blocksZ, segments = axis == 0 ? _t.blocksZ : _t.blocksX;
            Vector2 direction = axis == 0 ? Vector2.up : Vector2.right;
            for (int street = 0; street <= streets; street++)
                for (int segment = 0; segment < segments; segment++)
                {
                    float roll = rng.Next();
                    float along = rng.Range(segment * _t.Pitch + _t.streetWidth + _t.hazardCrossingClear, (segment + 1) * _t.Pitch - _t.hazardCrossingClear);
                    float lane = rng.Next() < 0.5f ? -1f : 1f;
                    float scatter = (rng.Next() - 0.5f) * _t.hazardScatter;
                    float kindRoll = rng.Next() * (_t.speedBumpWeight + _t.oilWeight + _t.potholeWeight + _t.coneWeight);
                    float yaw = rng.Next() * _route.hazardYawRange;
                    if (roll >= _t.hazardChance) continue;

                    float across = StreetCenter(street) + lane * _t.laneOffset + scatter;
                    Vector2 position = axis == 0 ? new Vector2(across, along) : new Vector2(along, across);
                    if (Vector2.Distance(position, Start) < _t.hazardStartClear) continue;

                    HazardKind kind = kindRoll < _t.speedBumpWeight ? HazardKind.SpeedBump
                        : kindRoll < _t.speedBumpWeight + _t.oilWeight ? HazardKind.Oil
                        : kindRoll < _t.speedBumpWeight + _t.oilWeight + _t.potholeWeight ? HazardKind.Pothole : HazardKind.Cone;
                    if (kind == HazardKind.SpeedBump) position = axis == 0 ? new Vector2(StreetCenter(street), along) : new Vector2(along, StreetCenter(street));
                    AddHazard(kind, position, direction, yaw, half);
                }
        }
    }

    private void AddAlleyHazards(Rect strip, bool alongX, ref RouteRandom rng)
    {
        Vector2 direction = alongX ? Vector2.right : Vector2.up;
        float length = alongX ? strip.width : strip.height;
        for (int i = 0; i < _t.alleyHazards; i++)
        {
            float along = length * (i + 1) / (_t.alleyHazards + 1);
            float across = (rng.Next() - 0.5f) * _t.alleyWidth * 0.4f;
            HazardKind kind = rng.Index(3) == 0 ? HazardKind.Cone : rng.Index(2) == 0 ? HazardKind.Pothole : HazardKind.Oil;
            float yaw = rng.Next() * _route.hazardYawRange;
            Vector2 position = alongX ? new Vector2(strip.xMin + along, strip.center.y + across) : new Vector2(strip.center.x + across, strip.yMin + along);
            AddHazard(kind, position, direction, yaw, _t.alleyWidth / 2f);
        }
    }

    // A cone is a line of cones across the way, as on the route
    private void AddHazard(HazardKind kind, Vector2 position, Vector2 direction, float yaw, float halfWidth)
    {
        if (kind != HazardKind.Cone)
        {
            Hazards.Add(new HazardSpec { Kind = kind, Position = position, Direction = direction, Yaw = yaw, HalfWidth = halfWidth });
            return;
        }
        Vector2 right = new Vector2(direction.y, -direction.x);
        for (int k = 0; k < _route.coneCount; k++)
            Hazards.Add(new HazardSpec
            {
                Kind = HazardKind.Cone,
                Position = position + direction * (k * _route.coneSpacing) + right * ((k - (_route.coneCount - 1) / 2f) * _route.coneStagger),
                Direction = direction,
                HalfWidth = halfWidth,
            });
    }

    // ---- Storm drains ----

    // Along each street side, at the kerb between the asphalt and the sidewalk. Own generator (seed + offset), so the layout's stream is untouched.
    // The drain's +z (the kerb side of the model) faces away from the street, towards the sidewalk. The outer sides of the outermost streets
    // face the district wall, not a sidewalk, and get none.
    private void AddStormDrains(int variants)
    {
        RouteRandom rng = new RouteRandom(unchecked(_t.seed ^ (_t.stormDrainSeedOffset * 7919)));
        float edge = _t.streetWidth / 2f - _t.stormDrainEdgeInset;
        for (int axis = 0; axis < 2; axis++)
        {
            int streets = axis == 0 ? _t.blocksX : _t.blocksZ, segments = axis == 0 ? _t.blocksZ : _t.blocksX;
            for (int street = 0; street <= streets; street++)
                for (int side = -1; side <= 1; side += 2)
                {
                    bool facesWall = (street == 0 && side < 0) || (street == streets && side > 0);
                    Vector2 outward = axis == 0 ? new Vector2(side, 0f) : new Vector2(0f, side);
                    float yaw = Mathf.Atan2(outward.x, outward.y) * Mathf.Rad2Deg;
                    for (int segment = 0; segment < segments; segment++)
                    {
                        float from = segment * _t.Pitch + _t.streetWidth + _t.stormDrainCrossingClear, to = (segment + 1) * _t.Pitch - _t.stormDrainCrossingClear;
                        float along = from + rng.Range(0f, _t.stormDrainSpacing);
                        while (along <= to)
                        {
                            float across = StreetCenter(street) + side * edge;
                            Vector2 position = axis == 0 ? new Vector2(across, along) : new Vector2(along, across);
                            int variant = rng.Index(variants);
                            if (!facesWall && DrainIsClear(position)) StormDrains.Add(new PropSpec { Position = position, Variant = variant, Yaw = yaw });
                            along += Mathf.Max(1f, _t.stormDrainSpacing + rng.Range(-_t.stormDrainJitter, _t.stormDrainJitter));
                        }
                    }
                }
        }
    }

    private bool DrainIsClear(Vector2 position)
    {
        float furniture = _t.stormDrainFurnitureClear * _t.stormDrainFurnitureClear, hazard = _t.stormDrainHazardClear * _t.stormDrainHazardClear;
        foreach (HazardSpec h in Hazards)
            if ((h.Position - position).sqrMagnitude < hazard) return false;
        foreach (CityBlock block in Blocks)
        {
            if (Grow(block.Bounds, _t.stormDrainFurnitureClear + 2f).Contains(position) == false) continue;
            foreach (PropSpec item in block.Furniture)
                if ((item.Position - position).sqrMagnitude < furniture) return false;
        }
        return true;
    }

    // ---- Bushes and hay bales ----

    // Own generator (seed + offset), after everything else, so the layout's stream and the drains are untouched. Positions only: the look is picked by the builder.
    private void AddDecor()
    {
        RouteRandom rng = new RouteRandom(unchecked(_t.seed ^ (_t.decorSeedOffset * 104729)));
        foreach (CityBlock block in Blocks)
        {
            bool park = block.Kind == BlockKind.Park || block.Kind == BlockKind.ParkPath || block.Kind == BlockKind.Jump;
            Rect inner = Grow(block.Bounds, -_t.sidewalkWidth);
            Rect line = park ? Grow(inner, -_t.parkBushInset) : Grow(inner, _t.bushInset);
            for (int side = 0; side < 4; side++)
            {
                float length = side < 2 ? line.height : line.width;
                for (float t = rng.Range(0f, _t.bushSpacing); t <= length; t += Mathf.Max(1f, _t.bushSpacing * rng.Range(0.7f, 1.3f)))
                {
                    Vector2 position = side == 0 ? new Vector2(line.xMin, line.yMin + t) : side == 1 ? new Vector2(line.xMax, line.yMin + t)
                        : side == 2 ? new Vector2(line.xMin + t, line.yMin) : new Vector2(line.xMin + t, line.yMax);
                    float roll = rng.Next(), yaw = rng.Range(0f, 360f);
                    if (roll < _t.bushChance && DecorIsClear(block, position, _t.bushSpacing / 3f))
                        Bushes.Add(new PropSpec { Position = position, Yaw = yaw });
                }
            }
            if (!park) continue;
            Rect field = Grow(inner, -3f);
            for (int n = 0; n < _t.hayBalesPerPark; n++)
                for (int attempt = 0; attempt < 10; attempt++)
                {
                    Vector2 position = new Vector2(rng.Range(field.xMin, field.xMax), rng.Range(field.yMin, field.yMax));
                    float yaw = rng.Range(0f, 360f);
                    if (!DecorIsClear(block, position, 6f)) continue;
                    HayBales.Add(new PropSpec { Position = position, Yaw = yaw });
                    break;
                }
        }
    }

    // Clear of alleys, paths, canals, trees, lamps and hydrants, storm drains and the bushes and bales already placed
    private bool DecorIsClear(CityBlock block, Vector2 position, float spacing)
    {
        if (NearAny(block.Alleys, position, _t.decorPathClear) || NearAny(block.Paths, position, _t.decorPathClear) || NearAny(block.Canals, position, _t.decorPathClear)) return false;
        float tree = _t.decorTreeClear * _t.decorTreeClear, near = _t.decorFurnitureClear * _t.decorFurnitureClear, apart = spacing * spacing;
        foreach (PropSpec p in block.Trees)
            if ((p.Position - position).sqrMagnitude < tree) return false;
        foreach (PropSpec p in block.Furniture)
            if ((p.Position - position).sqrMagnitude < near) return false;
        foreach (PropSpec p in StormDrains)
            if ((p.Position - position).sqrMagnitude < near) return false;
        foreach (PropSpec p in Bushes)
            if ((p.Position - position).sqrMagnitude < apart) return false;
        foreach (PropSpec p in HayBales)
            if ((p.Position - position).sqrMagnitude < apart) return false;
        return true;
    }

    // ---- Traffic ----

    // The streets are picked by a seeded shuffle; each gets a ring and its cars
    private void AddLoops(ref RouteRandom rng)
    {
        List<Vector2Int> streets = new List<Vector2Int>();
        for (int axis = 0; axis < 2; axis++)
            for (int i = 0; i <= (axis == 0 ? _t.blocksX : _t.blocksZ); i++) streets.Add(new Vector2Int(axis, i));
        for (int i = streets.Count - 1; i > 0; i--)
        {
            int j = rng.Index(i + 1);
            (streets[i], streets[j]) = (streets[j], streets[i]);
        }

        for (int n = 0; n < Mathf.Min(_t.loopCount, streets.Count); n++)
        {
            CityLoop loop = BuildLoop(streets[n].x, streets[n].y);
            Loops.Add(loop);
            float loopSpeed = rng.Range(_t.loopSpeedMin, _t.loopSpeedMax);
            for (int c = 0; c < _t.carsPerLoop; c++)
            {
                float s = (c + rng.Range(0f, 0.5f)) * loop.Length / _t.carsPerLoop;
                float kindRoll = rng.Next();
                bool tractor = kindRoll < _t.tractorChance;
                bool van = !tractor && kindRoll < _t.tractorChance + _t.vanChance;
                int color = rng.Index(_route.carColors.Length);
                if (Vector2.Distance(loop.ToWorld(s, 0f), Start) < _t.hazardStartClear) continue;
                Cars.Add(new CarSpec
                {
                    Loop = loop,
                    S = s,
                    Speed = tractor ? _route.tractorSpeed : loopSpeed,
                    Kind = tractor ? CarKind.Tractor : van ? CarKind.Van : CarKind.Sedan,
                    ColorIndex = color,
                });
            }
        }
    }

    // Out along the right-hand lane, round the far end, back along the other lane, round the near end
    private CityLoop BuildLoop(int axis, int street)
    {
        Vector2 direction = axis == 0 ? Vector2.up : Vector2.right;
        Vector2 right = new Vector2(direction.y, -direction.x);
        float centre = StreetCenter(street), half = _t.streetWidth / 2f, offset = _t.laneOffset;
        Vector2 near = axis == 0 ? new Vector2(centre, half) : new Vector2(half, centre);
        Vector2 far = axis == 0 ? new Vector2(centre, _t.SizeZ - half) : new Vector2(_t.SizeX - half, centre);

        List<Vector2> points = new List<Vector2> { near + right * offset };
        AddHalfCircle(points, far, direction, right, offset, 0f);
        AddHalfCircle(points, near, direction, right, offset, Mathf.PI);
        points.RemoveAt(points.Count - 1);   // the closing point is the first one again
        return new CityLoop(points);
    }

    // Points of a half circle round a centre, from angle a0 to a0 + pi (0 = right-hand lane, pi = left-hand lane), ends included
    private void AddHalfCircle(List<Vector2> points, Vector2 centre, Vector2 direction, Vector2 right, float radius, float a0)
    {
        for (int k = 0; k <= _t.turnWaypoints + 1; k++)
        {
            float a = a0 + Mathf.PI * k / (_t.turnWaypoints + 1);
            points.Add(centre + right * (radius * Mathf.Cos(a)) + direction * (radius * Mathf.Sin(a)));
        }
    }

    // ---- Helpers ----

    private static Rect Grow(Rect r, float m) => new Rect(r.xMin - m, r.yMin - m, r.width + 2f * m, r.height + 2f * m);

    // A strip across a whole block, centred, of a width: along x (a long strip in x) or along z
    private static Rect Strip(Rect bounds, bool alongX, float width) => alongX
        ? new Rect(bounds.xMin, bounds.center.y - width / 2f, bounds.width, width)
        : new Rect(bounds.center.x - width / 2f, bounds.yMin, width, bounds.height);

    private static bool Contains(List<Rect> rects, Vector2 p)
    {
        foreach (Rect r in rects)
            if (r.Contains(p)) return true;
        return false;
    }

    private static bool NearAny(List<Rect> rects, Vector2 p, float margin)
    {
        foreach (Rect r in rects)
            if (Grow(r, margin).Contains(p)) return true;
        return false;
    }
}
