using System.Collections.Generic;
using UnityEngine;
using System;

public class Chunk : MonoBehaviour
{
    private const int ChunkWidth = 32;
    private const int ChunkHeight = 128;
    private const int ChunkDepth = 32;
    public Vector2Int chunkPosition; // (x,z) chunk coordinate

    public Material waterMaterial;

    public BlockType[][][] blocks;

    [System.Serializable]
    public struct BlockMaterial
    {
        public BlockType type;
        public Material material;
    }

    public BlockMaterial[] blockMaterialsArray;
    private Dictionary<BlockType, Material> blockMaterials;
    
    [System.Serializable]
    public struct BlockPrefab
    {
        public BlockType type;
        public GameObject prefab;
    }

    public BlockPrefab[] blockPrefabs;
    public Dictionary<BlockType, GameObject> typeToGameObject = new();

    void Awake()
    {
        blockMaterials = new Dictionary<BlockType, Material>();
        foreach (var item in blockMaterialsArray)
        {
            blockMaterials[item.type] = item.material;
        }
        
        foreach (var bp in blockPrefabs)
        {
            typeToGameObject[bp.type] = bp.prefab;
        }
    }

    private static readonly Vector3[][] faceVertices =
    {
        // Bottom
        new Vector3[] { new(0,0,0), new(1,0,0), new(1,0,1), new(0,0,1) },
        // Top
        new Vector3[] { new(0,1,0), new(0,1,1), new(1,1,1), new(1,1,0) },
        // Front
        new Vector3[] { new(0,0,0), new(0,1,0), new(1,1,0), new(1,0,0) },
        // Back
        new Vector3[] { new(0,0,1), new(1,0,1), new(1,1,1), new(0,1,1) },
        // Left
        new Vector3[] { new(0,0,1), new(0,1,1), new(0,1,0), new(0,0,0) },
        // Right
        new Vector3[] { new(1,0,1), new(1,0,0), new(1,1,0), new(1,1,1) }
    };

    private Vector3[] GetFaceVertices(int x, int y, int z, int faceIndex)
    {
        Vector3[] face = faceVertices[faceIndex];
        Vector3[] result = new Vector3[4];
        for (int i = 0; i < 4; i++)
        {
            result[i] = new Vector3(x, y, z) + face[i];
        }
        return result;
    }

    void Start()
    {
        Debug.Log("Chunk Start: Initializing blocks...");
        InitializeBlocks();

        Debug.Log("Chunk Start: Generating chunk data...");
        GenerateChunk();

        Debug.Log("Chunk Start: Creating mesh...");
        CreateChunkMeshes();
    }

    private static readonly Vector3Int[] FaceChecks =
    {
        new Vector3Int(0, -1, 0),  // Bottom
        new Vector3Int(0, 1, 0),   // Top
        new Vector3Int(0, 0, -1),  // Front
        new Vector3Int(0, 0, 1),   // Back
        new Vector3Int(-1, 0, 0),  // Left
        new Vector3Int(1, 0, 0)    // Right
    };

    void InitializeBlocks()
    {
        blocks = new BlockType[ChunkWidth][][];
        for (int x = 0; x < ChunkWidth; x++)
        {
            blocks[x] = new BlockType[ChunkHeight][];
            for (int y = 0; y < ChunkHeight; y++)
            {
                blocks[x][y] = new BlockType[ChunkDepth];
                for (int z = 0; z < ChunkDepth; z++)
                {
                    blocks[x][y][z] = BlockType.Empty;
                }
            }
        }

        Debug.Log("Initialized all blocks to Empty.");
    }

