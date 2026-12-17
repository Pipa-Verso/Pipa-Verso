// [19/10/2026] Só leitura: para cada Predio_Q* do Centro, a direção da frente (centro do prédio → peça Porta*/Terreo_lojas*),
// arredondada para o eixo mais próximo. Saída: tools/predios_centro/predios_q_frente.json {nome: [dx, dz]}.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    var linhas = new List<string>(); int sem = 0;
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!t.name.StartsWith("Predio_Q") || !t.parent || t.parent.name != "Bairro_Centro") continue;
      var rs = t.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      var portas = t.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Porta")).ToList();
      if (portas.Count == 0) { sem++; continue; }
      var pb = portas[0].bounds; foreach (var r in portas) pb.Encapsulate(r.bounds);
      var d = pb.center - b.center; d.y = 0;
      // normaliza pela meia-largura da caixa para comparar eixos
      float ax = d.x / Mathf.Max(0.1f, b.extents.x), az = d.z / Mathf.Max(0.1f, b.extents.z);
      Vector2 f = Mathf.Abs(ax) > Mathf.Abs(az) ? new Vector2(Mathf.Sign(ax), 0) : new Vector2(0, Mathf.Sign(az));
      linhas.Add($"\"{t.name}\":[{f.x},{f.y}]");
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/predios_centro/predios_q_frente.json", "{" + string.Join(",", linhas) + "}");
    return linhas.Count + " com frente; sem porta: " + sem;
  }
}
