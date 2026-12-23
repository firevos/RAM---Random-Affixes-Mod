using System;
using System.Collections.Generic;
using UnityEngine;

namespace WeaponAffixesProject.Affixes.Frost;

internal static class FrostCrystalMesh
{
    internal static Mesh CreateCluster()
    {
        var vertices = new List<Vector3>();
        AddShard(vertices, Vector3.zero, Quaternion.identity, 1f, 0.14f);
        AddShard(vertices, new Vector3(-0.09f, 0f, 0f), Quaternion.Euler(12f, 0f, 30f), 0.68f, 0.10f);
        AddShard(vertices, new Vector3(0.10f, 0f, 0.04f), Quaternion.Euler(-22f, 0f, -34f), 0.58f, 0.11f);
        return BuildMesh("RAM ice crystal cluster", vertices);
    }

    // Hexagonal prisms have long, flat striated faces and asymmetric pointed ends.
    // Three tilted prisms share a base, resembling ice that has grown from a surface.
    private static void AddShard(List<Vector3> vertices, Vector3 root, Quaternion rotation, float height, float radius)
    {
        const int sides = 6;
        Vector3 Point(float angle, float y, float width) =>
            root + rotation * new Vector3(Mathf.Cos(angle) * radius * width, height * y, Mathf.Sin(angle) * radius * width);

        Vector3 tip = root + rotation * new Vector3(radius * 0.3f, height, 0f);
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            float nextAngle = (i + 1) * Mathf.PI * 2f / sides;
            Vector3 bottom = Point(angle, -0.06f, 0.8f);
            Vector3 bottomNext = Point(nextAngle, -0.06f, 0.8f);
            Vector3 shoulder = Point(angle, 0.73f, 1f);
            Vector3 shoulderNext = Point(nextAngle, 0.73f, 1f);
            vertices.Add(bottom);
            vertices.Add(shoulder);
            vertices.Add(shoulderNext);
            vertices.Add(bottom);
            vertices.Add(shoulderNext);
            vertices.Add(bottomNext);
            vertices.Add(tip);
            vertices.Add(shoulderNext);
            vertices.Add(shoulder);
        }
    }

    internal static Mesh CreateSurface(SkinnedMeshRenderer source, Mesh crystal, List<FrostAnchor> emissionAnchors)
    {
        Mesh body = source.sharedMesh;
        if (!body || !body.isReadable)
            return null;

        Vector3[] bodyVertices = body.vertices;
        Vector3[] bodyNormals = body.normals;
        BoneWeight[] bodyWeights = body.boneWeights;
        int[] bodyTriangles = body.triangles;
        if (bodyVertices.Length == 0 || bodyNormals.Length != bodyVertices.Length ||
            bodyWeights.Length != bodyVertices.Length || bodyTriangles.Length < 3)
            return null;

        // Sample by triangle area so densely tessellated hands and faces do not receive
        // all the clusters. Each crystal inherits its anchor vertex's actual skin weights.
        var areas = new float[bodyTriangles.Length / 3];
        float totalArea = 0f;
        for (int i = 0; i < areas.Length; i++)
        {
            int triangle = i * 3;
            Vector3 a = bodyVertices[bodyTriangles[triangle]];
            Vector3 b = bodyVertices[bodyTriangles[triangle + 1]];
            Vector3 c = bodyVertices[bodyTriangles[triangle + 2]];
            totalArea += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            areas[i] = totalArea;
        }
        if (totalArea <= 0f)
            return null;

        const int clusterCount = 135;
        const int headClusterLimit = 12;
        Transform[] bones = source.bones;
        Transform head = Array.Find(bones, bone => bone && bone.name.Equals("Head", StringComparison.OrdinalIgnoreCase));
        var headBones = new bool[bones.Length];
        if (head)
        {
            for (int i = 0; i < bones.Length; i++)
                headBones[i] = bones[i] && bones[i].IsChildOf(head);
        }
        int headClusters = 0;
        var random = new System.Random(37);
        var used = new HashSet<Vector3>();
        Vector3[] crystalVertices = crystal.vertices;
        var vertices = new List<Vector3>(clusterCount * crystalVertices.Length);
        var weights = new List<BoneWeight>(vertices.Capacity);
        float scale = Mathf.Max(0.001f, Mathf.Abs(source.transform.lossyScale.x));
        for (int attempt = 0; attempt < clusterCount * 8 && used.Count < clusterCount; attempt++)
        {
            int triangle = Array.BinarySearch(areas, (float)random.NextDouble() * totalArea);
            if (triangle < 0)
                triangle = ~triangle;
            int index = bodyTriangles[Mathf.Min(triangle, areas.Length - 1) * 3 + random.Next(3)];
            Vector3 normal = bodyNormals[index].normalized;
            BoneWeight weight = bodyWeights[index];
            bool onHead = weight.boneIndex0 < headBones.Length && headBones[weight.boneIndex0];
            if (onHead && headClusters >= headClusterLimit)
                continue;
            if (normal.sqrMagnitude < 0.5f || !used.Add(bodyVertices[index]))
                continue;
            if (onHead)
                headClusters++;
            else
                emissionAnchors.Add(new FrostAnchor(bodyVertices[index], weight));

            float size = (0.065f + (float)random.NextDouble() * 0.075f) / scale;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, normal) *
                Quaternion.AngleAxis((float)random.NextDouble() * 360f, Vector3.up);
            Vector3 anchor = bodyVertices[index] - normal * (0.006f / scale);
            foreach (Vector3 vertex in crystalVertices)
            {
                vertices.Add(anchor + rotation * (vertex * size));
                weights.Add(weight);
            }
        }

        if (vertices.Count == 0)
            return null;
        Mesh surface = BuildMesh("RAM skinned surface frost", vertices);
        surface.bindposes = body.bindposes;
        surface.boneWeights = weights.ToArray();
        return surface;
    }

    private static Mesh BuildMesh(string name, List<Vector3> vertices)
    {
        var triangles = new int[vertices.Count];
        var uv = new Vector2[vertices.Count];
        var colors = new Color32[vertices.Count];
        for (int i = 0; i < vertices.Count; i += 3)
        {
            triangles[i] = i;
            triangles[i + 1] = i + 1;
            triangles[i + 2] = i + 2;
            uv[i] = Vector2.zero;
            uv[i + 1] = Vector2.up;
            uv[i + 2] = Vector2.right;
            colors[i] = colors[i + 1] = colors[i + 2] = new Color32(255, 255, 255, 255);
        }
        var mesh = new Mesh { name = name, vertices = vertices.ToArray(), triangles = triangles, uv = uv, colors32 = colors };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}

internal readonly struct FrostAnchor
{
    internal readonly Vector3 Position;
    internal readonly BoneWeight Weights;

    internal FrostAnchor(Vector3 position, BoneWeight weights)
    {
        Position = position;
        Weights = weights;
    }
}
