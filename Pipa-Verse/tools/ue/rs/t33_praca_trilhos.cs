// 22/11/2026 (T33): a pista de skate da Praça (ReeloCityBairros/Bairro_Praca/Pista_skate — a do vídeo do Eduardo: chão vermelho,
// campo de pipa atrás) NUNCA teve gatilhos Grind_* (só as 3 pistas Lojas_Rodas têm) → nenhum grind ali, nem com manobra na vaga.
// Em Play, com o setor carregado: lê o colisor (malha) de cada peça, acha o topo plano (vértices a até 1 cm do mais alto) e faz um
// trilho em cada borda comprida do topo (barra fina = linha do meio); mede o perfil do topo pela malha de verdade (raios de cima,
// −8…+8 cm a cada 2,5 mm). Grava tools/pedidos_2026-11-22/t33_corrimao/trilhos_extra.json (copiar para Resources fora do Play).
using UnityEngine; using System.Text; using System.Globalization; using System.Collections.Generic;
public static class Script {
  static readonly string[] PECAS = { "Skate_corrimao_reto", "Skate_ledge_1", "Skate_ledge_2", "Skate_funbox", "Skate_quarter_sul", "Skate_quarter_leste", "Skate_plataforma_degraus" };
  public static string Run() {
    var ci = CultureInfo.InvariantCulture; var js = new StringBuilder("{\"trilhos\":[\n"); var rel = new StringBuilder(); int n = 0;
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
      if (System.Array.IndexOf(PECAS, t.name) < 0 || t.parent == null || t.parent.name != "Pista_skate") continue;
      var mc = t.GetComponent<MeshCollider>(); if (mc == null || mc.sharedMesh == null) { rel.Append(t.name + ": sem colisor; "); continue; }
      var vs = mc.sharedMesh.vertices; var M = t.localToWorldMatrix; float ymax = float.MinValue;
      var w = new List<Vector3>(); foreach (var v in vs) { var p = M.MultiplyPoint3x4(v); w.Add(p); ymax = Mathf.Max(ymax, p.y); }
      float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
      foreach (var p in w) if (p.y > ymax - 0.01f) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); }
      float lx = x1 - x0, lz = z1 - z0; var linhas = new List<(Vector3 a, Vector3 b, string lado)>();
      if (lx >= lz) { if (lz < 0.15f) linhas.Add((new Vector3(x0, ymax, (z0 + z1) / 2), new Vector3(x1, ymax, (z0 + z1) / 2), "meio")); else { linhas.Add((new Vector3(x0, ymax, z0), new Vector3(x1, ymax, z0), "z0")); linhas.Add((new Vector3(x0, ymax, z1), new Vector3(x1, ymax, z1), "z1")); } }
      else { if (lx < 0.15f) linhas.Add((new Vector3((x0 + x1) / 2, ymax, z0), new Vector3((x0 + x1) / 2, ymax, z1), "meio")); else { linhas.Add((new Vector3(x0, ymax, z0), new Vector3(x0, ymax, z1), "x0")); linhas.Add((new Vector3(x1, ymax, z0), new Vector3(x1, ymax, z1), "x1")); } }
      rel.Append($"{t.name}: topo y={ymax.ToString("0.000", ci)} x {x0.ToString("0.00", ci)}..{x1.ToString("0.00", ci)} z {z0.ToString("0.00", ci)}..{z1.ToString("0.00", ci)} → {linhas.Count} trilho(s); ");
      foreach (var (a0, b0, lado) in linhas) {
        if ((b0 - a0).magnitude < 0.8f) continue;
        var a = a0; var b = b0; var d = (b - a).normalized; var lat = Vector3.Cross(Vector3.up, d).normalized; float len = (b - a).magnitude;
        // perfil: 65 faixas de −8 a +8 cm, o mais alto (em relação à linha) em 5 pontos ao longo; −9 = nada sólido
        var alt = new float[65];
        for (int i = 0; i < 65; i++) {
          float off = -0.08f + i * 0.0025f; float melhor = -9f;
          for (int k = 1; k <= 5; k++) {
            var p = a + d * (len * k / 6f) + lat * off;
            if (mc.Raycast(new Ray(p + Vector3.up * 0.3f, Vector3.down), out var h, 0.45f)) { float dy = h.point.y - p.y; if (dy > -0.12f) melhor = Mathf.Max(melhor, dy); }
          }
          alt[i] = melhor;
        }
        string Num(float f) => f.ToString("0.#####", ci);
        js.Append(n > 0 ? ",\n" : "").Append("{\"nome\":\"Extra/Praca/").Append(t.name).Append("_").Append(lado).Append("\",\"ok\":1,\"a\":[").Append(Num(a.x)).Append(",").Append(Num(a.y)).Append(",").Append(Num(a.z))
          .Append("],\"b\":[").Append(Num(b.x)).Append(",").Append(Num(b.y)).Append(",").Append(Num(b.z)).Append("],\"alturas\":[");
        for (int i = 0; i < 65; i++) js.Append(i > 0 ? "," : "").Append(Num(alt[i]));
        js.Append("]}"); n++;
      }
    }
    js.Append("\n]}\n");
    if (n == 0) return "nenhum trilho (setor da praça carregado?) " + rel;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t33_corrimao/trilhos_extra.json", js.ToString());
    return $"{n} trilhos gravados | {rel}";
  }
}