    public void GenerateChunk()
    {
        System.Random rand = new System.Random();

        for (int x = 0; x < ChunkWidth; x++)
        {
            for (int z = 0; z < ChunkDepth; z++)
            {
                int worldX = Mathf.FloorToInt(transform.position.x) + x;
                int worldZ = Mathf.FloorToInt(transform.position.z) + z;

                BiomeType biome = GetBiome(worldX, worldZ);
                int bedrockHeight = rand.Next(1, 4);

                for (int y = 0; y < bedrockHeight; y++)
                    blocks[x][y][z] = BlockType.Bedrock;

                int stoneHeight = Mathf.Max(bedrockHeight + 1, Mathf.FloorToInt(GetStoneHeight(worldX, worldZ, biome)));
                int surfaceHeight = Mathf.Min(stoneHeight + Mathf.FloorToInt(GetDirtHeight(worldX, worldZ)), ChunkHeight - 2);

                for (int y = bedrockHeight; y <= stoneHeight && y < ChunkHeight; y++)
                    blocks[x][y][z] = BlockType.Stone;

                if (IsPortalChunk())
                {
                    GeneratePortal(new Vector3Int(0, 0, 0), surfaceHeight);
                }

                // Biome-specific surface layering
                switch (biome)
                {
                    case BiomeType.Plains:
                        for (int y = stoneHeight + 1; y < surfaceHeight; y++)
                            blocks[x][y][z] = BlockType.Dirt;
                        blocks[x][surfaceHeight][z] = BlockType.Grass;
                        break;

                    case BiomeType.Desert:
                        for (int y = stoneHeight + 1; y <= surfaceHeight; y++)
                            blocks[x][y][z] = BlockType.Sand;
                        break;

                    case BiomeType.Snow:
                        for (int y = stoneHeight + 1; y < surfaceHeight; y++)
                            blocks[x][y][z] = BlockType.Dirt;
                        blocks[x][surfaceHeight][z] = BlockType.Snow;
                        break;

                    case BiomeType.Forest:
                        for (int y = stoneHeight + 1; y < surfaceHeight; y++)
                            blocks[x][y][z] = BlockType.Dirt;
                        blocks[x][surfaceHeight][z] = BlockType.Grass;
                        break;

                    case BiomeType.Mountains:
                        for (int y = stoneHeight + 1; y <= surfaceHeight - 1; y++)
                            blocks[x][y][z] = BlockType.Stone;
                        blocks[x][surfaceHeight][z] = BlockType.Snow;
                        break;
                }
            }
        }

        Debug.Log("Chunk generated with biome-aware terrain.");

        // Create water plane after chunk generation
        CreateWaterPlane(ChunkWidth, ChunkHeight, 12f);
    }

    private GameObject CreateWaterPlane(int chunkWidth, int chunkHeight, float waterHeight)
    {
        GameObject water = new GameObject("Water");
        MeshFilter filter = water.AddComponent<MeshFilter>();
        MeshRenderer renderer = water.AddComponent<MeshRenderer>();

        filter.mesh = WaterGenerator.GenerateTesselatedPlane(64, 64);

        renderer.material = waterMaterial;

        water.transform.position = new Vector3(chunkPosition.x * chunkWidth, waterHeight, chunkPosition.y * ChunkDepth);

        return water;
    }

    private bool IsPortalChunk()
    {
        int chunkX = Mathf.FloorToInt(transform.position.x / ChunkWidth);
        int chunkZ = Mathf.FloorToInt(transform.position.z / ChunkDepth);
        return (chunkX % 10 == 0) && (chunkZ % 10 == 0);
    }

    void GeneratePortal(Vector3Int position, int surfaceHeight)
    {
        // Define the portal dimensions
        int portalWidth = 4;
        int portalHeight = 5;

        int portalYPosition = surfaceHeight + 1;  // One block above the surface height

        for (int i = 0; i < portalWidth; i++)
        {
            SetBlock(position.x + i, portalYPosition + 1, position.z, BlockType.Obsidian);
        }

        // Portal center blocks
        for (int y = portalYPosition + 2; y < portalYPosition + portalHeight - 1; y++)
        {
            for (int x = position.x + 1; x < position.x + portalWidth - 1; x++)
            {
                SetBlock(x, y, position.z, BlockType.PortalCenter);
            }

            // Left and right vertical obsidian pillars
            SetBlock(position.x, y, position.z, BlockType.Obsidian);
            SetBlock(position.x + portalWidth - 1, y, position.z, BlockType.Obsidian);
        }
    }

