using Priority_Queue;
using System.Collections;
using System.Collections.Immutable;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Media;

namespace Jump_Bruteforcer
{
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct SearchNode
    {
        private const int XMask = 0x3ff;
        private const int FlagsShift = 10;
        private const int JumpsShift = 18;

        private readonly double y;
        private readonly double vSpeed;
        private readonly int packedXAndFlags;
        private readonly int nodeIndex;

        public SearchNode(State state, int nodeIndex)
        {
            Debug.Assert((uint)state.X <= XMask);
            y = state.Y;
            vSpeed = state.VSpeed;
            packedXAndFlags = state.X
                | ((int)(byte)state.Flags << FlagsShift)
                | ((int)state.JumpsLeft << JumpsShift);
            this.nodeIndex = nodeIndex;
        }

        public int X => packedXAndFlags & XMask;
        public double Y => y;
        public int RoundedY => (int)Math.Round(y);
        public Bools Flags => (Bools)(byte)(packedXAndFlags >> FlagsShift);
        public byte JumpsLeft => (byte)(packedXAndFlags >> JumpsShift);
        public int NodeIndex => nodeIndex;
        public State State => new() { X = X, Y = y, VSpeed = vSpeed, Flags = Flags, JumpsLeft = JumpsLeft };

        public bool IsGoal((int x, int y) goal) =>
            MapWrap.DistX(X, goal.x) <= 1 & MapWrap.DistY(RoundedY, goal.y) == 0;
        internal static uint DecodePathCost(ulong priority, uint distance) =>
            unchecked((uint)(priority >> 32) - distance);
    }

    public class Search : INotifyPropertyChanged
    {
        private (int x, double y) start;
        private (int x, int y) goal;
        private string _strat = "";
        private CollisionMap _collisionMap = new(new Dictionary<(int, int), CollisionType>(), null);
        private PointCollection playerPath = new();
        private double startingVSpeed = 0;
        private bool startInvertedGravity = false;
        private String nodesVisited = "";
        private String timeTaken = "";
        private String macro = "";
        private string _pendingStrat = "";
        private List<Input>? _lastInputs;
        private bool _lastSuccess;
        private PointCollection? _pendingPath;
        private (int x, int y) _pendingGoal;
        private int _pendingNodes;
        private string _pendingTime = "";
        private string _pendingMacro = "";
        private bool _pendingSuccess;
        private PriorityQueue<SearchNode, ulong>? _pendingOpenSet;
        private int[]? _pendingClosedStates;
        private int[]? _pendingInvertedClosedStates;
        private readonly object _snapshotLock = new();
        private int[]? _liveClosedStates;
        private int[]? _liveInvertedClosedStates;
        private PriorityQueue<SearchNode, ulong>? _liveOpenSet;
        public PointCollection PlayerPath { get { return playerPath; } set { playerPath = value; OnPropertyChanged(); } }
        public int StartX { get { return start.x; } set { start.x = value; OnPropertyChanged(); } }
        public double StartY { get { return start.y; } set { start.y = value; OnPropertyChanged(); OnPropertyChanged(nameof(DisplayStartY)); } }
        public int GoalX { get { return goal.x; } set { goal.x = Math.Clamp(value, 0, Map.WIDTH - 1); OnPropertyChanged(); } }
        public int GoalY { get { return goal.y; } set { goal.y = Math.Clamp(value, 0, Map.HEIGHT - 1); OnPropertyChanged(); } }
        public string Strat { get { return _strat; } set { _strat = value; OnPropertyChanged(); } }
        public String NodesVisited { get { return nodesVisited; } set { nodesVisited = value; OnPropertyChanged(); } }
        public CollisionMap CollisionMap { get { return _collisionMap; } set { _collisionMap = value; } }
        public double StartingVSpeed { get { return startingVSpeed; } set { startingVSpeed = value; OnPropertyChanged(); } }
        public bool StartInvertedGravity { get { return startInvertedGravity; } set { startInvertedGravity = value; OnPropertyChanged(nameof(DisplayStartY)); } }
        /// <summary>
        /// Display Y for the start marker.
        /// Under inverted gravity the engine vertically mirrors the player hitbox origin,
        /// so the visual equivalent point is 3 pixels lower than the logical Y.
        /// </summary>
        public double DisplayStartY => startInvertedGravity ? start.y + 3 : start.y;
        public String TimeTaken { get { return timeTaken; } set { timeTaken = value; OnPropertyChanged(); } }
        public String Macro { get { return macro; } set { macro = value; } }
        // Numeric timings exclude map loading and result rendering/export.
        public TimeSpan FloodFillElapsed { get; private set; }
        public TimeSpan SearchElapsed { get; private set; }
        public int VisitedPlaneCount { get; private set; }
        public long VisitedBitmapBytes { get; private set; }
        public int VisitedOverflowCount { get; private set; }
        public int PathLinkCount { get; private set; }
        public long PathLinkPackedBytes { get; private set; }
        public int PathLinkWideCount { get; private set; }
        public long PathLinkWideBytes { get; private set; }
        public long PathLinkTotalBytes { get; private set; }
        public event PropertyChangedEventHandler? PropertyChanged;


