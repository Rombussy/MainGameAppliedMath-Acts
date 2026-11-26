using System.Collections.Generic;
using UnityEngine;

public class SphereMesh : MonoBehaviour
{
    private Vector3[] verts;
    private int[][] faces;
    private readonly List<int> visibleEdges = new();

    [SerializeField] private Material lineMat;
    [SerializeField] private Vector3 position = Vector3.zero;
    [SerializeField] private float scale = 1f;
    [SerializeField] private float xRotation = 0f;
    [SerializeField] private float yRotation = 0f;
    [SerializeField] private float rotationSpeed = 45f;

    [Range(6, 32)][SerializeField] private int segments = 12;
    [Range(6, 32)][SerializeField] private int rings = 12;
    [Range(1, 500)][SerializeField] private float focalLength = 20f;

    private Mesh mesh;
    private readonly List<Vector3> actualPosition = new();

    #region Unity Functions

    private void Awake()
    {
        GenerateSphere();

        mesh = new Mesh();
        gameObject.AddComponent<MeshFilter>().mesh = mesh;
        gameObject.AddComponent<MeshRenderer>().material = lineMat;
    }

    private void Update()
    {
        xRotation += rotationSpeed * Time.deltaTime;
        yRotation += rotationSpeed * Time.deltaTime;
    }

    private void LateUpdate()
    {
        actualPosition.Clear();
        foreach (var point in verts)
        {
            actualPosition.Add(Project(point));
        }

        mesh.vertices = actualPosition.ToArray();
        visibleEdges.Clear();

        foreach (var f in faces)
        {
            if (!FacesCamera(actualPosition[f[0]], actualPosition[f[1]], actualPosition[f[2]])) continue;

            for (int i = 0; i < f.Length; i++)
            {
                visibleEdges.Add(f[i]);
                visibleEdges.Add(f[(i + 1) % f.Length]);
            }
        }

        mesh.SetIndices(visibleEdges, MeshTopology.Lines, 0);
        mesh.RecalculateBounds();
    }

    #endregion

    #region Helper

    private void GenerateSphere()
    {
        List<Vector3> vertList = new();
        List<int[]> faceList = new();

        vertList.Add(new Vector3(0f, 1f, 0f));

        for (int r = 1; r < rings; r++)
        {
            float phi = Mathf.PI * r / rings;
            float y = Mathf.Cos(phi);
            float ringRadius = Mathf.Sin(phi);

            for (int s = 0; s < segments; s++)
            {
                float theta = 2f * Mathf.PI * s / segments;
                float x = ringRadius * Mathf.Cos(theta);
                float z = ringRadius * Mathf.Sin(theta);
                vertList.Add(new Vector3(x, y, z));
            }
        }

        int bottomPoleIndex = vertList.Count;
        vertList.Add(new Vector3(0f, -1f, 0f));

        for (int s = 0; s < segments; s++)
        {
            int current = 1 + s;
            int next = 1 + (s + 1) % segments;
            faceList.Add(new[] { 0, next, current });
        }

        for (int r = 0; r < rings - 2; r++)
        {
            int ringStart = 1 + r * segments;
            int nextRingStart = 1 + (r + 1) * segments;

            for (int s = 0; s < segments; s++)
            {
                int current = ringStart + s;
                int next = ringStart + (s + 1) % segments;
                int bottomCurrent = nextRingStart + s;
                int bottomNext = nextRingStart + (s + 1) % segments;

                faceList.Add(new[] { current, bottomCurrent, bottomNext, next });
            }
        }

        int lastRingStart = 1 + (rings - 2) * segments;
        for (int s = 0; s < segments; s++)
        {
            int current = lastRingStart + s;
            int next = lastRingStart + (s + 1) % segments;
            faceList.Add(new[] { current, bottomPoleIndex, next });
        }

        verts = vertList.ToArray();
        faces = faceList.ToArray();
    }

    private Vector2 Project(Vector3 point)
    {
        point *= 0.5f;

        float yRot = point.y * Mathf.Cos(xRotation * Mathf.Deg2Rad) - point.z * Mathf.Sin(xRotation * Mathf.Deg2Rad);
        float zRotX = point.y * Mathf.Sin(xRotation * Mathf.Deg2Rad) + point.z * Mathf.Cos(xRotation * Mathf.Deg2Rad);
        point = new Vector3(point.x, yRot, zRotX);

        float xRot = point.x * Mathf.Cos(yRotation * Mathf.Deg2Rad) - point.z * Mathf.Sin(yRotation * Mathf.Deg2Rad);
        float zRotY = point.x * Mathf.Sin(yRotation * Mathf.Deg2Rad) + point.z * Mathf.Cos(yRotation * Mathf.Deg2Rad);
        point = new Vector3(xRot, point.y, zRotY);

        point = new Vector3(point.x + position.x, point.y + position.y, point.z + position.z);

        float p = focalLength / (focalLength + point.z);

        return new Vector2(point.x, point.y) * scale * p;
    }

    private bool FacesCamera(Vector2 a, Vector2 b, Vector2 c)
    {
        return (b - a).x * (c - a).y - (b - a).y * (c - a).x > 0;
    }

    #endregion
}