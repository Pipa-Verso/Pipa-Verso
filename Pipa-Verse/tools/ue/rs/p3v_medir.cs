// 11/11/2026 (agente 1B-pipas-remover): mede a pipa de 2 varetas (classica_fina) x a de 3 varetas (raia_fina) no "Corpo" de
// PipaRealista.Construir: caixa, fundo (z mínimo, lado da parede), borda na altura da pegada da mão (y = 0,231) e, para cada
// PipaDecorativa da cena aberta, a folga até a parede atrás (raio para −frente). Só lê: cria objetos temporários e apaga.
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
public static class Script
{
    static List<Vector3> Pts(GameObject g)
    {
        var l = new List<Vector3>();
        var lg = g.GetComponent<LODGroup>();
        var lods = lg.GetLODs();
        foreach (var r in lods[0].renderers)
        {
            var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
            if (r.name == "Rabiola") continue;
            var m = mf.sharedMesh;
            if (!m.isReadable) { var b = r.bounds; l.Add(g.transform.InverseTransformPoint(b.min)); l.Add(g.transform.InverseTransformPoint(b.max)); continue; }
            foreach (var v in m.vertices) l.Add(g.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
        }
        return l;
    }
    static string Medir(string modelo, out float zmin)
    {
        var g = PipaVerse.PipaRealista.Construir(Color.white, Color.white, false, null, 1f, modelo);
        var p = Pts(g);
        var b = new Bounds(p[0], Vector3.zero); foreach (var q in p) b.Encapsulate(q);
        float bx = -9, bxz = 0; foreach (var q in p) if (Mathf.Abs(q.y - 0.231f) < 0.01f && q.x > bx) { bx = q.x; bxz = q.z; }
        zmin = b.min.z;
        int tris = 0; foreach (var r in g.GetComponent<LODGroup>().GetLODs()[0].renderers) { var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) tris += mf.sharedMesh.triangles.Length / 3; }
        Object.DestroyImmediate(g);
        return $"{modelo}: x {b.min.x:0.000}..{b.max.x:0.000} y {b.min.y:0.000}..{b.max.y:0.000} z {b.min.z:0.0000}..{b.max.z:0.0000} | borda na pegada (y=0,231) x={bx:0.0000} z={bxz:0.0000} | LOD0 {tris} tri";
    }
    public static string Run()
    {
        var sb = new StringBuilder();
        sb.AppendLine(Medir("classica_fina", out float zc));
        sb.AppendLine(Medir("raia_fina", out float zr));
        sb.AppendLine(Medir("raia_grossa", out _));
        Physics.SyncTransforms();
        int n = 0, risco = 0;
        foreach (var d in Object.FindObjectsByType<PipaVerse.PipaDecorativa>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (d.tipo != PipaVerse.PipaDecorativa.Tipo.Pipa) continue;
            n++;
            var t = d.transform; var o = t.position; var tras = -t.forward;
            float s = d.altura;
            string parede = "sem parede a 0,5 m";
            float folgaC = float.NaN, folgaR = float.NaN;
            if (Physics.Raycast(o + tras * -0.0f, tras, out var h, 0.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                folgaC = h.distance + zc * s; folgaR = h.distance + zr * s;   // zmin < 0: quanto o fundo da pipa vai para trás
                parede = $"parede a {h.distance * 1000f:0} mm ({h.collider.name}) folga clássica {folgaC * 1000f:0.0} mm raia {folgaR * 1000f:0.0} mm";
                if (folgaR < 0f) risco++;
            }
            sb.AppendLine($"  {d.name} alt {s:0.00}: {parede}");
        }
        sb.AppendLine($"{n} pipas de cenário; raia entra na parede em {risco}");
        return sb.ToString();
    }
}