        private void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public Search((int, double) start, (int, int) goal, CollisionMap collision)
        {
            this.start = start;
            this.goal = goal;
            CollisionMap = collision;
        }


        //inadmissable heuristic because of y position rounding
        public uint Distance(PlayerNode n)
        {
            return goalDistanceCells[PixelIndex(n.State.X, (int)Math.Round(n.State.Y))];
        }

        public readonly uint[,] GoalDistance = new uint[Map.WIDTH, Map.HEIGHT];
        private readonly uint[] goalDistanceCells = new uint[Map.WIDTH * Map.HEIGHT + 1];

        public void FloodFill()
        {
            HashSet<(int, int)> CurrentGoalPixels;
            if (goal.x + 1 == Map.WIDTH)
            {
                CurrentGoalPixels = new() { { goal }, { (goal.x - 2, goal.y) }, { (goal.x - 1, goal.y) } };
            }
            else if (goal.x - 1 < 0)
            {
                CurrentGoalPixels = new() { { goal }, { (goal.x + 2, goal.y) }, { (goal.x + 1, goal.y) } };
            }
            else
            {
                CurrentGoalPixels = new() { { goal }, { (goal.x + 1, goal.y) }, { (goal.x - 1, goal.y) } };
            }

            for (int X = 0; X < Map.WIDTH; X++)
            {
                for (int Y = 0; Y < Map.HEIGHT; Y++)
                {
                    GoalDistance[X, Y] = uint.MaxValue;
                    goalDistanceCells[PixelIndex(X, Y)] = uint.MaxValue;
                }
            }

            HashSet<(int X, int Y)> NewPositions = new(), Temp;

            foreach ((int X, int Y) GoalPos in CollisionMap.goalPixels.Union(CurrentGoalPixels))
            {
                // Only seed positions the player can actually occupy.
                // When a goal pixel's edge exactly coincides with a Solid (black) or Killer (red)
                // edge, the dilated collision map marks it as colliding. Seeding such pixels
                // would incorrectly mark nearby free space as close to the goal, causing the
                // search to waste time trying to reach unreachable endpoints.
                if ((uint)GoalPos.X >= (uint)Map.WIDTH || (uint)GoalPos.Y >= (uint)Map.HEIGHT)
                    continue;
                CollisionType col = CollisionMap.Collision[GoalPos.X, GoalPos.Y];
                if ((col & (CollisionType.Killer | CollisionType.Solid)) != CollisionType.None)
                    continue;

                GoalDistance[GoalPos.X, GoalPos.Y] = 0;
                goalDistanceCells[PixelIndex(GoalPos.X, GoalPos.Y)] = 0;
                NewPositions.Add(GoalPos);
            }

            int MaxHSpeed = PhysicsParams.WalkSpeed,
                MaxVSpeedDown = (int)Math.Ceiling(PhysicsParams.MaxVSpeed + PhysicsParams.Gravity),
                MaxVSpeedUp = (int)Math.Ceiling(Math.Abs(PhysicsParams.FirstJump) + PhysicsParams.Gravity);
            uint Distance = 1;

            while (NewPositions.Count > 0)
            {
                Temp = new HashSet<(int X, int Y)>(NewPositions);
                NewPositions.Clear();

                // floodfill
                foreach ((int X, int Y) Pos in Temp)
                {
                    int MinX = MapWrap.Horizontal ? Pos.X - MaxHSpeed : Math.Max(Pos.X - MaxHSpeed, 0),
                        MaxX = MapWrap.Horizontal ? Pos.X + MaxHSpeed : Math.Min(Pos.X + MaxHSpeed, Map.WIDTH - 1),
                        MinY = MapWrap.Vertical ? Pos.Y - MaxVSpeedDown : Math.Max(Pos.Y - MaxVSpeedDown, 0),
                        MaxY = MapWrap.Vertical ? Pos.Y + MaxVSpeedUp : Math.Min(Pos.Y + MaxVSpeedUp, Map.HEIGHT - 1);

                    for (int X = MinX; X <= MaxX; X++)
                    {
                        int wx = MapWrap.WrapX(X);
                        if (!MapWrap.InBounds(wx, 0) && !MapWrap.Vertical) continue;
                        for (int Y = MinY; Y <= MaxY; Y++)
                        {
                            int wy = MapWrap.WrapY(Y);
                            if (!MapWrap.InBounds(wx, wy)) continue;
                            if (GoalDistance[wx, wy] == uint.MaxValue && !(CollisionMap.Collision[wx, wy].HasFlag(CollisionType.Killer) || CollisionMap.Collision[wx, wy].HasFlag(CollisionType.Solid)))
                            {
                                GoalDistance[wx, wy] = Distance;
                                goalDistanceCells[PixelIndex(wx, wy)] = Distance;
                                NewPositions.Add((wx, wy));
                            }
                        }
                    }
                }

                Distance++;
            }
        }


