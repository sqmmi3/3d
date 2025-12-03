using UnityEngine;

public static class WaterGenerator
{
    public static Mesh GenerateTesselatedPlane(int xSquares, int ySquares)
    {
        int vertCountX = xSquares + 1;
        int vertCountY = ySquares + 1;

        Vector3[] vertices = new Vector3[vertCountX * vertCountY];
        int[] triangles = new int[xSquares * ySquares * 6];
        Vector2[] uvs = new Vector2[vertices.Length];

        // Create vertices and UVs
        for (int y = 0; y < vertCountY; y++)
        {
            for (int x = 0; x < vertCountX; x++)
            {
                int i = x + y * vertCountX;
                vertices[i] = new Vector3(x, 0, y);
                uvs[i] = new Vector2((float)x / xSquares, (float)y / ySquares);
            }
        }

        // Create triangles
        int triIndex = 0;
        for (int y = 0; y < ySquares; y++)
        {
            for (int x = 0; x < xSquares; x++)
            {
                int i = x + y * vertCountX;

                triangles[triIndex++] = i;
                triangles[triIndex++] = i + vertCountX;
                triangles[triIndex++] = i + 1;

                triangles[triIndex++] = i + 1;
                triangles[triIndex++] = i + vertCountX;
                triangles[triIndex++] = i + vertCountX + 1;
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "TesselatedWaterPlane";
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.RecalculateNormals();

        return mesh;
    }
}
