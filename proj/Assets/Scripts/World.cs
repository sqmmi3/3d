using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class World : MonoBehaviour
{
    public Transform player;
    public GameObject chunkPrefab;

    public int maxLoadedChunks = 100;
    public int chunkRange = 5;

    private Dictionary<Vector2Int, Chunk> loadedChunks = new();
    private HashSet<Vector2Int> potentialChunks = new();

    private const int ChunkWidth = 32;
    private const int ChunkDepth = 32;

    public static World Instance { get; private set; }

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Start()
    {
        Vector2Int centerCoord = WorldPosToChunkCoord(player.position);
        LoadChunk(centerCoord);
    }

    void Update()
    {
        Vector2Int centerCoord = WorldPosToChunkCoord(player.position);

        // Build a set of potential chunks in a grid around the player
        potentialChunks.Clear();
        for (int dx = -chunkRange; dx <= chunkRange; dx++)
        {
            for (int dz = -chunkRange; dz <= chunkRange; dz++)
            {
                Vector2Int coord = new Vector2Int(centerCoord.x + dx, centerCoord.y + dz);
                potentialChunks.Add(coord);
            }
        }

        Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(Camera.main);

        // Assign priority to potential chunks (unloaded)
        List<ChunkPriority> potentialPriorities = potentialChunks
            .Where(c => !loadedChunks.ContainsKey(c))
            .Select(c => new ChunkPriority(c, GetPriority(c)))
            .ToList();

        // Assign priority to loaded chunks
        List<ChunkPriority> loadedPriorities = loadedChunks
            .Select(kvp => new ChunkPriority(kvp.Key, GetPriority(kvp.Key)))
            .ToList();

        // Sort by descending priority
        var sortedToLoad = potentialPriorities.OrderByDescending(p => p.priority).ToList();
        var sortedToUnload = loadedPriorities.OrderBy(p => p.priority).ToList();

        // Try to swap in higher-priority chunks
        while (loadedChunks.Count < maxLoadedChunks && sortedToLoad.Count > 0)
        {
            LoadChunk(sortedToLoad[0].coord);
            sortedToLoad.RemoveAt(0);
        }

        while (sortedToLoad.Count > 0 && sortedToLoad[0].priority > sortedToUnload[0].priority)
        {
            Vector2Int toUnload = sortedToUnload[0].coord;
            Vector2Int toLoad = sortedToLoad[0].coord;

            UnloadChunk(toUnload);
            LoadChunk(toLoad);

            sortedToUnload.RemoveAt(0);
            sortedToLoad.RemoveAt(0);
        }
    }

    Vector2Int WorldPosToChunkCoord(Vector3 position)
    {
        int x = Mathf.FloorToInt(position.x / ChunkWidth);
        int z = Mathf.FloorToInt(position.z / ChunkDepth);
        return new Vector2Int(x, z);
    }

    public Chunk GetChunkFromWorldPos(int worldX, int worldZ)
    {
        int chunkX = Mathf.FloorToInt((float)worldX / ChunkWidth);
        int chunkZ = Mathf.FloorToInt((float)worldZ / ChunkDepth);
        Vector2Int coord = new Vector2Int(chunkX, chunkZ);

        if (loadedChunks.TryGetValue(coord, out Chunk chunk))
            return chunk;

        return null;
    }

    float GetPriority(Vector2Int chunkCoord)
    {
        Vector3 chunkWorldCenter = new Vector3(
            chunkCoord.x * ChunkWidth + ChunkWidth / 2f,
            0,
            chunkCoord.y * ChunkDepth + ChunkDepth / 2f
        );

        float distance = Vector3.Distance(player.position, chunkWorldCenter);
        Vector3 direction = (chunkWorldCenter - player.position).normalized;
        float dot = Vector3.Dot(player.forward, direction);

        return Mathf.Max(0f, dot) / Mathf.Max(1f, distance); // higher when closer and in front
    }

    bool IsChunkVisible(Vector2Int chunkCoord, Plane[] frustumPlanes)
    {
        Vector3 center = new Vector3(
            chunkCoord.x * ChunkWidth + ChunkWidth / 2f,
            0,
            chunkCoord.y * ChunkDepth + ChunkDepth / 2f
        );

        Bounds bounds = new Bounds(center, new Vector3(ChunkWidth, 256f, ChunkDepth)); // 256f is assumed max height
        return GeometryUtility.TestPlanesAABB(frustumPlanes, bounds);
    }

    void LoadChunk(Vector2Int coord)
    {
        if (loadedChunks.ContainsKey(coord)) return;

        Vector3 worldPos = new Vector3(coord.x * ChunkWidth, 0, coord.y * ChunkDepth);
        GameObject chunkObj = Instantiate(chunkPrefab, worldPos, Quaternion.identity);
        Chunk chunk = chunkObj.GetComponent<Chunk>();

        chunk.name = $"Chunk {coord.x},{coord.y}";
        loadedChunks[coord] = chunk;
        chunk.chunkPosition = coord;
    }

    void UnloadChunk(Vector2Int coord)
    {
        if (!loadedChunks.ContainsKey(coord)) return;

        Chunk chunk = loadedChunks[coord];
        Destroy(chunk.gameObject);
        loadedChunks.Remove(coord);
    }

    private class ChunkPriority
    {
        public Vector2Int coord;
        public float priority;

        public ChunkPriority(Vector2Int coord, float priority)
        {
            this.coord = coord;
            this.priority = priority;
        }
    }
}
