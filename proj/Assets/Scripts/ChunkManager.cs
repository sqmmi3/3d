using UnityEngine;

public class ChunkManager : MonoBehaviour
{
    public GameObject chunkPrefab;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Vector3 chunkSize = new Vector3(32, 128, 32); // Match ChunkWidth, ChunkHeight, ChunkDepth

        // First chunk at (0, 0)
        GameObject chunk1 = Instantiate(chunkPrefab, Vector3.zero, Quaternion.identity);
        chunk1.name = "Chunk_0_0";

        // Second chunk at (1, 0)
        Vector3 secondChunkPosition = new Vector3(chunkSize.x * 1, 0, chunkSize.z * 0);
        GameObject chunk2 = Instantiate(chunkPrefab, secondChunkPosition, Quaternion.identity);
        chunk2.name = "Chunk_1_0";
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