        public SearchResult RunAStar(CancellationToken cancellationToken = default, Action<int, TimeSpan>? progress = null)
        {
            var startTime = Stopwatch.GetTimestamp();
            FloodFillElapsed = TimeSpan.Zero;
            SearchElapsed = TimeSpan.Zero;
            VisitedPlaneCount = 0;
            VisitedBitmapBytes = 0;
            VisitedOverflowCount = 0;
            PathLinkCount = 0;
            PathLinkPackedBytes = 0;
            PathLinkWideCount = 0;
            PathLinkWideBytes = 0;
            PathLinkTotalBytes = 0;
            // FloodFill is performed by the caller on the UI thread so the heuristic map can be drawn safely
            FloodFillElapsed = Stopwatch.GetElapsedTime(startTime);
            var searchStartTime = Stopwatch.GetTimestamp();

            Player.ActiveGoal = goal;
            Bools rootFlags = Bools.CanDJump | Bools.FacingRight;
            if (startInvertedGravity)
                rootFlags |= Bools.InvertedGravity;
            PlayerNode root = new PlayerNode(start.x, start.y, startingVSpeed, rootFlags);

            root.PathCost = 0;
            int nodesVisited;
            uint timestamp = uint.MaxValue;

            var openSet = new PriorityQueue<SearchNode, ulong>();
            var pathLinks = new PathLinkStore();
            var visitedStateKeys = new VisitedStateSet();
            var neighborCandidates = new NeighborCandidate[PlayerNode.MaxNeighborCount];
            int[] closedStates = new int[Map.WIDTH * Map.HEIGHT];
            int[] invertedClosedStates = new int[Map.WIDTH * Map.HEIGHT];
            lock (_snapshotLock)
            {
                _liveClosedStates = closedStates;
                _liveInvertedClosedStates = invertedClosedStates;
                _liveOpenSet = openSet;
            }

            start = (MapWrap.WrapX(start.x), MapWrap.WrapY(start.y));
            if (!MapWrap.InBounds(start.x, (int)start.y))
            {
                goto SEARCH_FAILURE;
            }

            uint rootDistance = Distance(root);
            openSet.Enqueue(new SearchNode(root.State, root.NodeIndex), Priority(rootDistance, timestamp));

            int progressCounter = 0;
            const int ProgressInterval = 4096;

            if (rootDistance != uint.MaxValue)
            {
                bool rootVisited = false;
                while (openSet.TryDequeue(out SearchNode v, out ulong vPriority))
                {
                    if (cancellationToken.IsCancellationRequested)
                        goto SEARCH_FAILURE;

                    State vState = v.State;
                    if (v.IsGoal(goal) || CollisionMap.onWarp(v.X, v.Y))
                    {
                        SearchElapsed = Stopwatch.GetElapsedTime(searchStartTime);
                        (List<Input> inputs, PointCollection points) = SearchOutput.GetPath(root, v.NodeIndex, pathLinks, CollisionMap);
                        TimeTaken = Stopwatch.GetElapsedTime(startTime).ToString(@"dd\:hh\:mm\:ss\.ff");
                        Macro = SearchOutput.GetMacro(inputs);
                        // Defer UI-bound property updates and visualization to the caller (UI thread)
                        var resultStrat = $"{Localization.Get("Frames")}: {inputs.Count}\n\n{Localization.Get("VerticalInputs")}:\n{SearchOutput.GetVerticalInputString(inputs, true)}\n\n{Localization.Get("HorizontalInputs")}:\n{SearchOutput.GetHorizontalInputString(inputs)}\n\n{Localization.Get("InputsPerFrame")}:\n{SearchOutput.GetInputString(inputs)}";
                        var resultPath = points;
                        var optimalGoal = points.Last();
                        var resultGoalX = (int)Math.Round(optimalGoal.X);
                        var resultGoalY = (int)Math.Round(optimalGoal.Y);
                        nodesVisited = visitedStateKeys.Count;
                        CaptureVisitedStorage(visitedStateKeys);
                        CapturePathStorage(pathLinks);
                        // Store for UI thread application
                        _pendingStrat = resultStrat;
                        _pendingPath = resultPath;
                        _pendingGoal = (resultGoalX, resultGoalY);
                        _pendingNodes = nodesVisited;
                        _pendingTime = TimeTaken;
                        _pendingMacro = Macro;
                        _pendingSuccess = true;
                        _lastInputs = inputs;
                        _lastSuccess = true;
                        _pendingOpenSet = openSet;
                        _pendingClosedStates = closedStates;
                        _pendingInvertedClosedStates = invertedClosedStates;
                        lock (_snapshotLock) { _liveClosedStates = null; _liveInvertedClosedStates = null; _liveOpenSet = null; }
                        return new SearchResult(resultStrat, Macro, true, nodesVisited);
                    }
                    // Keep the original goal-at-root visited count while ensuring
                    // the root is present before any of its neighbors are checked.
                    if (!rootVisited)
                    {
                        visitedStateKeys.Add(PlayerNode.StateKey(vState));
                        rootVisited = true;
                    }

                    int currentPixelIndex = PixelIndex(v.X, v.RoundedY);
                    uint currentPathCost = SearchNode.DecodePathCost(vPriority, goalDistanceCells[currentPixelIndex]);
                    int neighborCount = PlayerNode.GetNeighborCandidates(vState, CollisionMap, neighborCandidates);
                    for (int i = 0; i < neighborCount; i++)
                    {
                        NeighborCandidate candidate = neighborCandidates[i];
                        // A state is marked discovered when it is first enqueued.
                        // Consequently the old openSet.Contains/UpdatePriority
                        // branch could never be reached for an equal state.
                        if (!visitedStateKeys.Add(candidate.Key))
                        {
                            continue;
                        }

                        uint newCost = currentPathCost + 1;
                        int roundedY = candidate.State.RoundedY;
                        int pixelIndex = PixelIndex(candidate.State.X, roundedY);
                        closedStates[pixelIndex] += 1;
                        if ((candidate.State.Flags & Bools.InvertedGravity) != 0)
                            invertedClosedStates[pixelIndex] += 1;
                        uint distance = goalDistanceCells[pixelIndex];
                        int nodeIndex = pathLinks.Add(v.NodeIndex, candidate.Input);
                        SearchNode w = new(candidate.State, nodeIndex);
                        openSet.Enqueue(w, Priority(newCost + distance, --timestamp));
                    }

                    if (++progressCounter >= ProgressInterval)
                    {
                        progressCounter = 0;
                        progress?.Invoke(visitedStateKeys.Count, Stopwatch.GetElapsedTime(startTime));
                    }
                }
            }

        SEARCH_FAILURE:

            SearchElapsed = Stopwatch.GetElapsedTime(searchStartTime);
            var failStrat = cancellationToken.IsCancellationRequested ? Localization.Get("SearchCancelled") : Localization.Get("SearchFailure");
            _lastInputs = null;
            _lastSuccess = false;
            nodesVisited = visitedStateKeys.Count;
            CaptureVisitedStorage(visitedStateKeys);
            CapturePathStorage(pathLinks);
            var failTime = Stopwatch.GetElapsedTime(startTime).ToString(@"hh\:mm\:ss\.ff");
            _pendingStrat = failStrat;
            _pendingPath = null;
            _pendingNodes = nodesVisited;
            _pendingTime = failTime;
            _pendingMacro = "";
            _pendingSuccess = false;
            _pendingOpenSet = openSet;
            _pendingClosedStates = closedStates;
            _pendingInvertedClosedStates = invertedClosedStates;
            lock (_snapshotLock) { _liveClosedStates = null; _liveInvertedClosedStates = null; _liveOpenSet = null; }
            return new SearchResult(failStrat, "", false, nodesVisited);
        }