    void SetBlock(int x, int y, int z, BlockType type)
    {
        if (x >= 0 && x < ChunkWidth && y >= 0 && y < ChunkHeight && z >= 0 && z < ChunkDepth)
        {
            blocks[x][y][z] = type;
        }
    }
   
    Dictionary<BlockType, List<Vector3>> verticesByType = new();
    Dictionary<BlockType, List<int>> indicesByType = new();

    public void CreateChunkMeshes()
    {
        var verticesByType = new Dictionary<BlockType, List<Vector3>>();
        var indicesByType = new Dictionary<BlockType, List<int>>();

        for (int x = 0; x < ChunkWidth; x++)
        {
            for (int y = 0; y < ChunkHeight; y++)
            {
                for (int z = 0; z < ChunkDepth; z++)
                {
                    BlockType type = blocks[x][y][z];
                    if (type == BlockType.Empty) continue;

                    if (!verticesByType.ContainsKey(type))
                    {
                        verticesByType[type] = new List<Vector3>();
                        indicesByType[type] = new List<int>();
                    }

                    for (int face = 0; face < 6; face++)
                    {
                        Vector3Int dir = FaceChecks[face];
                        int nx = x + dir.x;
                        int ny = y + dir.y;
                        int nz = z + dir.z;

                        bool drawFace = false;

                        if (nx < 0 || nx >= ChunkWidth || ny < 0 || ny >= ChunkHeight || nz < 0 || nz >= ChunkDepth)
                        {
                            drawFace = true; // Outside bounds
                        }
                        else
                        {
                            if (GetBlock(nx, ny, nz) == BlockType.Empty)
                                drawFace = true;
                        }

                        if (drawFace)
                        {
                            var verts = GetFaceVertices(x, y, z, face);
                            int offset = verticesByType[type].Count;
                            verticesByType[type].AddRange(verts);
                            indicesByType[type].AddRange(new int[]
                            {
                                offset, offset + 1, offset + 2,
                                offset, offset + 2, offset + 3
                            });
                        }
                    }
                }
            }
        }

        // Destroy previous meshes
        foreach (Transform child in transform)
            Destroy(child.gameObject);

        // Create new meshes
        foreach (var kvp in verticesByType)
        {
            BlockType type = kvp.Key;

            GameObject submeshObj = new GameObject(type.ToString());
            submeshObj.transform.parent = transform;
            submeshObj.transform.localPosition = Vector3.zero;

            Mesh mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(kvp.Value);
            mesh.SetIndices(indicesByType[type].ToArray(), MeshTopology.Triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var mf = submeshObj.AddComponent<MeshFilter>();
            mf.mesh = mesh;

            var mr = submeshObj.AddComponent<MeshRenderer>();
            mr.material = blockMaterials[type];
        }
    }

    private float GetStoneHeight(int worldX, int worldZ)
    {
        float noiseScale = 0.05f;
        float amplitude = 20f;
        float baseHeight = 30f;

        float height = Mathf.PerlinNoise(worldX * noiseScale, worldZ * noiseScale) * amplitude;
        return Mathf.Clamp(baseHeight + height, 0, ChunkHeight - 1);
    }

    private float GetStoneHeight(int worldX, int worldZ, BiomeType biome)
    {
        float noiseX = worldX * 0.01f;
        float noiseZ = worldZ * 0.01f;

        float baseHeight;
        float amplitude;
        float noiseScale;

        switch (biome)
        {
            case BiomeType.Plains:
                baseHeight = 20f;
                amplitude = 4f;
                noiseScale = 0.02f;
                break;

            case BiomeType.Desert:
                baseHeight = 22f;
                amplitude = 5f;
                noiseScale = 0.02f;
                break;

            case BiomeType.Snow:
                baseHeight = 22f;
                amplitude = 5f;
                noiseScale = 0.02f;
                break;

            case BiomeType.Forest:
                baseHeight = 20f;
                amplitude = 10f;
                noiseScale = 0.03f;
                break;

            case BiomeType.Mountains:
                baseHeight = 30f;
                amplitude = 10f;
                noiseScale = 0.03f;
                break;

            default:
                baseHeight = 30f;
                amplitude = 10f;
                noiseScale = 0.03f;
                break;
        }

        float height = Mathf.PerlinNoise(worldX * noiseScale, worldZ * noiseScale) * amplitude;
        return Mathf.Clamp(baseHeight + height, 0, ChunkHeight - 1);
    }

    private float GetDirtHeight(int worldX, int worldZ)
    {
        float noiseScale = 0.1f;
        float amplitude = 3f;
        float baseThickness = 2f;

        float variation = Mathf.PerlinNoise((worldX + 100) * noiseScale, (worldZ + 100) * noiseScale) * amplitude;
        return baseThickness + variation;
    }

    private BiomeType GetBiome(int worldX, int worldZ)
    {
        float noiseScale = 0.0025f;
        float offsetX = 1000f;
        float offsetZ = 1000f;

        float noise = Mathf.PerlinNoise((worldX + offsetX) * noiseScale, (worldZ + offsetZ) * noiseScale);
        if (noise < 0.2f) return BiomeType.Desert;
        if (noise < 0.4f) return BiomeType.Plains;
        if (noise < 0.6f) return BiomeType.Forest;
        if (noise < 0.8f) return BiomeType.Snow;
        return BiomeType.Mountains;
    }

    public BlockType GetBlock(int x, int y, int z)
    {
        if (x >= 0 && x < ChunkWidth &&
            z >= 0 && z < ChunkDepth &&
            y >= 0 && y < ChunkHeight)
        {
            return blocks[x][y][z];
        }

        // Convert to world coordinates
        int worldX = x + (int)chunkPosition.x * ChunkWidth;
        int worldZ = z + (int)chunkPosition.y * ChunkDepth;

        Chunk neighborChunk = World.Instance.GetChunkFromWorldPos(worldX, worldZ);
        if (neighborChunk == null) return BlockType.Empty;

        return neighborChunk.GetBlockLocal(worldX, y, worldZ);
    }

    // Used by other chunks to query this one
    public BlockType GetBlockLocal(int worldX, int y, int worldZ)
    {
        int localX = worldX - (int)chunkPosition.x * ChunkWidth;
        int localZ = worldZ - (int)chunkPosition.y * ChunkDepth;

        if (localX < 0 || localX >= ChunkWidth || localZ < 0 || localZ >= ChunkDepth)
            return BlockType.Empty;

        return blocks[localX][y][localZ];
    }

    private Vector3[] GenerateBlockVertices(int x, int y, int z)
    {
        return new Vector3[]
        {
            // Bottom
            new Vector3(x, y, z),
            new Vector3(x + 1, y, z),
            new Vector3(x + 1, y, z + 1),
            new Vector3(x, y, z + 1),

            // Top
            new Vector3(x, y + 1, z),
            new Vector3(x + 1, y + 1, z),
            new Vector3(x + 1, y + 1, z + 1),
            new Vector3(x, y + 1, z + 1)
        };
    }

    private int[] GenerateBlockIndices(int vertexOffset)
    {
        return new int[]
        {
            // Bottom
            vertexOffset + 0, vertexOffset + 1, vertexOffset + 2,
            vertexOffset + 0, vertexOffset + 2, vertexOffset + 3,

            // Top
            vertexOffset + 4, vertexOffset + 6, vertexOffset + 5,
            vertexOffset + 4, vertexOffset + 7, vertexOffset + 6,

            // Front
            vertexOffset + 0, vertexOffset + 5, vertexOffset + 1,
            vertexOffset + 0, vertexOffset + 4, vertexOffset + 5,

            // Back
            vertexOffset + 3, vertexOffset + 2, vertexOffset + 6,
            vertexOffset + 3, vertexOffset + 6, vertexOffset + 7,

            // Left
            vertexOffset + 3, vertexOffset + 4, vertexOffset + 0,
            vertexOffset + 3, vertexOffset + 7, vertexOffset + 4,

            // Right
            vertexOffset + 2, vertexOffset + 1, vertexOffset + 5,
            vertexOffset + 2, vertexOffset + 5, vertexOffset + 6
        };
    }
}