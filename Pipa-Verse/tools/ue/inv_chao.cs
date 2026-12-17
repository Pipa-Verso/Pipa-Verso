// Inventário do que é chão na cena: renderers cujo material/nome fala de piso, agrupados por raiz.
var sb = new System.Text.StringBuilder();
var chaves = new[] { "asfalto", "calcada", "calçada", "grama", "terra", "piso", "chao", "chão", "patamar", "pedra", "campo", "quadra", "terraco", "terraço", "meio", "guia", "rua" };
var por = new System.Collections.Generic.Dictionary<string, int>();
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshRenderer>(UnityEngine.FindObjectsSortMode.None))
{
    var mf = r.GetComponent<UnityEngine.MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
    string mats = string.Join("|", System.Array.ConvertAll(r.sharedMaterials, m => m == null ? "null" : m.name));
    string cam = r.name; var t = r.transform.parent; while (t != null) { cam = t.name + "/" + cam; t = t.parent; }
    string low = (cam + " " + mats).ToLowerInvariant();
    bool bate = false; foreach (var k in chaves) if (low.Contains(k)) { bate = true; break; }
    var b = r.bounds; var m2 = mf.sharedMesh;
    // só chão: malha "deitada" (altura pequena em relação à base) ou nome/material bate
    bool deitado = b.size.y < 1.5f && b.size.x > 3f && b.size.z > 3f;
    if (!bate && !deitado) continue;
    sb.AppendLine($"{(r.enabled ? "ON " : "off")} {cam} | mats={mats} | tris={m2.triangles.Length/3} | min=({b.min.x:F1},{b.min.y:F2},{b.min.z:F1}) max=({b.max.x:F1},{b.max.y:F2},{b.max.z:F1}) | leg={m2.isReadable}");
}
// raízes da cena
var raizes = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
sb.AppendLine("RAIZES: " + string.Join(", ", System.Array.ConvertAll(raizes, g => g.name + "(" + g.GetComponentsInChildren<UnityEngine.MeshRenderer>(true).Length + ")")));
System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_inv_chao.txt", sb.ToString());
return "linhas=" + sb.ToString().Split('\n').Length;
