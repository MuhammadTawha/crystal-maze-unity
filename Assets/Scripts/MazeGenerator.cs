using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

// Builds a NEW random maze every time a level starts (procedural generation).
//
// How it works, in 5 steps:
//  1. The maze is a grid of square "blocks". Every block starts as a wall.
//  2. "Recursive backtracker": start at the top-left room, walk to a random unvisited
//     neighbour room and knock down the wall between, and back up when stuck.
//     This always makes a "perfect" maze: every room can be reached.
//  3. Some dead ends are opened up again, which adds loops (escape routes).
//     Later levels open fewer dead ends, so they are harder.
//  4. The exit goes on the right edge, in the room FARTHEST from the start.
//     Crystals, robots, traps and pickups are spread around the maze.
//  5. A breadth-first search (BFS) checks the maze can be solved in time.
//     If it can't, we throw it away and make another one.
// Each level scene uses its own settings (bigger maze, more robots, ...).
public class MazeGenerator : MonoBehaviour
{
    public const float CELL = 2.5f;        // size of one block in metres
    public const float WALL_HEIGHT = 2.2f; // higher than the player can jump

    [Header("Maze Size (rooms across and down)")]
    public int roomsWide = 8;
    public int roomsLong = 6;
    [Range(0f, 1f)]
    public float deadEndsOpened = 0.3f;   // 0 = lots of dead ends (hard), 1 = no dead ends (easy)
    public int seed = 0;                   // 0 = a different maze every time
    public float maxRouteSeconds = 60f;    // the best route must be possible in this many seconds

    [Header("How many of each thing")]
    public int crystalCount = 3;
    public int robotCount = 3;
    public int spikeCount = 2;
    public int heartCount = 1;
    public int weaponCount = 0;            // Pulse Core power-ups (level 2+)
    public int freezeCount = 0;            // Chrono Core power-ups (level 3+)
    public bool spawnWarden = false;       // the boss of level 4

    [Header("Robot difficulty")]
    public float robotPatrolSpeed = 2.5f;
    public float robotChaseSpeed = 4.2f;
    public float robotSightRange = 7f;
    public float robotMemoryTime = 0f;     // seconds a robot keeps hunting after losing sight (0 = off)
    public float robotAlertRadius = 0f;    // robots this close are told where you are (0 = off)

    [Header("Prefabs")]
    public GameObject wallPrefab;
    public GameObject crystalPrefab;
    public GameObject robotPrefab;
    public GameObject spikePrefab;
    public GameObject heartPrefab;
    public GameObject weaponPrefab;
    public GameObject freezePrefab;
    public GameObject wardenPrefab;

    [Header("Look of this level")]
    public Material wallMaterial;
    public Material wallEdgeMaterial;      // glowing strips along the top edges of the walls
    public Material floorMaterial;

    [Header("Scene objects")]
    public Transform player;
    public ExitGate exitGate;
    public CameraFollow cameraFollow;

    // ----- The layout (filled in by CreateLayout) -----
    [HideInInspector] public int width;    // number of blocks across
    [HideInInspector] public int height;   // number of blocks down
    [HideInInspector] public bool[,] isWall;
    [HideInInspector] public Vector2Int startBlock;
    [HideInInspector] public Vector2Int exitBlock;      // the open room next to the gate
    [HideInInspector] public Vector2Int gateBlock;      // the gate itself, in the outer wall
    [HideInInspector] public List<Vector2Int> crystalBlocks = new List<Vector2Int>();
    [HideInInspector] public List<Vector2Int> robotBlocks = new List<Vector2Int>();
    [HideInInspector] public List<Vector2Int> spikeBlocks = new List<Vector2Int>();
    [HideInInspector] public List<Vector2Int> heartBlocks = new List<Vector2Int>();
    [HideInInspector] public List<Vector2Int> weaponBlocks = new List<Vector2Int>();
    [HideInInspector] public List<Vector2Int> freezeBlocks = new List<Vector2Int>();
    [HideInInspector] public Vector2Int wardenBlock;
    [HideInInspector] public float bestRouteSeconds;    // filled in by IsLayoutValid

