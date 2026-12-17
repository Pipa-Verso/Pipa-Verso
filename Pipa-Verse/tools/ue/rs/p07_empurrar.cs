using UnityEngine; using System.Text; using System.Collections.Generic;
// P07 (24/11), TESTE em Play (só a sessão de Play; não grava arquivo): empurra pela normal SÓ os vértices listados da peça de roupa,
// na malha em repouso (sharedMesh), para os que já estão dentro do tronco em bind pose. Arg "@ARG@" = "nomeDaMalha|i,j,k|mm".
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "@ARG@".Split('|'); string nome = a[0]; var ci = System.Globalization.CultureInfo.InvariantCulture;
    var idx = new List<int>(); foreach (var s in a[1].Split(',')) if (int.TryParse(s, out var i)) idx.Add(i);
    float mm = float.Parse(a[2], ci) / 1000f;
    var feitas = new HashSet<Mesh>(); var sb = new StringBuilder();
    foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) {
      var me = smr.sharedMesh; if (me == null || me.name != nome || feitas.Contains(me) || !me.isReadable) continue;
      feitas.Add(me); var v = me.vertices; var n = me.normals;
      foreach (int i in idx) if (i >= 0 && i < v.Length && i < n.Length) v[i] += n[i].normalized * mm;
      me.vertices = v; me.RecalculateBounds();
      sb.AppendLine($"{me.name}: {idx.Count} vértices empurrados {mm * 1000f:F1} mm pela normal (usada por {smr.name})");
    }
    if (feitas.Count == 0) sb.AppendLine("malha não achada: " + nome);
    System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p07_pipas_fio/medidas/empurrar.txt", $"--- {System.DateTime.Now:HH:mm:ss}\n" + sb);
    return sb.ToString();
  }
}
