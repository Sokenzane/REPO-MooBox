using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MooBox
{
    /// <summary>The baked cow (tools/blender/bake.py). Metres, front +Z, y = 0 under the tin; every part turns around its own pivot.</summary>
    internal static class Model
    {
        sealed class Piece { public string Name; public Vector3 Place; public Mesh Mesh; }

        static readonly List<Piece> pieces = new List<Piece>();
        static Material paint, tin;
        static Shader shader;

        static Shader Lit
        {
            get
            {
                if (shader) return shader;
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shader = cube.GetComponent<Renderer>().sharedMaterial.shader;
                Object.DestroyImmediate(cube);
                return shader;
            }
        }

        static BinaryReader Open(string file) => new BinaryReader(new GZipStream(
            typeof(Plugin).Assembly.GetManifestResourceStream("MooBox." + file) ?? throw new FileNotFoundException(file), CompressionMode.Decompress));

        static void Load()
        {
            if (pieces.Count > 0) return;
            using (var a = Open("cow_atlas.bin.gz"))
            {
                if (Encoding.ASCII.GetString(a.ReadBytes(4)) != "MBA1") throw new InvalidDataException("atlas");
                int size = a.ReadInt32();
                var bytes = a.ReadBytes(size * size * 3);
                var pixels = new Color32[size * size];
                for (int i = 0, j = 0; i < pixels.Length; i++) pixels[i] = new Color32(bytes[j++], bytes[j++], bytes[j++], 255);
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "MooBox", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                texture.SetPixels32(pixels);
                texture.Apply(true, true);
                paint = Paint(texture, .4f, 0);
                tin = Paint(texture, .65f, .4f);
            }
            using var r = Open("cow_mesh.bin.gz");
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "MBM1") throw new InvalidDataException("mesh");
            Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var read = new List<Piece>();
            int count = r.ReadInt32();
            for (int k = 0; k < count; k++)
            {
                var piece = new Piece { Name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())), Place = V() };
                int n = r.ReadInt32(), m = r.ReadInt32();
                var pos = new Vector3[n];
                var normals = new Vector3[n];
                var uv = new Vector2[n];
                var triangles = new int[m];
                for (int i = 0; i < n; i++) { pos[i] = V(); normals[i] = V(); uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
                for (int i = 0; i < m; i++) triangles[i] = r.ReadInt32();
                piece.Mesh = new Mesh { name = "MooBox." + piece.Name, hideFlags = HideFlags.HideAndDontSave, vertices = pos, normals = normals, uv = uv, triangles = triangles };
                piece.Mesh.RecalculateBounds();
                piece.Mesh.UploadMeshData(true);
                read.Add(piece);
            }
            pieces.AddRange(read);
        }

        static Material Paint(Texture texture, float gloss, float metal)
        {
            var m = new Material(Lit) { mainTexture = texture, hideFlags = HideFlags.HideAndDontSave };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            return m;
        }

        /// <summary>Builds the cow under a node of the (inactive) prefab.</summary>
        internal static void Build(Transform root)
        {
            Load();
            foreach (var p in pieces)
            {
                var go = new GameObject(p.Name) { layer = root.gameObject.layer };
                go.transform.SetParent(root, false);
                go.transform.localPosition = p.Place;
                go.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = p.Name == "Tin" ? tin : paint;
            }
        }
    }
}
