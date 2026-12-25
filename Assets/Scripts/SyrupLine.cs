using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A round strand of caramel that grows point by point while the player draws.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SyrupLine : MonoBehaviour
{
    public float radius = 0.0033f;

    private const int Sides = 8;
    private const int BallRings = 5;
    private const int BallVertices = (BallRings + 1) * (Sides + 1);
    private const float SharpTurn = 25f; // Turns sharper than this get a round corner

    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector3> normals = new List<Vector3>();
    private readonly List<int> triangles = new List<int>();
    
    private Mesh mesh;
    private bool meshChanged = false;
    private Vector3 lastPoint;
    private Vector3 lastDirection;
    private int lastRing = -1;

    public int PointCount { get; private set; }

    public void AddPoint(Vector3 point, Vector3 up)
    {
        if (PointCount == 0)
        {
            AddBall(point); // The round tip that follows the finger
            AddBall(point); // The round start
        }
        else
        {
            Vector3 direction = (point - lastPoint).normalized;
            if (direction == Vector3.zero) return;

            bool isSharpTurn = lastRing >= 0 && Vector3.Angle(lastDirection, direction) > SharpTurn;
            if (isSharpTurn) AddBall(lastPoint);
            if (lastRing < 0 || isSharpTurn) lastRing = AddRing(lastPoint, direction, up);

            int ring = AddRing(point, direction, up);
            for (int i = 0; i < Sides; i++) AddQuad(lastRing + i, ring + i);
            
            lastRing = ring;
            lastDirection = direction;
            MoveTip(point);
        }

        lastPoint = point;
        PointCount++;
        meshChanged = true;
    }

    private void LateUpdate()
    {
        if (!meshChanged) return;
        meshChanged = false;

        if (mesh == null)
        {
            mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
    }

    private void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }

    private int AddRing(Vector3 center, Vector3 direction, Vector3 up)
    {
        int first = vertices.Count;
        Vector3 side = Vector3.Cross(up, direction).normalized;
        if (side == Vector3.zero) side = Vector3.Cross(Vector3.right, direction).normalized;
        Vector3 top = Vector3.Cross(direction, side);
        
        for (int i = 0; i <= Sides; i++)
        {
            float angle = i * Mathf.PI * 2f / Sides;
            AddVertex(center, side * Mathf.Cos(angle) + top * Mathf.Sin(angle));
        }
        return first;
    }

    private void AddBall(Vector3 center)
    {
        int first = vertices.Count;
        for (int ring = 0; ring <= BallRings; ring++)
        {
            for (int i = 0; i <= Sides; i++) AddVertex(center, BallNormal(ring, i));
        }
        for (int ring = 0; ring < BallRings; ring++)
        {
            for (int i = 0; i < Sides; i++) AddQuad(first + ring * (Sides + 1) + i, first + (ring + 1) * (Sides + 1) + i);
        }
    }

    private void MoveTip(Vector3 center)
    {
        for (int i = 0; i < BallVertices; i++) vertices[i] = ToLocal(center, BallNormal(i / (Sides + 1), i % (Sides + 1)));
    }

    private static Vector3 BallNormal(int ring, int side)
    {
        float height = ring * Mathf.PI / BallRings;
        float angle = side * Mathf.PI * 2f / Sides;
        return new Vector3(Mathf.Sin(height) * Mathf.Cos(angle), Mathf.Cos(height), Mathf.Sin(height) * Mathf.Sin(angle));
    }

    private void AddVertex(Vector3 center, Vector3 normal)
    {
        vertices.Add(ToLocal(center, normal));
        normals.Add(transform.InverseTransformDirection(normal));
    }

    private Vector3 ToLocal(Vector3 center, Vector3 normal)
    {
        return transform.InverseTransformPoint(center + normal * radius);
    }

    private void AddQuad(int a, int b)
    {
        AddTriangle(a, b, a + 1);
        AddTriangle(a + 1, b, b + 1);
    }

    // Turns every triangle so that it faces outward
    private void AddTriangle(int a, int b, int c)
    {
        Vector3 facing = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
        bool facesOut = Vector3.Dot(facing, normals[a] + normals[b] + normals[c]) >= 0f;
        triangles.Add(a);
        triangles.Add(facesOut ? b : c);
        triangles.Add(facesOut ? c : b);
    }
}
