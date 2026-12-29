using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    internal enum ExpansionKind { Retail, FoodCourt, Anchor, PlayCenter, ExpoHall, TransitLobby, Courtyard }

    internal sealed class MallLayout
    {
        public const float SectionSize = 58f;
        public const float StarterSize = 56f;
        private const float DoorDistanceMargin = 16f;
        internal static readonly Vector2Int CourtyardGrid = Vector2Int.up;
        internal static readonly Vector2Int OfficeGrid = Vector2Int.right;
        private static readonly Vector2Int[] Approaches =
            { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        internal sealed class Section
        {
            public Transform Root { get; }
            public MallExpansionGate[] Gates { get; }
            public ExpansionKind Kind { get; }
            public bool FoodCourt => Kind == ExpansionKind.FoodCourt;
            public MallArchitecture.RetailRoof Roof { get; }
            internal MallArchitecture.OfficeSign Sign { get; }
            public Light[] FixtureLights { get; }
            public MallCustomerSeat[] Seats { get; }

            public Section(Transform root, MallExpansionGate[] gates, ExpansionKind kind, MallArchitecture.RetailRoof roof,
                Light[] fixtureLights, MallArchitecture.OfficeSign sign)
            {
                Root = root;
                Sign = sign;
                Gates = gates;
                Kind = kind;
                Roof = roof;
                FixtureLights = fixtureLights;
                Seats = root.GetComponentsInChildren<MallCustomerSeat>(true);
            }
        }

        private readonly Dictionary<Vector2Int, Section> sections = new();
        private readonly MallArt art;
        private readonly List<MallExpansionGate> availableVisitorDoors = new();
        private readonly (MallExpansionGate Gate, float SquaredDistance)[] nearbyDoors = new (MallExpansionGate, float)[4];
        private readonly Vector3[] doorPathCorners = new Vector3[16];
        private NavMeshPath doorPath;
        private (Vector2Int Cell, string Title, string Status)? eventSign;

        public Transform Geometry { get; }
        public Transform OfficeRoot { get; }
        public Transform LeasingEntrance { get; }
        internal MallPromotionDisplay[] PromotionDisplays { get; }
        public Transform Entrance { get; private set; }
        public Transform Exit { get; private set; }
        internal bool PublicDoorsOpen { get; private set; }
        public int SectionCount => sections.Count;
        public int ExpansionCount => SectionCount - 2;
        private bool retailCeilingsRaised;
        private bool publicAccessLimited;
        private bool fittedSecurityCameras;
        private float fixtureBrightness = 1f;
        private Color fixtureTint = MallArchitecture.FixtureLightColor;

        public MallLayout(Transform geometry, MallArt mallArt)
        {
            Geometry = geometry;
            art = mallArt;
            var starter = AddSection(Vector2Int.zero);
            PromotionDisplays = starter.Root.GetComponentsInChildren<MallPromotionDisplay>(true);
            var office = AddSection(OfficeGrid);
            OfficeRoot = office.Root;
            LeasingEntrance = System.Array.Find(office.Gates, gate => gate.Direction == Vector2Int.left).StaffArrival;
        }

        public bool CanExpand(MallExpansionGate gate) => gate != null &&
            sections.TryGetValue(gate.Section, out var owner) && System.Array.IndexOf(owner.Gates, gate) >= 0 &&
            !sections.ContainsKey(gate.Destination);

        internal bool HasSection(Vector2Int cell) => sections.ContainsKey(cell);

        public Section AddSection(Vector2Int grid, ExpansionKind kind = ExpansionKind.Retail, bool refreshTopology = true)
        {
            var root = MallArt.Group(Geometry, $"Section {Label(grid)}", new Vector3(grid.x, 0, grid.y) * SectionSize);
            var roof = grid == OfficeGrid || kind != ExpansionKind.Retail ? null : new MallArchitecture.RetailRoof();
            var approach = kind is ExpansionKind.Anchor or ExpansionKind.PlayCenter or ExpansionKind.ExpoHall or ExpansionKind.TransitLobby ?
                System.Array.Find(Approaches, direction => sections.ContainsKey(grid + direction)) : Vector2Int.zero;
            var right = new Vector2Int(approach.y, -approach.x);
            bool exhibitionOnLeft = kind == ExpansionKind.ExpoHall && sections.ContainsKey(grid + right) &&
                !sections.ContainsKey(grid - right);
            Light[] fixtureLights;
            MallArchitecture.OfficeSign sign = null;
            var gates = grid == OfficeGrid
                ? MallOfficeBuilding.Build(root, art, out fixtureLights)
                : MallArchitecture.Build(root, art, grid, Width(grid, kind), kind, roof, approach, exhibitionOnLeft, out fixtureLights, out sign);
            if (retailCeilingsRaised)
                roof?.Raise();
            if (fittedSecurityCameras)
                roof?.FitCameras();
            var section = new Section(root, gates, kind, roof, fixtureLights, sign);
            SetSectionBrightness(section);
            foreach (var gate in section.Gates)
            {
                if (!sections.TryGetValue(gate.Destination, out var neighbor))
                    continue;

                var opposite = System.Array.Find(neighbor.Gates, other => other.Destination == grid);
                if (grid == OfficeGrid || neighbor.Root == OfficeRoot)
                    MallOfficeBuilding.Connect(art, gate, opposite);
                else
                    MallArchitecture.Connect(art, gate, opposite);
            }
            sections.Add(grid, section);
            if (refreshTopology)
                RefreshTopology();
            return section;
        }

        public void RaiseRetailCeilings()
        {
            retailCeilingsRaised = true;
            foreach (var section in sections.Values)
                section.Roof?.Raise();
            foreach (var section in sections.Values)
                foreach (var gate in section.Gates)
                    gate.RefreshCeiling();
        }

        public void InstallRetailCameras()
        {
            fittedSecurityCameras = true;
            foreach (var section in sections.Values)
                section.Roof?.FitCameras();
        }

        public bool HasCameraCoverage(Vector3 position) =>
            sections.TryGetValue(CellAt(position), out var section) && section.Roof?.CamerasFitted == true;

        internal void SetFixtureBrightness(float brightness, bool efficient)
        {
            fixtureBrightness = brightness;
            fixtureTint = efficient ? new Color(1f, 0.94f, 0.83f) : MallArchitecture.FixtureLightColor;
            foreach (var section in sections.Values)
                SetSectionBrightness(section);
        }

        private void SetSectionBrightness(Section section)
        {
            foreach (var light in section.FixtureLights)
            {
                light.intensity = MallArchitecture.FixtureLightIntensity * fixtureBrightness;
                light.color = fixtureTint;
            }
        }

        public void RollBack(Vector2Int grid, bool refreshTopology = true)
        {
            var section = sections[grid];
            section.Root.gameObject.SetActive(false);
            Object.Destroy(section.Root.gameObject);
            sections.Remove(grid);
            if (refreshTopology)
                RefreshTopology();
        }

        internal void RefreshTopology()
        {
            RefreshLinks();
            if (sections.ContainsKey(OfficeGrid))
                ApplyOfficeRoutes(RoutesToward(OfficeGrid));
            if (eventSign.HasValue)
                RefreshEventSigns();
        }

        public Bounds NavigationBounds()
        {
            var size = new Vector3(SectionSize + 8f, 12f, SectionSize + 8f);
            var bounds = new Bounds(Geometry.position + Vector3.up * 3f, size);
            foreach (var section in sections.Values)
                bounds.Encapsulate(new Bounds(section.Root.position + Vector3.up * 3f, size));
            return bounds;
        }

        public void VisitorDoors(Vector3 shopPosition, out Transform entry, out Transform exit)
        {
            var entryGate = ClosestDoor(shopPosition, Vector2Int.down, null);
            var exitGate = ClosestDoor(shopPosition, Vector2Int.up, entryGate);
            entry = entryGate != null ? entryGate.VisitorPoint : Entrance;
            exit = exitGate != null ? exitGate.VisitorPoint : Exit;
        }

        public Transform VisitorEntry(Vector3 position) =>
            ShorterVisitorDoor(position, ClosestDoor(position, Vector2Int.down, null))?.VisitorPoint ?? Entrance;

        public Transform VisitorExit(Vector3 position) =>
            ShorterVisitorDoor(position, ClosestDoor(position, Vector2Int.zero, null))?.VisitorPoint ?? Exit;

        internal MallCustomerSeat SavedSeat(Vector3 approach)
        {
            if (!sections.TryGetValue(CellAt(approach), out var section)) return null;
            foreach (var seat in section.Seats)
                if (seat.Available && (seat.Approach - approach).sqrMagnitude < 0.01f)
                    return seat;
            return null;
        }

        internal MallCustomerSeat FindSeat(Vector3 shopPosition, Vector3 visitorPosition, bool dining)
        {
            if (!sections.TryGetValue(CellAt(shopPosition), out var section))
                return null;

            MallCustomerSeat closest = null;
            float distance = dining ? float.PositiveInfinity : 18f * 18f;
            foreach (var seat in section.Seats)
            {
                float candidate = (seat.Approach - visitorPosition).sqrMagnitude;
                if (seat.HasTable != dining || !seat.Available || candidate >= distance)
                    continue;
                closest = seat;
                distance = candidate;
            }
            return closest;
        }

        public bool RestrictPublicAccess(bool restricted)
        {
            if (publicAccessLimited == restricted)
                return false;
            publicAccessLimited = restricted;
            RefreshLinks();
            return true;
        }

        internal void SetPublicDoorsOpen(bool open) => PublicDoorsOpen = open;

        public Vector2Int CellAt(Vector3 position)
        {
            Vector3 local = Geometry.InverseTransformPoint(position);
            return Vector2Int.RoundToInt(new Vector2(local.x, local.z) / SectionSize);
        }

        internal bool TryGetSectionCenter(Vector2Int cell, out Vector3 center)
        {
            if (sections.TryGetValue(cell, out var section))
            {
                center = section.Root.position;
                return true;
            }
            center = default;
            return false;
        }

        internal bool IsInsideSection(Vector3 position)
        {
            var cell = CellAt(position);
            if (!sections.TryGetValue(cell, out var section))
                return false;
            Vector3 local = section.Root.InverseTransformPoint(position);
            if (cell == OfficeGrid)
                return MallOfficeBuilding.Contains(local);
            float edge = Width(cell, section.Kind) * 0.5f - 0.5f;
            return Mathf.Abs(local.x) < edge && Mathf.Abs(local.z) < edge;
        }

        private MallExpansionGate ClosestDoor(Vector3 shopPosition, Vector2Int preferredDirection, MallExpansionGate excluded)
        {
            MallExpansionGate best = null;
            float bestScore = float.PositiveInfinity;
            foreach (var gate in availableVisitorDoors)
            {
                if (gate == excluded)
                    continue;
                float score = (gate.VisitorPoint.position - shopPosition).sqrMagnitude;
                if (preferredDirection != Vector2Int.zero && gate.Direction != preferredDirection)
                    score += 26f;
                if (score < bestScore)
                {
                    best = gate;
                    bestScore = score;
                }
            }
            return best;
        }

        private MallExpansionGate ShorterVisitorDoor(Vector3 position, MallExpansionGate closest)
        {
            if (closest == null || closest.Section == CellAt(position))
                return closest;

            // A door in another wing can look close through the storefront walls.
            nearbyDoors[0] = (closest, (closest.VisitorPoint.position - position).sqrMagnitude);
            int count = 1;
            foreach (var gate in availableVisitorDoors)
            {
                if (gate == closest)
                    continue;
                float distance = (gate.VisitorPoint.position - position).sqrMagnitude;
                int index = Mathf.Min(count, nearbyDoors.Length - 1);
                if (count == nearbyDoors.Length && distance >= nearbyDoors[index].SquaredDistance)
                    continue;
                while (index > 1 && distance < nearbyDoors[index - 1].SquaredDistance)
                {
                    nearbyDoors[index] = nearbyDoors[index - 1];
                    index--;
                }
                nearbyDoors[index] = (gate, distance);
                count = Mathf.Min(count + 1, nearbyDoors.Length);
            }
            if (count < 2 || Mathf.Sqrt(nearbyDoors[1].SquaredDistance) - Mathf.Sqrt(nearbyDoors[0].SquaredDistance) > DoorDistanceMargin ||
                !NavMesh.SamplePosition(position, out var origin, 0.8f, NavMesh.AllAreas))
                return closest;

            float bestDistance = float.PositiveInfinity;
            var best = closest;
            for (int i = 0; i < count && nearbyDoors[i].SquaredDistance < bestDistance * bestDistance; i++)
            {
                var candidate = nearbyDoors[i].Gate;
                float distance = DoorPathDistance(origin.position, candidate.VisitorPoint.position);
                if (distance >= bestDistance)
                    continue;
                best = candidate;
                bestDistance = distance;
            }
            return best;
        }

        private float DoorPathDistance(Vector3 start, Vector3 destination)
        {
            doorPath ??= new NavMeshPath();
            if (!NavMesh.SamplePosition(destination, out var goal, 0.8f, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(start, goal.position, NavMesh.AllAreas, doorPath) ||
                doorPath.status != NavMeshPathStatus.PathComplete)
                return float.PositiveInfinity;

            int count = doorPath.GetCornersNonAlloc(doorPathCorners);
            var corners = count < doorPathCorners.Length ? doorPathCorners : doorPath.corners;
            if (corners != doorPathCorners)
                count = corners.Length;
            float length = 0f;
            for (int i = 1; i < count; i++)
                length += Vector3.Distance(corners[i - 1], corners[i]);
            return length;
        }

        public static string Label(Vector2Int grid)
        {
            if (grid == Vector2Int.zero)
                return "HUB";
            if (grid == OfficeGrid)
                return "OFFICES";

            string column = grid.x == 0 ? "" : $"{(grid.x > 0 ? "E" : "W")}{Mathf.Abs(grid.x)}";
            string row = grid.y == 0 ? "" : $"{(grid.y > 0 ? "N" : "S")}{Mathf.Abs(grid.y)}";
            return column + row;
        }

        internal float Width(Vector2Int grid) => Width(grid, sections[grid].Kind);
        private static float Width(Vector2Int grid, ExpansionKind kind) =>
            kind == ExpansionKind.Courtyard ? SectionSize : kind == ExpansionKind.Retail ? StarterSize : 50f;

        // Route between consecutive ceiling arrows over walkable floor. Doors, islands
        // and the final walk to the owner can make two equal block counts differ.
        internal void RefreshOfficeSigns(Vector3 meetingSpot)
        {
            var next = new Dictionary<Vector2Int, Vector2Int>();
            var distance = new Dictionary<Vector2Int, float> { [OfficeGrid] = 0f };
            var pending = new HashSet<Vector2Int> { OfficeGrid };
            var visited = new HashSet<Vector2Int>();
            while (pending.Count > 0)
            {
                Vector2Int current = default;
                float best = float.PositiveInfinity;
                foreach (var cell in pending)
                    if (distance[cell] < best)
                    {
                        best = distance[cell];
                        current = cell;
                    }
                pending.Remove(current);
                visited.Add(current);
                var from = current == OfficeGrid ? meetingSpot : sections[current].Root.position;
                if (!NavMesh.SamplePosition(from, out var floor, 1f, NavMesh.AllAreas))
                    continue;
                foreach (var gate in sections[current].Gates)
                {
                    var neighbor = gate.Destination;
                    if (!gate.IsLinked || visited.Contains(neighbor))
                        continue;
                    float candidate = best + DoorPathDistance(floor.position, sections[neighbor].Root.position);
                    if (!float.IsFinite(candidate) || distance.TryGetValue(neighbor, out float known) && candidate >= known)
                        continue;
                    distance[neighbor] = candidate;
                    next[neighbor] = current;
                    pending.Add(neighbor);
                }
            }
            // If Unity cannot sample a section, keep the connected gate route for the whole graph.
            ApplyOfficeRoutes(next.Count == sections.Count - 1 ? next : RoutesToward(OfficeGrid));
        }

        private void ApplyOfficeRoutes(Dictionary<Vector2Int, Vector2Int> routes)
        {
            foreach (var pair in sections)
            {
                if (pair.Key == OfficeGrid || !routes.TryGetValue(pair.Key, out var next))
                    continue;
                pair.Value.Sign.PointTo(next - pair.Key);
                foreach (var gate in pair.Value.Gates)
                    gate.MarkOfficeRoute(gate.IsLinked && gate.Destination != OfficeGrid && gate.Destination == next);
            }
        }

        internal void SetEventRoute(Vector2Int? destination = null, string title = null, string status = null)
        {
            (Vector2Int Cell, string Title, string Status)? route = destination.HasValue ? (destination.Value, title, status) : null;
            if (eventSign == route)
                return;
            eventSign = route;
            RefreshEventSigns();
        }

        private void RefreshEventSigns()
        {
            var venue = eventSign.GetValueOrDefault();
            var routes = eventSign.HasValue ? RoutesToward(venue.Cell) : null;
            foreach (var pair in sections)
            {
                Vector2Int next = default;
                bool hasRoute = routes != null && pair.Key != venue.Cell && routes.TryGetValue(pair.Key, out next);
                foreach (var gate in pair.Value.Gates)
                    gate.ShowEventRoute(art, hasRoute && gate.IsLinked && gate.Destination == next ? venue.Title : null, venue.Status);
            }
        }

        internal bool TryBuildSectionRoute(Vector3 origin, Vector3 destination, out Vector3[] waypoints,
            List<Vector3> corners = null)
        {
            waypoints = null;
            corners?.Clear();
            var current = CellAt(origin);
            var goal = CellAt(destination);
            if (current == goal || !sections.ContainsKey(current) || !sections.ContainsKey(goal))
                return false;

            var routes = RoutesToward(goal);
            var points = new List<Vector3>();
            var path = new NavMeshPath();
            Vector3 previous = origin;
            while (current != goal)
            {
                if (!routes.TryGetValue(current, out var next))
                    return false;
                var gate = System.Array.Find(sections[current].Gates, candidate => candidate.IsLinked && candidate.Destination == next);
                if (gate == null || !AddSegment(gate.VisitorPoint.position))
                    return false;
                current = next;
            }

            if (!AddSegment(destination))
                return false;
            waypoints = points.ToArray();
            return true;

            bool AddSegment(Vector3 waypoint)
            {
                if (!MallWalkRoute.HasPath(previous, waypoint, path))
                    return false;
                if (corners != null)
                {
                    var segment = path.corners;
                    for (int i = corners.Count == 0 ? 0 : 1; i < segment.Length; i++)
                        corners.Add(segment[i]);
                }
                previous = waypoint;
                points.Add(waypoint);
                return true;
            }
        }

        // Use the mall's actual door links, including unusual layouts around special sections.
        internal bool FindNearestSection(Vector2Int start, System.Predicate<Vector2Int> accept, int seed,
            out Vector2Int result)
        {
            result = default;
            if (!sections.ContainsKey(start)) return false;
            var seen = new HashSet<Vector2Int> { start };
            var frontier = new Queue<Vector2Int>();
            frontier.Enqueue(start);
            while (frontier.TryDequeue(out var current))
            {
                var gates = sections[current].Gates;
                for (int i = 0; i < gates.Length; i++)
                {
                    var gate = gates[(i + seed % gates.Length) % gates.Length];
                    if (!gate.IsLinked || !seen.Add(gate.Destination)) continue;
                    if (accept(gate.Destination))
                    {
                        result = gate.Destination;
                        return true;
                    }
                    frontier.Enqueue(gate.Destination);
                }
            }
            return false;
        }

        private Dictionary<Vector2Int, Vector2Int> RoutesToward(Vector2Int destination)
        {
            var routes = new Dictionary<Vector2Int, Vector2Int> { [destination] = destination };
            var search = new Queue<Vector2Int>();
            search.Enqueue(destination);
            while (search.TryDequeue(out var current))
                foreach (var gate in sections[current].Gates)
                    if (gate.IsLinked && routes.TryAdd(gate.Destination, current))
                        search.Enqueue(gate.Destination);
            return routes;
        }

        private string ConnectedSectionLabel(Vector2Int grid)
        {
            if (!sections.TryGetValue(grid, out var section))
                return null;
            if (grid == OfficeGrid) return "OFFICE";
            if (grid == Vector2Int.zero) return "MAIN MALL";
            return section.Kind switch
            {
                ExpansionKind.FoodCourt => "FOOD COURT",
                ExpansionKind.Anchor => "BIG BOX",
                ExpansionKind.Courtyard => "COURTYARD",
                ExpansionKind.PlayCenter => "PLAY CENTER",
                ExpansionKind.ExpoHall => "EXPO HALL",
                ExpansionKind.TransitLobby => "SHUTTLE STATION",
                _ => "SHOPS"
            };
        }

        private void RefreshLinks()
        {
            availableVisitorDoors.Clear();
            int lowest = 0;
            int highest = 0;
            foreach (var grid in sections.Keys)
                if (grid.x == 0)
                {
                    lowest = Mathf.Min(lowest, grid.y);
                    highest = Mathf.Max(highest, grid.y);
                }

            foreach (var pair in sections)
            {
                foreach (var gate in pair.Value.Gates)
                {
                    string label = null;
                    if (pair.Key == new Vector2Int(0, lowest) && gate.Direction == Vector2Int.down)
                    {
                        Entrance = gate.VisitorPoint;
                        label = "SOUTH ENTRY";
                    }
                    else if (pair.Key == new Vector2Int(0, highest) && gate.Direction == Vector2Int.up)
                    {
                        Exit = gate.VisitorPoint;
                        label = "NORTH EXIT";
                    }
                    bool restricted = publicAccessLimited && label == null;
                    gate.SetLink(ConnectedSectionLabel(gate.Destination));
                    if (pair.Key != OfficeGrid && !gate.IsLinked && !restricted)
                        availableVisitorDoors.Add(gate);
                }
            }
        }
    }
}