    // ----- Things made by BuildWorld -----
    [HideInInspector] public WardenBoss warden;

    private System.Random random;
    private HashSet<Vector2Int> usedBlocks = new HashSet<Vector2Int>();
    private List<Vector2Int> openRooms = new List<Vector2Int>();
    private static readonly Vector2Int[] directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

    // Called by GameManager when the level starts.
    public void BuildMaze()
    {
        int firstSeed = seed != 0 ? seed : System.Environment.TickCount;

        // Try up to 50 mazes and keep the first one that passes every check.
        for (int attempt = 0; attempt < 50; attempt++)
        {
            CreateLayout(firstSeed + attempt);
            if (IsLayoutValid())
            {
                Debug.Log("Maze OK after " + (attempt + 1) + " attempt(s). Best route: " + bestRouteSeconds.ToString("0") + " s");
                break;
            }
        }
        BuildWorld();
    }

    // =====================================================================
    // STEP 1-4: work out WHERE everything goes (no GameObjects yet)
    // =====================================================================
    public void CreateLayout(int layoutSeed)
    {
        random = new System.Random(layoutSeed);
        width = roomsWide * 2 + 1;
        height = roomsLong * 2 + 1;

        // 1. Everything starts as wall.
        isWall = new bool[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                isWall[x, y] = true;

        // 2. Recursive backtracker. Rooms are the blocks with odd x and odd y.
        startBlock = new Vector2Int(1, 1);
        Stack<Vector2Int> stack = new Stack<Vector2Int>();
        isWall[startBlock.x, startBlock.y] = false;
        stack.Push(startBlock);
        while (stack.Count > 0)
        {
            Vector2Int room = stack.Peek();
            List<Vector2Int> choices = new List<Vector2Int>();
            foreach (Vector2Int dir in directions)
            {
                Vector2Int next = room + dir * 2;
                if (IsInside(next) && isWall[next.x, next.y]) choices.Add(next);
            }

            if (choices.Count == 0)
            {
                stack.Pop(); // dead end: go back
                continue;
            }

            Vector2Int chosen = choices[random.Next(choices.Count)];
            Vector2Int between = (room + chosen) / 2;
            isWall[between.x, between.y] = false;
            isWall[chosen.x, chosen.y] = false;
            stack.Push(chosen);
        }

        // 3. Open some dead ends to make loops.
        for (int x = 1; x < width - 1; x += 2)
        {
            for (int y = 1; y < height - 1; y += 2)
            {
                Vector2Int room = new Vector2Int(x, y);
                if (!IsDeadEnd(room) || random.NextDouble() > deadEndsOpened) continue;

                // Knock down one wall that leads to another room (never the outer wall).
                List<Vector2Int> walls = new List<Vector2Int>();
                foreach (Vector2Int dir in directions)
                {
                    Vector2Int wall = room + dir;
                    if (IsInside(room + dir * 2) && isWall[wall.x, wall.y]) walls.Add(wall);
                }
                if (walls.Count > 0)
                {
                    Vector2Int w = walls[random.Next(walls.Count)];
                    isWall[w.x, w.y] = false;
                }
            }
        }

        // 4a. Exit: the room on the right edge that is farthest (by walking) from the start.
        int[,] fromStart = Distances(startBlock);
        exitBlock = new Vector2Int(width - 2, 1);
        for (int y = 1; y < height - 1; y += 2)
        {
            if (fromStart[width - 2, y] > fromStart[exitBlock.x, exitBlock.y]) exitBlock = new Vector2Int(width - 2, y);
        }
        gateBlock = new Vector2Int(width - 1, exitBlock.y);

        // 4b. Place everything else.
        usedBlocks.Clear();
        usedBlocks.Add(startBlock);
        usedBlocks.Add(exitBlock);
        openRooms.Clear();
        for (int x = 1; x < width - 1; x += 2)
            for (int y = 1; y < height - 1; y += 2)
                openRooms.Add(new Vector2Int(x, y));

        int far = MaxDistance(fromStart);

        // Crystals like dead ends (it rewards exploring) and are spread far apart.
        crystalBlocks = PickSpreadOut(crystalCount, fromStart, far / 4, true);
        // Robots start well away from the player.
        robotBlocks = PickSpreadOut(robotCount, fromStart, Mathf.Max(8, far / 3), false);
        heartBlocks = PickSpreadOut(heartCount, fromStart, far / 4, true);
        // Power-ups go roughly in the middle of the maze, so the player finds them early.
        weaponBlocks = PickSpreadOut(weaponCount, fromStart, far / 5, false);
        freezeBlocks = PickSpreadOut(freezeCount, fromStart, far / 5, false);
        List<Vector2Int> wardenList = PickSpreadOut(spawnWarden ? 1 : 0, fromStart, far / 2, false);
        wardenBlock = wardenList.Count > 0 ? wardenList[0] : startBlock;

        // Spike traps go in corridors (the gaps between two rooms), not near the start.
        spikeBlocks = new List<Vector2Int>();
        List<Vector2Int> corridors = new List<Vector2Int>();
        for (int x = 1; x < width - 1; x++)
            for (int y = 1; y < height - 1; y++)
                if (!isWall[x, y] && (x + y) % 2 == 1 && fromStart[x, y] > 6) corridors.Add(new Vector2Int(x, y));
        Shuffle(corridors);
        foreach (Vector2Int c in corridors)
        {
            if (spikeBlocks.Count >= spikeCount) break;
            if (IsNextToUsed(c)) continue;
            spikeBlocks.Add(c);
            usedBlocks.Add(c);
        }
    }

    // =====================================================================
    // STEP 5: check the maze is fair
    // =====================================================================
    public bool IsLayoutValid()
    {
        int[,] fromStart = Distances(startBlock);

        // Every crystal, pickup and the exit must be reachable from the start.
        if (fromStart[exitBlock.x, exitBlock.y] < 0) return false;
        if (crystalBlocks.Count != crystalCount || robotBlocks.Count != robotCount) return false;
        List<Vector2Int> mustReach = new List<Vector2Int>();
        mustReach.AddRange(crystalBlocks);
        mustReach.AddRange(heartBlocks);
        mustReach.AddRange(weaponBlocks);
        mustReach.AddRange(freezeBlocks);
        foreach (Vector2Int b in mustReach)
        {
            if (fromStart[b.x, b.y] < 0) return false;
        }

        // Shortest route: start -> nearest crystal -> next nearest ... -> exit.
        int routeBlocks = 0;
        Vector2Int current = startBlock;
        List<Vector2Int> left = new List<Vector2Int>(crystalBlocks);
        while (left.Count > 0)
        {
            int[,] d = Distances(current);
            Vector2Int nearest = left[0];
            foreach (Vector2Int c in left)
            {
                if (d[c.x, c.y] < d[nearest.x, nearest.y]) nearest = c;
            }
            routeBlocks += d[nearest.x, nearest.y];
            left.Remove(nearest);
            current = nearest;
        }
        routeBlocks += Distances(current)[exitBlock.x, exitBlock.y];

        // The player runs at 6 m/s.
        bestRouteSeconds = routeBlocks * CELL / 6f;
        return bestRouteSeconds <= maxRouteSeconds;
    }

    // Breadth-first search: how many steps from "from" to every block (-1 = can't reach).
    public int[,] Distances(Vector2Int from)
    {
        int[,] dist = new int[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                dist[x, y] = -1;

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        dist[from.x, from.y] = 0;
        queue.Enqueue(from);
        while (queue.Count > 0)
        {
            Vector2Int b = queue.Dequeue();
            foreach (Vector2Int dir in directions)
            {
                Vector2Int n = b + dir;
                if (IsInside(n) && !isWall[n.x, n.y] && dist[n.x, n.y] < 0)
                {
                    dist[n.x, n.y] = dist[b.x, b.y] + 1;
                    queue.Enqueue(n);
                }
            }
        }
        return dist;
    }

    // =====================================================================
    // Turn the layout into real GameObjects
    // =====================================================================
    void BuildWorld()
    {
        // Everything the NavMesh should walk on goes under "Maze".
        GameObject maze = new GameObject("Maze");
        GameObject walls = new GameObject("Walls");
        walls.transform.SetParent(maze.transform);

        // Floor
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(maze.transform);
        floor.transform.position = new Vector3((width - 1) * CELL / 2f, -0.1f, (height - 1) * CELL / 2f);
        floor.transform.localScale = new Vector3(width * CELL, 0.2f, height * CELL);
        Renderer floorRenderer = floor.GetComponent<Renderer>();
        floorRenderer.sharedMaterial = floorMaterial;
        floorRenderer.material.mainTextureScale = new Vector2(width, height); // one tile per block

        // Walls (the gate block is left open for the exit gate)
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (!isWall[x, y] || (x == gateBlock.x && y == gateBlock.y)) continue;

                GameObject wall = Instantiate(wallPrefab, BlockToWorld(x, y, WALL_HEIGHT / 2f), Quaternion.identity, walls.transform);
                wall.GetComponent<Renderer>().sharedMaterial = wallMaterial;
                AddEdgeStrips(x, y, walls.transform);
            }
        }

        // Static batching merges all the walls into a few big meshes, so they draw much faster.
        StaticBatchingUtility.Combine(walls);

        // Bake the NavMesh at runtime, so robots can find their way around THIS maze.
        NavMeshSurface surface = maze.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();

        // An invisible ceiling stops the player jumping on top of the walls.
        GameObject ceiling = new GameObject("InvisibleCeiling");
        ceiling.transform.position = floor.transform.position + Vector3.up * 3.55f;
        ceiling.AddComponent<BoxCollider>().size = new Vector3(width * CELL, 0.5f, height * CELL);

        // Player and exit gate
        player.position = BlockToWorld(startBlock.x, startBlock.y, 0.95f);
        player.rotation = Quaternion.LookRotation(Vector3.right);
        exitGate.transform.position = BlockToWorld(gateBlock.x, gateBlock.y, 0f);

        // Pickups and enemies
        Transform items = new GameObject("Pickups").transform;
        Transform enemies = new GameObject("Enemies").transform;
        foreach (Vector2Int b in crystalBlocks) Instantiate(crystalPrefab, BlockToWorld(b.x, b.y, 0f), Quaternion.identity, items);
        foreach (Vector2Int b in heartBlocks) Instantiate(heartPrefab, BlockToWorld(b.x, b.y, 0f), Quaternion.identity, items);
        foreach (Vector2Int b in weaponBlocks) Instantiate(weaponPrefab, BlockToWorld(b.x, b.y, 0f), Quaternion.identity, items);
        foreach (Vector2Int b in freezeBlocks) Instantiate(freezePrefab, BlockToWorld(b.x, b.y, 0f), Quaternion.identity, items);
        foreach (Vector2Int b in spikeBlocks) Instantiate(spikePrefab, BlockToWorld(b.x, b.y, 0f), Quaternion.identity, items);

        for (int i = 0; i < robotBlocks.Count; i++)
        {
            Vector2Int b = robotBlocks[i];
            GameObject robotObject = Instantiate(robotPrefab, BlockToWorld(b.x, b.y, 0f), Quaternion.identity, enemies);
            robotObject.name = "GuardRobot" + (i + 1);
            GuardRobot robot = robotObject.GetComponent<GuardRobot>();
            robot.patrolSpeed = robotPatrolSpeed;
            robot.chaseSpeed = robotChaseSpeed;
            robot.sightRange = robotSightRange;
            robot.memoryTime = robotMemoryTime;
            robot.alertRadius = robotAlertRadius;
        }

        if (spawnWarden)
        {
            GameObject w = Instantiate(wardenPrefab, BlockToWorld(wardenBlock.x, wardenBlock.y, 0f), Quaternion.identity, enemies);
            w.name = "TheWarden";
            warden = w.GetComponent<WardenBoss>();
            w.SetActive(false); // it wakes up when the first crystal is taken
        }

        // Camera: a view of the whole maze for the level intro.
        float mazeWidth = width * CELL;
        float mazeLength = height * CELL;
        float distance = Mathf.Max(mazeWidth / 1.5f, mazeLength / 0.8f);
        Vector3 center = new Vector3((width - 1) * CELL / 2f, 0f, (height - 1) * CELL / 2f);
        cameraFollow.overviewPosition = center + cameraFollow.offset.normalized * distance;
        cameraFollow.SnapTo(cameraFollow.overviewPosition);
    }

