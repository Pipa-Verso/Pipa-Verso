// 17/10/2026 (grind): só lê — como é a malha Guarda_corpos / Escadaria_* da Laje Nova (pedaços, medidas)
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var nome in new[] { "Guarda_corpos", "Rampa_Guarda_corpos", "Escadaria_Leste", "Escada_Circuito_A" }) {
        var go = GameObject.Find(nome); var mf = go ? go.GetComponent<MeshFilter>() : null; if (!mf) { sb.AppendLine(nome + ": sem malha"); continue; }
        var m = mf.sharedMesh; var r = go.GetComponent<MeshRenderer>();
        sb.AppendLine($"{nome}: {m.vertexCount} v, {m.triangles.Length / 3} tri, submalhas {m.subMeshCount}, mats {string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "-"))}, escala {go.transform.lossyScale}");
        var v = m.vertices; var L = mf.transform.localToWorldMatrix;
        // amostra: 12 vértices espalhados
        for (int i = 0; i < 6; i++) sb.AppendLine("   v " + (Vector3)L.MultiplyPoint3x4(v[i * v.Length / 6]));
    }
    return sb.ToString();
} }
