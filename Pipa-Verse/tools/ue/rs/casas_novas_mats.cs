// [17/10/2026] Casas novas — confere os materiais de variante (shader, textura/cor aplicada) e o total do que entrou (só lê).
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
    var s = new System.Text.StringBuilder();
    foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/PipaVerse/Cenario/CasasNovas/Materiais" }).Select(AssetDatabase.GUIDToAssetPath).Take(30)) {
        var m = AssetDatabase.LoadAssetAtPath<Material>(g);
        string tex = "", cor = "";
        foreach (var p in new[] { "_BaseMap", "baseColorTexture", "_MainTex" }) if (m.HasProperty(p) && m.GetTexture(p)) tex = p + "=" + m.GetTexture(p).name;
        foreach (var p in new[] { "_BaseColor", "baseColorFactor", "_Color" }) if (m.HasProperty(p)) { cor = p + "=" + ColorUtility.ToHtmlStringRGB(m.GetColor(p)); break; }
        s.Append($"{m.name}: {m.shader.name} {tex} {cor}; ");
    }
    var raiz = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas");
    var rs = raiz.GetComponentsInChildren<MeshRenderer>(true);
    long tris = rs.Select(r => r.GetComponent<MeshFilter>()).Where(f => f && f.sharedMesh).Sum(f => (long)f.sharedMesh.triangles.Length / 3);
    s.Append($"\ncasas {raiz.Cast<Transform>().Sum(t => t.childCount)}, renderers {rs.Length}, colisores {raiz.GetComponentsInChildren<MeshCollider>(true).Length}, triângulos {tris / 1e6:F1} M");
    return s.ToString();
} }