        /// <summary>
        /// Snapshot with inverted-gravity states shifted +3 in Y so the heatmap
        /// matches the visual equivalent collision point.
        /// </summary>
        public (int[]? closed, int[]? openPositions) TakeSnapshot()
        {
            lock (_snapshotLock)
            {
                if (_liveClosedStates == null || _liveOpenSet == null)
                    return (null, null);
                int len = _liveClosedStates.Length;
                int[] closedCopy = new int[len];
                int[] openCopy = new int[len];
                int[] inv = _liveInvertedClosedStates;
                for (int i = 0; i < len; i++)
                {
                    int normal = _liveClosedStates[i] - (inv != null ? inv[i] : 0);
                    int inverted = inv != null ? inv[i] : 0;
                    int x = i % Map.WIDTH;
                    int y = i / Map.WIDTH;
                    if (normal > 0)
                        closedCopy[i] += normal;
                    if (inverted > 0)
                    {
                        int dy = MapWrap.WrapY(y + 3);
                        if (MapWrap.InBounds(x, dy))
                            closedCopy[dy * Map.WIDTH + x] += inverted;
                    }
                }
                try
                {
                    foreach (var item in _liveOpenSet.UnorderedItems)
                    {
                        SearchNode node = item.Element;
                        int y = node.RoundedY;
                        if ((node.Flags & Bools.InvertedGravity) != 0)
                            y = MapWrap.WrapY(y + 3);
                        if (!MapWrap.InBounds(node.X, y)) continue;
                        int idx = y * Map.WIDTH + MapWrap.WrapX(node.X);
                        if ((uint)idx < (uint)openCopy.Length)
                            openCopy[idx]++;
                    }
                }
                catch { }
                return (closedCopy, openCopy);
            }
        }

