// 22/11/2026 (T33): para cada gatilho Grind_* da cena: topo sólido de verdade (raio de cima, sem gatilhos) × linha do gatilho
using UnityEngine; using System.Text; using System.Globalization;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); int n = 0, ruins = 0; var ci = CultureInfo.InvariantCulture;
  var perfis = new System.Collections.Generic.Dictionary<string, float>();
  foreach (var bc in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)) {
    if (!bc.isTrigger || !bc.name.StartsWith("Grind_")) continue; n++;
    var t = bc.transform; var c = t.TransformPoint(bc.center); var meio = t.forward * (bc.size.z * t.lossyScale.z * 0.5f);
    Vector3 A = c - meio, B = c + meio; var lado = Vector3.Cross(Vector3.up, (B - A).normalized).normalized;
    string linha = ""; float soma = 0; int k = 0; float mn = 9, mx = -9;
    for (int i = 1; i <= 5; i++) { var p = Vector3.Lerp(A, B, i / 6f); float melhor = float.NaN;
      foreach (var w in new[] { 0f, -0.03f, 0.03f, -0.06f, 0.06f }) {
        if (Physics.Raycast(p + lado * w + Vector3.up * 0.7f, Vector3.down, out var h, 1.0f, ~0, QueryTriggerInteraction.Ignore)) { float d = h.point.y - p.y; if (float.IsNaN(melhor) || d > melhor) melhor = d; } }
      if (!float.IsNaN(melhor)) { soma += melhor; k++; mn = Mathf.Min(mn, melhor); mx = Mathf.Max(mx, melhor); } }
    float med = k > 0 ? soma / k : float.NaN; bool ruim = float.IsNaN(med) || Mathf.Abs(med) > 0.03f; if (ruim) ruins++;
    var cam = t.name; var tt = t; while (tt.parent != null) { tt = tt.parent; cam = tt.name + "/" + cam; }
    sb.AppendLine(string.Format(ci, "{0}\t{1:0}\t{2:0}\t{3:0}\t{4}\t{5}", cam, med * 1000f, mn * 1000f, mx * 1000f, k, ruim ? "RUIM" : "ok"));
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t33_corrimao/trilhos_topo.tsv", "caminho\tmedia_mm\tmin_mm\tmax_mm\tpontos\tsituacao\n" + sb);
  return $"{n} trilhos, {ruins} com topo sólido a mais de 3 cm da linha (ou sem nada)";
} }