    // Thin glowing strips on the top edges of a wall, only on the sides that face a corridor.
    void AddEdgeStrips(int x, int y, Transform parent)
    {
        if (wallEdgeMaterial == null) return;

        foreach (Vector2Int dir in directions)
        {
            Vector2Int n = new Vector2Int(x, y) + dir;
            if (!IsInside(n) || isWall[n.x, n.y]) continue;

            GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(strip.GetComponent<Collider>()); // only for looks (removed now, before the NavMesh is baked)
            strip.name = "Edge";
            strip.transform.SetParent(parent);
            Vector3 side = new Vector3(dir.x, 0f, dir.y);
            strip.transform.position = BlockToWorld(x, y, WALL_HEIGHT + 0.02f) + side * (CELL / 2f - 0.07f);
            strip.transform.localScale = dir.x != 0 ? new Vector3(0.14f, 0.05f, CELL) : new Vector3(CELL, 0.05f, 0.14f);
            strip.GetComponent<Renderer>().sharedMaterial = wallEdgeMaterial;
        }
    }

    // =====================================================================
    // Small helpers
    // =====================================================================

    // Grid block -> position in the world.
    public static Vector3 BlockToWorld(int x, int y, float height)
    {
        return new Vector3(x * CELL, height, y * CELL);
    }

