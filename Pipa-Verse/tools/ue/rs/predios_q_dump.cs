// [19/10/2026] Só leitura: lista os prédios Predio_Q* do Centro (posição, giro, caixa no mundo, triângulos, pai) para trocar pelos
// prédios do Sketchfab. Saída: tools/predios_centro/predios_q.json.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var lista = new List<string>(); var pais = new Dictionary<string, int>();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!t.name.StartsWith("Predio_Q")) continue;
      if (t.parent && t.parent.name.StartsWith("Predio_Q")) continue;
      var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue;
      var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      int tri = t.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh).Sum(f => (int)f.sharedMesh.GetIndexCount(0) / 3);
      string caminho = t.name; for (var p = t.parent; p; p = p.parent) caminho = p.name + "/" + caminho;
      string pai = t.parent ? t.parent.name : ""; pais[pai] = pais.TryGetValue(pai, out var n) ? n + 1 : 1;
      var I = System.Globalization.CultureInfo.InvariantCulture;
      lista.Add(string.Format(I, "{{\"nome\":\"{0}\",\"caminho\":\"{1}\",\"ativo\":{2},\"pos\":[{3:F2},{4:F2},{5:F2}],\"giro\":{6:F1},\"esc\":[{7:F3},{8:F3},{9:F3}],\"min\":[{10:F2},{11:F2},{12:F2}],\"max\":[{13:F2},{14:F2},{15:F2}],\"tri\":{16},\"filhos\":{17}}}",
        t.name, caminho, t.gameObject.activeInHierarchy ? "true" : "false", t.position.x, t.position.y, t.position.z, t.eulerAngles.y, t.lossyScale.x, t.lossyScale.y, t.lossyScale.z,
        b.min.x, b.min.y, b.min.z, b.max.x, b.max.y, b.max.z, tri, t.childCount));
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/predios_centro/predios_q.json", "[\n" + string.Join(",\n", lista) + "\n]");
    return lista.Count + " prédios; pais: " + string.Join(", ", pais.Select(k => k.Key + "=" + k.Value));
  }
}
