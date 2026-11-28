#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace PipaVerse.Web
{
    /// <summary>
    /// 06/11/2026 (agente QQ, streaming de verdade): diagnóstico do que fica preso na cena principal (núcleo) da cópia. Abre a
    /// ReeloCity como está (depois do pipeline) e conta, por categoria, renderizadores, colisores e a memória ESTIMADA (formato ×
    /// tamanho, sem cópia do editor) das malhas e texturas que só aquela categoria usa. Relatório em tools/agentes_2026-11-06/
    /// QQ_streaming/medicoes/diag_nucleo.txt. Só lê: não salva a cena.
    /// </summary>
    public static class WebStreamDiag
    {
        const string Saida = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/QQ_streaming/medicoes/";

        public static long BytesMalha(Mesh m)
        {
            if (m == null) return 0;
            long v = 0;
            for (int s = 0; s < m.vertexBufferCount; s++) v += (long)m.GetVertexBufferStride(s) * m.vertexCount;
            long i = 0; for (int s = 0; s < m.subMeshCount; s++) i += m.GetIndexCount(s);
            return v + i * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32 ? 4 : 2);
        }

        public static long BytesTextura(Texture t)
        {
            if (t == null) return 0;
            var f = t.graphicsFormat; if (f == GraphicsFormat.None) return 0;
            int mips = t.mipmapCount, w = t.width, h = t.height; long b = 0;
            uint bs = GraphicsFormatUtility.GetBlockSize(f), bw = GraphicsFormatUtility.GetBlockWidth(f), bh = GraphicsFormatUtility.GetBlockHeight(f);
            for (int k = 0; k < Mathf.Max(1, mips); k++)
            {
                long x = (Mathf.Max(1, w >> k) + bw - 1) / bw, y = (Mathf.Max(1, h >> k) + bh - 1) / bh;
                b += x * y * bs;
            }
            int faces = t.dimension == UnityEngine.Rendering.TextureDimension.Cube ? 6 : 1;
            return b * faces;
        }

        class Cat { public int rends, cols; public HashSet<Object> assets = new HashSet<Object>(); public HashSet<Mesh> colMalhas = new HashSet<Mesh>(); }

        [MenuItem("Pipa Verse/Web/QQ diagnostico do nucleo")]
        public static void Rodar()
        {
            var cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
            var sb = new StringBuilder();
            var celulas = Object.FindObjectsByType<PipaVerse.Mundo.SetorCidade>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var deCelula = new HashSet<Renderer>(celulas.Where(c => c.detalhe != null).SelectMany(c => c.detalhe).Where(r => r != null));
            var cidade = new HashSet<string> { "ReeloCityBairros", "ModelosCenario" };
            var cats = new Dictionary<string, Cat>();
            Cat C(string n) { if (!cats.TryGetValue(n, out var c)) cats[n] = c = new Cat(); return c; }
            var naoEst = new Dictionary<string, int>(); var naoEstComp = new Dictionary<string, int>();
            var porRaiz = new Dictionary<string, int>();
            foreach (var raiz in cena.GetRootGameObjects())
            {
                foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
                {
                    string cat;
                    if (r is SkinnedMeshRenderer) cat = "skinned (personagens/animados)";
                    else if (r.GetComponent<PipaVerse.Mundo.SetorCidade>() != null) cat = "versão distante (HLOD)";
                    else if (!cidade.Contains(raiz.name)) cat = "fora das raízes da cidade: " + raiz.name;
                    else if (deCelula.Contains(r)) cat = "detalhe de célula";
                    else if (!r.gameObject.isStatic) cat = "não estático";
                    else if (TemScript(r.transform)) cat = "com script (5 pais)";
                    else cat = "estático sem script fora das células (pesado/grande/água)";
                    var c = C(cat); c.rends++;
                    var f = r.GetComponent<MeshFilter>(); if (f != null && f.sharedMesh != null) c.assets.Add(f.sharedMesh);
                    if (r is SkinnedMeshRenderer sk && sk.sharedMesh != null) c.assets.Add(sk.sharedMesh);
                    foreach (var m in r.sharedMaterials) if (m != null) foreach (var tn in m.GetTexturePropertyNames()) { var t = m.GetTexture(tn); if (t != null) c.assets.Add(t); }
                    if (cat == "não estático")
                    {
                        string k = Chave(r.transform);
                        naoEst[k] = naoEst.TryGetValue(k, out int q) ? q + 1 : 1;
                        var comps = string.Join("+", r.GetComponents<Component>().Select(x => x == null ? "null" : x.GetType().Name).Where(x => x != "Transform" && x != "MeshFilter" && x != "MeshRenderer").Distinct());
                        var anc = Ancestral(r.transform);
                        string kc = (comps.Length == 0 ? "só visual" : comps) + " | pais: " + anc;
                        naoEstComp[kc] = naoEstComp.TryGetValue(kc, out int q2) ? q2 + 1 : 1;
                    }
                }
                foreach (var col in raiz.GetComponentsInChildren<Collider>(true))
                {
                    string cat = "colisor " + col.GetType().Name + (col.isTrigger ? " (gatilho)" : "") + (col.gameObject.isStatic ? " estático" : " não estático")
                                 + (col.attachedRigidbody != null ? " c/ Rigidbody" : "") + (cidade.Contains(raiz.name) ? "" : " [" + raiz.name + "]");
                    var c = C(cat); c.cols++;
                    if (col is MeshCollider mc && mc.sharedMesh != null) c.colMalhas.Add(mc.sharedMesh);
                    porRaiz[raiz.name] = porRaiz.TryGetValue(raiz.name, out int q) ? q + 1 : 1;
                }
            }
            // memória: o que é exclusivo de cada categoria x compartilhado
            var usos = new Dictionary<Object, int>();
            foreach (var c in cats.Values) foreach (var a in c.assets) usos[a] = usos.TryGetValue(a, out int q) ? q + 1 : 1;
            long tot = 0;
            sb.AppendLine("categoria | renderizadores | colisores | malhas exclusivas MB | texturas exclusivas MB | compartilhadas c/ outra categoria MB | malhas de MeshCollider MB");
            foreach (var kv in cats.OrderByDescending(k => k.Value.rends + k.Value.cols))
            {
                long me = 0, te = 0, sh = 0, mc = 0;
                foreach (var a in kv.Value.assets)
                {
                    long b = a is Mesh m ? BytesMalha(m) : BytesTextura((Texture)a);
                    if (usos[a] > 1) sh += b; else if (a is Mesh) me += b; else te += b;
                }
                foreach (var m in kv.Value.colMalhas) mc += BytesMalha(m);
                tot += me + te;
                sb.AppendLine($"{kv.Key} | {kv.Value.rends} | {kv.Value.cols} | {me / 1048576} | {te / 1048576} | {sh / 1048576} | {mc / 1048576}");
            }
            long todas = 0; foreach (var a in usos.Keys) todas += a is Mesh m ? BytesMalha(m) : BytesTextura((Texture)a);
            sb.AppendLine($"total malhas+texturas únicas da cena (estimado, sem corte de mip): {todas / 1048576} MB");
            sb.AppendLine("colisores por raiz: " + string.Join(", ", porRaiz.OrderByDescending(k => k.Value).Select(k => $"{k.Key} {k.Value}")));
            sb.AppendLine("\nNÃO ESTÁTICO por caminho (top 40):");
            foreach (var kv in naoEst.OrderByDescending(k => k.Value).Take(40)) sb.AppendLine($"  {kv.Value}  {kv.Key}");
            sb.AppendLine("\nNÃO ESTÁTICO por componentes extras | pais com componente (top 30):");
            foreach (var kv in naoEstComp.OrderByDescending(k => k.Value).Take(30)) sb.AppendLine($"  {kv.Value}  {kv.Key}");
            // malha viária
            foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>().Where(g => g.scene == cena && (g.name.Contains("MalhaViaria") || g.name.Contains("Malha_Viaria"))).Take(10))
            {
                long b = 0; int n = 0;
                foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) { b += BytesMalha(f.sharedMesh); n++; }
                long cb = 0; int nc = 0;
                foreach (var mc in g.GetComponentsInChildren<MeshCollider>(true)) { cb += BytesMalha(mc.sharedMesh); nc++; }
                sb.AppendLine($"malha viária: {Caminho(g.transform)}: {n} malhas {b / 1048576f:F1} MB, {nc} MeshColliders {cb / 1048576f:F1} MB, filhos {g.transform.childCount}");
            }
            File.WriteAllText(Saida + "diag_nucleo.txt", sb.ToString());
            Debug.Log("[QQ] diagnóstico gravado");
        }

        static bool TemScript(Transform t)
        {
            for (int i = 0; i < 5 && t != null; i++, t = t.parent) if (t.GetComponents<MonoBehaviour>().Any(b => b != null)) return true;
            return false;
        }

        static string Ancestral(Transform t)
        {
            var l = new List<string>();
            for (var p = t.parent; p != null; p = p.parent)
                foreach (var c in p.GetComponents<Component>())
                    if (c != null && !(c is Transform) && !(c is MeshFilter) && !(c is MeshRenderer) && !(c is LODGroup) && !(c is Collider)) l.Add(c.GetType().Name);
            return l.Count == 0 ? "nenhum" : string.Join("+", l.Distinct().Take(4));
        }

        static string Limpo(string n)
        {
            var s = new string(n.Where(ch => !char.IsDigit(ch)).ToArray());
            return s.Length > 28 ? s.Substring(0, 28) : s;
        }

        static string Chave(Transform t)
        {
            var l = new List<string>();
            for (var p = t; p != null; p = p.parent) l.Insert(0, Limpo(p.name));
            return string.Join("/", l.Take(3)) + " … " + Limpo(t.name);
        }

        static string Caminho(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }
    }
}
#endif
