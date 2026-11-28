using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Escadarias de rua 1461–1466 com a malha do Blender (tools/escadarias_rua_blender.py, 01/10/2026): bico
    /// chanfrado, UV por face e textura de concreto gasto. Troca só a malha visível de EscadasBlender/Escada_&lt;id&gt;;
    /// a colisão (MeshCollider original, degrau a degrau) fica como está.
    /// </summary>
    public static class EscadariasRua
    {
        const string Pasta = "Assets/PipaVerse/Cenario/EscadariasRua";

        [MenuItem("Pipa Verse/Escadas/Escadarias de rua (malha e textura do Blender)")]
        public static void Aplicar()
        {
            var cor = Pasta + "/degrau_cor.png"; var nrm = Pasta + "/degrau_normal.png";
            AssetDatabase.ImportAsset(cor); AssetDatabase.ImportAsset(nrm);
            var ti = (TextureImporter)AssetImporter.GetAtPath(nrm);
            if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
            var matPath = Pasta + "/degrau_concreto.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(cor));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nrm)); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", 0.18f); mat.enableInstancing = true; EditorUtility.SetDirty(mat);

            var raiz = GameObject.Find("EscadasBlender");
            var log = new System.Text.StringBuilder("ESCADARIAS_RUA ");
            for (int id = 1461; id <= 1466; id++)
            {
                var arq = $"{Pasta}/escadaria_{id}.bytes";
                var t = raiz != null ? raiz.transform.Find("Escada_" + id) : null;
                if (t == null || !File.Exists(arq)) { log.Append($"{id}:faltou "); continue; }
                var mesh = Ler(arq, t); mesh.name = "escadaria_rua_" + id;
                var cam = $"{Pasta}/{mesh.name}.asset"; AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(mesh, cam);
                t.GetComponent<MeshFilter>().sharedMesh = mesh;
                t.GetComponent<MeshRenderer>().sharedMaterial = mat;
                log.Append($"{id}:ok ");
            }
            AssetDatabase.SaveAssets();
            var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
            Debug.Log(log.ToString());
        }

        /// <summary>Lê vértices/normais/uv/triângulos (mundo do Unity) e passa para o espaço local de <paramref name="t"/>.</summary>
        static Mesh Ler(string arq, Transform t)
        {
            using var br = new BinaryReader(File.OpenRead(arq));
            int nv = br.ReadInt32(), nt = br.ReadInt32();
            var v = new Vector3[nv]; var n = new Vector3[nv]; var uv = new Vector2[nv]; var tr = new int[nt];
            for (int i = 0; i < nv; i++) v[i] = t.InverseTransformPoint(new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()));
            for (int i = 0; i < nv; i++) n[i] = t.InverseTransformDirection(new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()));
            for (int i = 0; i < nv; i++) uv[i] = new Vector2(br.ReadSingle(), br.ReadSingle());
            for (int i = 0; i < nt; i++) tr[i] = br.ReadInt32();
            var m = new Mesh { indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.vertices = v; m.normals = n; m.uv = uv; m.triangles = tr;
            m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }
    }
}
