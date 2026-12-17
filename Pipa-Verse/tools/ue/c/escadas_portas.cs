using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using PipaVerse;

// Modo de edição. Para cada escada de laje: triângulos de porta/janela (materiais madeira/vidro) da cidade que caem
// dentro da caixa da escada alargada 0,25 m (porta tapada pela escada), e vértices da escada dentro de caixas de prédio.
public static class Script
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var raizEsc = GameObject.Find("EscadasLaje");
        if (raizEsc == null) return "sem EscadasLaje";
        // malhas de abertura da cidade
        var aberturas = new List<(Mesh m, Matrix4x4 M, string nome)>();
        foreach (var mf in GameObject.Find("ReeloCity").GetComponentsInChildren<MeshFilter>())
        {
            var r = mf.GetComponent<MeshRenderer>(); if (r == null || mf.sharedMesh == null) continue;
            bool ab = false;
            foreach (var mat in r.sharedMaterials) { if (mat == null) continue; var n = mat.name.ToLowerInvariant(); if (n.Contains("madeira") || n.Contains("vidro")) ab = true; }
            if (ab) aberturas.Add((mf.sharedMesh, mf.transform.localToWorldMatrix, mf.name));
        }
        sb.AppendLine($"malhas de abertura: {aberturas.Count}");
        var caixas = new List<BoxCollider>();
        foreach (Transform t in GameObject.Find("Colisao").transform) { var b = t.GetComponent<BoxCollider>(); if (b != null && b.name != "Cuboid_0" && b.bounds.size.y < 30) caixas.Add(b); }
        foreach (Transform c in raizEsc.transform)
        {
            var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var cx = b; cx.Expand(new Vector3(0.5f, 0f, 0.5f));
            int tris = 0; var quem = new HashSet<string>(); float yMin = 99, yMax = -99;
            foreach (var (m, M, nome) in aberturas)
            {
                if (!cx.Intersects(new Bounds(M.MultiplyPoint3x4(m.bounds.center), Vector3.Scale(m.bounds.size, new Vector3(Mathf.Abs(M.lossyScale.x), Mathf.Abs(M.lossyScale.y), Mathf.Abs(M.lossyScale.z))) + Vector3.one * 200f))) { }
                var vs = m.vertices; var ts = m.triangles;
                for (int i = 0; i < ts.Length; i += 3)
                {
                    var a = M.MultiplyPoint3x4(vs[ts[i]]); var bb = M.MultiplyPoint3x4(vs[ts[i + 1]]); var cc = M.MultiplyPoint3x4(vs[ts[i + 2]]);
                    var ctr = (a + bb + cc) / 3f;
                    if (cx.Contains(ctr)) { tris++; quem.Add(nome); yMin = Mathf.Min(yMin, ctr.y); yMax = Mathf.Max(yMax, ctr.y); }
                }
            }
            // escada dentro de prédio
            float dentro = 0f;
            foreach (var mf in c.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var vs = mf.sharedMesh.vertices; var M = mf.transform.localToWorldMatrix;
                for (int i = 0; i < vs.Length; i += 4)
                {
                    var w = M.MultiplyPoint3x4(vs[i]);
                    foreach (var bx in caixas)
                    {
                        if (!bx.bounds.Contains(w)) continue;
                        var l = bx.transform.InverseTransformPoint(w) - bx.center; var h = bx.size * 0.5f;
                        float d = Mathf.Min(h.x - Mathf.Abs(l.x), h.z - Mathf.Abs(l.z), h.y - Mathf.Abs(l.y));
                        dentro = Mathf.Max(dentro, d);
                    }
                }
            }
            sb.AppendLine($"{c.name} centro={b.center:F1} tam={b.size:F1} trisAbertura={tris} y={yMin:F1}..{yMax:F1} ({string.Join(",", quem.Take(3))}) dentroPredio={dentro * 100:F0}cm");
        }
        File.WriteAllText(Path.GetFullPath("../production/qa/evidence/cena-2026-09-30/escadas_portas.txt"), sb.ToString());
        return sb.ToString();
    }
}
