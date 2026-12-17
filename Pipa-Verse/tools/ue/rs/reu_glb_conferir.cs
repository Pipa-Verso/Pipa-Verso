// 11/11/2026 (pipa-verse-db): só lê — confere se Resources/Reu/reu_pedra e reu_meada carregam com malha e material
using UnityEngine;
public static class Script
{
    public static string Run()
    {
        string s = "";
        foreach (var n in new[] { "Reu/reu_pedra", "Reu/reu_meada" })
        {
            var pf = Resources.Load<GameObject>(n);
            if (pf == null) { s += n + ": NULL; "; continue; }
            var mf = pf.GetComponentInChildren<MeshFilter>(true); var mr = pf.GetComponentInChildren<MeshRenderer>(true);
            var m = mf ? mf.sharedMesh : null;
            s += $"{n}: filhos={pf.transform.childCount} malha={(m ? m.name + " v=" + m.vertexCount + " tam=" + m.bounds.size.ToString("F3") : "NENHUMA")} mat={(mr ? string.Join(",", System.Array.ConvertAll(mr.sharedMaterials, x => x ? x.name + "/" + x.shader.name : "null")) : "NENHUM")}; ";
        }
        return s;
    }
}
