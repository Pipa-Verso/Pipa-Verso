// T7 (20/10/2026): MEDE a rua curvada nova por raios (modo de edição, só leitura). A cada 0,5 m do eixo novo, raios de cima em
// 0 / ±1,75 / ±3,40 (pista), ±3,62 e ±(borda−0,15) (calçada). Mede: o que o raio acerta primeiro, altura da pista, meio-fio
// (calçada − pista), degrau entre amostras vizinhas, e NavMesh da Laje Nova (carregado temporariamente) na pista e na calçada.
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms();
    var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T7_rua_curva/saida/eixo_novo.json"));
    var C = ((JArray)J["C"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToArray(); var Z = ((JArray)J["z"]).Select(q => (float)q).ToArray();
    var ME = ((JArray)J["meia_esq"]).Select(q => (float)q).ToArray(); var MD = ((JArray)J["meia_dir"]).Select(q => (float)q).ToArray();
    var nav = Resources.Load<NavMeshData>("NavMeshBairros/LajeNova"); var inst = nav ? NavMesh.AddNavMeshData(nav) : default;
    var acertos = new Dictionary<string, int>(); var outros = new List<string>();
    float pMin = 9, pMax = -9, gMin = 9, gMax = -9, degMax = 0; int n = 0, navOkP = 0, navOkC = 0, navTot = 0, falhas = 0;
    float[] antY = null; var baixos = new List<string>(); int gOk = 0; var sb = new System.Text.StringBuilder();
    for (int i = 2; i < C.Length - 2; i++) {
      var t = (C[i + 1] - C[i - 1]).normalized; var nr = new Vector2(-t.y, t.x);
      float[] offs = { 0, 1.75f, -1.75f, 3.40f, -3.40f, 3.62f, -3.62f, ME[i] - 0.15f, -(MD[i] - 0.15f) };
      var ys = new float[offs.Length];
      for (int k = 0; k < offs.Length; k++) {
        var p = C[i] + nr * offs[k]; var o = new Vector3(p.x, Z[i] + 30f, p.y);
        var hits = Physics.RaycastAll(o, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToArray();
        if (hits.Length == 0) { falhas++; ys[k] = float.NaN; continue; }
        var h0 = hits[0]; string cam = h0.collider.name; for (var pp = h0.collider.transform.parent; pp && pp.name != "ReeloCityBairros"; pp = pp.parent) cam = pp.name + "/" + cam;
        // ignora o que está muito acima da rua (toldo, fio, copa ≥ 4,5 m) e registra o resto como "outro"
        int j = 0; while (j < hits.Length && hits[j].point.y > Z[i] + 4.5f) j++;
        if (j >= hits.Length) { falhas++; ys[k] = float.NaN; continue; }
        var h = hits[j]; cam = h.collider.name; for (var pp = h.collider.transform.parent; pp && pp.name != "ReeloCityBairros"; pp = pp.parent) cam = pp.name + "/" + cam;
        acertos[cam] = acertos.TryGetValue(cam, out var c0) ? c0 + 1 : 1; ys[k] = h.point.y;
        if (!cam.Contains("LN_RuaCurva") && !cam.Contains("Asfalto_LN_Rampa") && !cam.Contains("Calcada_LN_Rampa") && !cam.Contains("MalhaViaria/Asfalto") && !cam.Contains("MalhaViaria/Calcadas") && !cam.Contains("Rua_do_Patio_T14"))
          if (outros.Count < 40) outros.Add($"s{i * 0.5f:F1} off{offs[k]:F2} {cam} y{h.point.y - Z[i]:F2}");
        if (k < 5) { float dy = h.point.y - Z[i]; pMin = Mathf.Min(pMin, dy); pMax = Mathf.Max(pMax, dy); }
        if (nav && (k == 0 || k == 7)) { navTot++; if (NavMesh.SamplePosition(h.point, out var nh, 0.6f, NavMesh.AllAreas) && Mathf.Abs(nh.position.y - h.point.y) < 0.3f) { if (k == 0) navOkP++; else navOkC++; } }
      }
      for (int lado = 0; lado < 2; lado++) { float a = ys[3 + lado], b = ys[5 + lado]; if (float.IsNaN(a) || float.IsNaN(b)) continue; float g = b - a; if (g < 0.12f) baixos.Add($"s{i * 0.5f:F0}{(lado == 0 ? 'E' : 'D')}"); else gOk++; gMin = Mathf.Min(gMin, g); gMax = Mathf.Max(gMax, g); }
      if (antY != null) for (int k = 0; k < 5; k++) if (!float.IsNaN(ys[k]) && !float.IsNaN(antY[k])) degMax = Mathf.Max(degMax, Mathf.Abs(Mathf.Abs(ys[k] - antY[k]) - Mathf.Abs(Z[i] - Z[i - 1])));
      antY = ys; n++;
    }
    if (nav) NavMesh.RemoveNavMeshData(inst);
    sb.Append($"amostras {n} x 9 raios; falhas {falhas}\n");
    sb.Append($"pista: altura - eixo {pMin:F3}..{pMax:F3} m\n");
    sb.Append($"meio-fio (calçada a 3,62 - pista a 3,40): {gMin:F3}..{gMax:F3} m\n");
    sb.Append($"meio-fio ≥ 0,12 m em {gOk} pontos; abaixo (encontros de rua, sem guia): {baixos.Count} = {string.Join(",", baixos)}\n");
    sb.Append($"degrau entre amostras vizinhas (a 0,5 m, descontando a rampa): máx {degMax:F3} m\n");
    sb.Append($"NavMesh LajeNova: pista {navOkP}, calçada {navOkC} de {navTot} pontos\n");
    sb.Append("acertos: " + string.Join(", ", acertos.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + "=" + kv.Value)) + "\n");
    sb.Append("outros: " + string.Join(" ; ", outros) + "\n");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T7_rua_curva/saida/medicao.txt", sb.ToString());
    return sb.ToString().Replace("\n", " | ");
  }
}