        /// <summary>
        /// Rebuilds the result text in the current language.
        /// </summary>
        public void RefreshLocalizedResult()
        {
            if (_lastSuccess && _lastInputs != null)
            {
                var inputs = _lastInputs;
                Strat = $"{Localization.Get("Frames")}: {inputs.Count}\n\n{Localization.Get("VerticalInputs")}:\n{SearchOutput.GetVerticalInputString(inputs, true)}\n\n{Localization.Get("HorizontalInputs")}:\n{SearchOutput.GetHorizontalInputString(inputs)}\n\n{Localization.Get("InputsPerFrame")}:\n{SearchOutput.GetInputString(inputs)}";
            }
            else if (!string.IsNullOrEmpty(_strat))
            {
                if (_strat.Contains("CANCEL", StringComparison.OrdinalIgnoreCase) || _strat.Contains("取消"))
                    Strat = Localization.Get("SearchCancelled");
                else
                    Strat = Localization.Get("SearchFailure");
            }
        }

        public void ApplyResultsOnUiThread()
        {
            Strat = _pendingStrat;
            if (_pendingPath != null)
                PlayerPath = _pendingPath;
            if (_pendingSuccess)
            {
                GoalX = _pendingGoal.x;
                GoalY = _pendingGoal.y;
            }
            NodesVisited = _pendingNodes.ToString();
            TimeTaken = _pendingTime;
            Macro = _pendingMacro;
            if (_pendingOpenSet != null && _pendingClosedStates != null)
            {
                var (closedVis, openVis) = OffsetHeatmap(_pendingClosedStates, _pendingInvertedClosedStates, _pendingOpenSet);
                VisualizeSearch.CountStatesFromSnapshot(closedVis, openVis);
                VisualizeSearch.HeuristicMap(GoalDistance);
            }
        }

