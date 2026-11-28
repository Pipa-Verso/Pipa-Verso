#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using PipaVerse.Avatares;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// Monta uma <see cref="RoupaArtForge"/> a partir do JSON exportado do Blender
    /// (tools/artforge/roupas/&lt;nome&gt;.json): malha no espaço do corpo Genies,
    /// pesos por nome de osso e textura. Salva em Resources/GeniesNpcs/Roupas.
    /// </summary>
    public static class MontarRoupaArtForge
    {
        const string Destino = "Assets/PipaVerse/Resources/GeniesNpcs/Roupas";

        public static string Montar(string caminhoJson)
        {
            var j = JObject.Parse(File.ReadAllText(caminhoJson));
            var nome = (string)j["nome"];
            Directory.CreateDirectory(Destino);

            var pos = j["posicoes"] as JArray; var nor = j["normais"] as JArray; var uv = j["uvs"] as JArray;
            int n = pos.Count;
            var v = new Vector3[n]; var nn = new Vector3[n]; var u = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                v[i] = new Vector3((float)pos[i][0], (float)pos[i][1], (float)pos[i][2]);
                nn[i] = new Vector3((float)nor[i][0], (float)nor[i][1], (float)nor[i][2]);
                u[i] = new Vector2((float)uv[i][0], (float)uv[i][1]);
            }
            var tri = new List<int>();
            foreach (var t in j["triangulos"]) { tri.Add((int)t[0]); tri.Add((int)t[1]); tri.Add((int)t[2]); }

            var ossos = new List<string>(); var idx = new Dictionary<string, int>();
            var bw = new BoneWeight[n];
            var pesos = j["pesos"] as JArray;
            for (int i = 0; i < n; i++)
            {
                var lista = pesos[i] as JArray;
                var b = new BoneWeight();
                for (int k = 0; k < lista.Count && k < 4; k++)
                {
                    var o = (string)lista[k][0]; var w = (float)lista[k][1];
                    if (!idx.TryGetValue(o, out var oi)) { oi = ossos.Count; idx[o] = oi; ossos.Add(o); }
                    if (k == 0) { b.boneIndex0 = oi; b.weight0 = w; }
                    else if (k == 1) { b.boneIndex1 = oi; b.weight1 = w; }
                    else if (k == 2) { b.boneIndex2 = oi; b.weight2 = w; }
                    else { b.boneIndex3 = oi; b.weight3 = w; }
                }
                bw[i] = b;
            }

            var malha = new Mesh { name = nome, indexFormat = n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            malha.vertices = v; malha.normals = nn; malha.uv = u;
            malha.SetTriangles(tri, 0);
            malha.boneWeights = bw;
            var bp = new Matrix4x4[ossos.Count];
            for (int i = 0; i < bp.Length; i++) bp[i] = Matrix4x4.identity; // trocadas no jogo pelas do corpo vivo
            malha.bindposes = bp;
            malha.RecalculateBounds(); malha.RecalculateTangents();
            AssetDatabase.CreateAsset(malha, $"{Destino}/{nome}_malha.asset");

            // textura
            Texture2D tex = null;
            var texNome = (string)j["textura"];
            if (!string.IsNullOrEmpty(texNome))
            {
                var orig = Path.Combine(Path.GetDirectoryName(caminhoJson), texNome);
                var dst = $"{Destino}/{texNome}";
                File.Copy(orig, dst, true);
                AssetDatabase.ImportAsset(dst);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
            }
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nome };
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetFloat("_Smoothness", 0.15f);
            mat.SetFloat("_Cull", 0f); // duas faces: a malha do ArtForge é uma casca
            AssetDatabase.CreateAsset(mat, $"{Destino}/{nome}_mat.mat");

            var def = ScriptableObject.CreateInstance<RoupaArtForge>();
            def.malha = malha; def.material = mat; def.ossos = ossos.ToArray();
            AssetDatabase.CreateAsset(def, $"{Destino}/{nome}.asset");
            AssetDatabase.SaveAssets();
            return $"{nome}: {n} vertices, {tri.Count / 3} triangulos, {ossos.Count} ossos, textura={(tex != null)}";
        }
    }
}
#endif
