using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Auditoria de interpenetração (regra do Eduardo: nenhum objeto 3D entra em outro).
    /// Para cada par de objetos estáticos cujas caixas se tocam, conta os vértices de um que
    /// ficam DENTRO do volume do outro (paridade de cruzamentos de um raio, com as faces de
    /// trás) e mede a profundidade. Grava o relatório em production/qa/interpenetracao.md e
    /// devolve um resumo. Só observa: não mexe em nada.
    /// </summary>
    public static class AuditoriaInterpenetracao
    {
        const int Camada = 30;
        const float ProfMin = 0.004f; // abaixo de 4 mm é contato, não interpenetração

        class Obj { public string nome; public Transform t; public Bounds b; public List<Vector3> vs = new List<Vector3>(); public List<MeshCollider> cols = new List<MeshCollider>(); }

        [MenuItem("Pipa Verse/Auditoria/Interpenetração (salas)")]
        public static string Salas() => Rodar(GameObject.Find("Interiores"), "Salas das lojas");

        public static string Rodar(GameObject raiz, string titulo, int maxVerticesPorObjeto = 1500)
        {
            if (raiz == null) return "sem raiz";
            // ligar salas desligadas só durante a auditoria
            var desligados = new List<GameObject>();
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                if (!t.gameObject.activeSelf) { desligados.Add(t.gameObject); t.gameObject.SetActive(true); }
            var objs = Coletar(raiz, maxVerticesPorObjeto);
            Physics.SyncTransforms();
            bool antes = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            var achados = new List<(string a, string b, int n, float prof)>();
            try
            {
                for (int i = 0; i < objs.Count; i++)
                    for (int k = 0; k < objs.Count; k++)
                    {
                        if (i == k) continue;
                        var A = objs[i]; var B = objs[k];
                        if (!A.b.Intersects(B.b)) continue;
                        if (A.t.IsChildOf(B.t) || B.t.IsChildOf(A.t)) continue;
                        int n = 0; float prof = 0f;
                        foreach (var v in A.vs)
                        {
                            if (!B.b.Contains(v)) continue;
                            if (!Dentro(v, B, out float d)) continue;
                            if (d < ProfMin) continue;
                            n++; prof = Mathf.Max(prof, d);
                        }
                        if (n > 0) achados.Add((A.nome, B.nome, n, prof));
                    }
            }
            finally
            {
                Physics.queriesHitBackfaces = antes;
                foreach (var o in objs) foreach (var c in o.cols) Object.DestroyImmediate(c.gameObject);
                foreach (var g in desligados) g.SetActive(false);
            }
            achados = achados.OrderByDescending(a => a.prof).ToList();
            var sb = new StringBuilder();
            sb.AppendLine($"# Interpenetração — {titulo}");
            sb.AppendLine($"Objetos: {objs.Count} · pares com interpenetração: {achados.Count}");
            sb.AppendLine();
            sb.AppendLine("| Objeto (vértices dentro de) | Outro | Vértices | Profundidade |");
            sb.AppendLine("|---|---|---|---|");
            foreach (var a in achados) sb.AppendLine($"| {a.a} | {a.b} | {a.n} | {a.prof * 100f:F1} cm |");
            Directory.CreateDirectory("production/qa");
            File.WriteAllText("production/qa/interpenetracao.md", sb.ToString());
            var resumo = new StringBuilder($"pares={achados.Count}\n");
            foreach (var a in achados.Take(40)) resumo.AppendLine($"{a.a} DENTRO DE {a.b}: {a.n} vért, {a.prof * 100f:F1} cm");
            return resumo.ToString();
        }

        static List<Obj> Coletar(GameObject raiz, int maxV)
        {
            var l = new List<Obj>();
            // um objeto = um modelo inteiro (filho direto da sala) ou uma caixa/parede
            foreach (Transform sala in raiz.transform)
                foreach (Transform filho in sala)
                {
                    var mfs = filho.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh != null && m.GetComponent<Renderer>() != null && m.GetComponent<Renderer>().enabled).ToArray();
                    if (mfs.Length == 0) continue;
                    var o = new Obj { nome = $"{sala.name}/{filho.name}", t = filho };
                    bool primeiro = true;
                    foreach (var mf in mfs)
                    {
                        var r = mf.GetComponent<Renderer>();
                        o.b = primeiro ? r.bounds : Encapsular(o.b, r.bounds); primeiro = false;
                        var malha = mf.sharedMesh;
                        if (!malha.isReadable) continue;
                        var go = new GameObject("audit_col") { layer = Camada, hideFlags = HideFlags.HideAndDontSave };
                        go.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
                        go.transform.localScale = mf.transform.lossyScale;
                        var mc = go.AddComponent<MeshCollider>();
                        mc.sharedMesh = malha;
                        o.cols.Add(mc);
                        var vs = malha.vertices;
                        int passo = Mathf.Max(1, vs.Length * mfs.Length / maxV);
                        var m = mf.transform.localToWorldMatrix;
                        for (int i = 0; i < vs.Length; i += passo) o.vs.Add(m.MultiplyPoint3x4(vs[i]));
                    }
                    if (o.cols.Count > 0) l.Add(o);
                }
            return l;
        }

        static Bounds Encapsular(Bounds a, Bounds b) { a.Encapsulate(b); return a; }

        /// <summary>Ponto dentro do volume fechado de B (paridade em 3 direções) e distância até a superfície.</summary>
        static bool Dentro(Vector3 p, Obj B, out float prof)
        {
            prof = float.MaxValue;
            int votos = 0;
            foreach (var dir in new[] { new Vector3(0.577f, 0.577f, 0.577f), new Vector3(-0.6f, 0.2f, 0.775f), new Vector3(0.1f, -0.99f, 0.05f) })
            {
                int n = 0; float primeiro = float.MaxValue;
                foreach (var h in Physics.RaycastAll(p, dir.normalized, 20f, 1 << Camada, QueryTriggerInteraction.Ignore))
                    if (B.cols.Contains(h.collider as MeshCollider)) { n++; primeiro = Mathf.Min(primeiro, h.distance); }
                if (n % 2 == 1) { votos++; prof = Mathf.Min(prof, primeiro); }
            }
            // maioria: 2 de 3 direções concordam (malhas com pequenos buracos não dão falso positivo)
            if (votos < 2) { prof = 0f; return false; }
            return true;
        }
    }
}