        private static (int[] closed, int[] open) OffsetHeatmap(int[] closed, int[]? inverted, PriorityQueue<SearchNode, ulong> openSet)
        {
            int len = closed.Length;
            int[] closedOut = new int[len];
            int[] openOut = new int[len];
            for (int i = 0; i < len; i++)
            {
                int inv = inverted != null ? inverted[i] : 0;
                int normal = closed[i] - inv;
                int x = i % Map.WIDTH;
                int y = i / Map.WIDTH;
                if (normal > 0) closedOut[i] += normal;
                if (inv > 0)
                {
                    int dy = MapWrap.WrapY(y + 3);
                    if (MapWrap.InBounds(x, dy))
                        closedOut[dy * Map.WIDTH + x] += inv;
                }
            }
            foreach (var item in openSet.UnorderedItems)
            {
                SearchNode node = item.Element;
                int y = node.RoundedY;
                if ((node.Flags & Bools.InvertedGravity) != 0) y = MapWrap.WrapY(y + 3);
                if (!MapWrap.InBounds(node.X, y)) continue;
                openOut[y * Map.WIDTH + MapWrap.WrapX(node.X)]++;
            }
            return (closedOut, openOut);
        }

        private static ulong Priority(uint cost, uint timestamp) => ((ulong)cost << 32) | timestamp;
        private static int PixelIndex(int x, int y) => y * Map.WIDTH + x;

        private void CaptureVisitedStorage(VisitedStateSet states)
        {
            VisitedPlaneCount = states.AllocatedPlaneCount;
            VisitedBitmapBytes = states.BitmapBytes;
            VisitedOverflowCount = states.OverflowCount;
        }

        private void CapturePathStorage(PathLinkStore links)
        {
            PathLinkCount = links.Count;
            PathLinkPackedBytes = links.PackedBytes;
            PathLinkWideCount = links.WideCount;
            PathLinkWideBytes = links.WideBytes;
            PathLinkTotalBytes = links.TotalBytes;
        }
    }
    public class SearchResult
    {
        public string InputString { get; } = string.Empty;
        public string Macro { get; } = string.Empty;
        public bool Success { get; }
        public int Visited { get; }

        public SearchResult(string inputString, string macro, bool success, int visited) => (InputString, Macro, Success, Visited) = (inputString, macro, success, visited);
        public override string ToString() => JsonSerializer.Serialize(this);
    }
}