    // A random open room. Robots use this to choose where to patrol next.
    public Vector3 RandomRoomPosition()
    {
        Vector2Int room = openRooms[Random.Range(0, openRooms.Count)];
        return BlockToWorld(room.x, room.y, 0f);
    }

    bool IsInside(Vector2Int b)
    {
        return b.x > 0 && b.y > 0 && b.x < width - 1 && b.y < height - 1;
    }

    bool IsDeadEnd(Vector2Int room)
    {
        int openSides = 0;
        foreach (Vector2Int dir in directions)
        {
            Vector2Int n = room + dir;
            if (!isWall[n.x, n.y]) openSides++;
        }
        return openSides == 1;
    }

    bool IsNextToUsed(Vector2Int b)
    {
        foreach (Vector2Int u in usedBlocks)
        {
            if (Mathf.Abs(u.x - b.x) + Mathf.Abs(u.y - b.y) <= 1) return true;
        }
        return false;
    }

    int MaxDistance(int[,] dist)
    {
        int max = 0;
        foreach (int d in dist) max = Mathf.Max(max, d);
        return max;
    }

    // Picks "count" free rooms at least "minDistance" steps from the start,
    // each one as far as possible from the ones already picked (so things are spread out).
    List<Vector2Int> PickSpreadOut(int count, int[,] fromStart, int minDistance, bool preferDeadEnds)
    {
        List<Vector2Int> picked = new List<Vector2Int>();
        List<Vector2Int> candidates = new List<Vector2Int>();
        foreach (Vector2Int room in openRooms)
        {
            if (!usedBlocks.Contains(room) && fromStart[room.x, room.y] >= minDistance) candidates.Add(room);
        }
        Shuffle(candidates);

        for (int i = 0; i < count && candidates.Count > 0; i++)
        {
            Vector2Int best = candidates[0];
            float bestScore = -1f;
            foreach (Vector2Int c in candidates)
            {
                // Score = distance to the closest thing already placed (+ a bonus for dead ends).
                float closest = 1000f;
                foreach (Vector2Int u in usedBlocks)
                {
                    closest = Mathf.Min(closest, Mathf.Abs(u.x - c.x) + Mathf.Abs(u.y - c.y));
                }
                float score = closest + (preferDeadEnds && IsDeadEnd(c) ? 4f : 0f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = c;
                }
            }
            picked.Add(best);
            usedBlocks.Add(best);
            candidates.Remove(best);
        }
        return picked;
    }

    void Shuffle(List<Vector2Int> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            Vector2Int temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}
