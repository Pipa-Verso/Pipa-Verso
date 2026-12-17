using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
// T14 v3, SÓ LEITURA: pisos do Parque (normais estavam para baixo; agora cópia virada). Em cada piso, pontos da borda: a cápsula
// vem da grama (1,5 m fora) e sobe no piso a 6 e 11 m/s; mede se ficou presa e se o pé ficou EM CIMA do piso (não afundado).
public static class Script { public static string Run() {
  int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  string[] P = { "Calcada_externa","Trilha_Oeste","Trilha_Sul","Trilha_Alameda_1","Trilha_bosque_circuito","Trilha_Alameda_2","Calcada_interna","Ligacao_lago_contorno","Piso_quarteiroes","Trilha_Palco","Contorno_campo","Ligacao_pavilhao","Passeio_lago","Ligacao_portao_norte","Ligacao_portao_lago" };
  var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
  var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
  var sb = new StringBuilder(); int nS = 0, nP = 0, nAf = 0, nTopo = 0;
  foreach (var nome in P) {
    var g = GameObject.Find("ReeloCityBairros/Bairro_Parque/" + nome); if (!g) { sb.AppendLine("SEM " + nome); continue; }
    var col = g.GetComponent<MeshCollider>(); var b = col.bounds; int s1 = 0, p1 = 0, a1 = 0;
    var rnd = new System.Random(7); int topo = 0, tent = 0;
    for (int i = 0; i < 6000 && s1 < 60; i++) {
      var q = new Vector3(b.min.x + (float)rnd.NextDouble() * b.size.x, b.max.y + 3f, b.min.z + (float)rnd.NextDouble() * b.size.z);
      if (!col.Raycast(new Ray(q, Vector3.down), out var hf, 10f)) continue; tent++; if (hf.normal.y > 0.7f) topo++;
      for (int k = 0; k < 8; k++) {
        var d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward; var o = hf.point + d * 1.5f;
        if (!Physics.Raycast(o + Vector3.up * 3f, Vector3.down, out var hg, 6f, MASK, QueryTriggerInteraction.Ignore) || hg.collider == col) continue;
        var ini = hg.point + Vector3.up * 0.03f; if (Physics.CheckCapsule(ini + Vector3.up * 0.34f, ini + Vector3.up * 1.5f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
        foreach (var passo in new[] { 0.12f, 0.22f }) {
          s1++; go.transform.position = ini; Physics.SyncTransforms();
          for (int st = 0; st < 14; st++) cc.Move(-d * passo + Vector3.down * 0.35f);
          var bate = go.transform.position; float sai = 0;
          foreach (var e in new[] { d, -d, Vector3.Cross(Vector3.up, d), -Vector3.Cross(Vector3.up, d) }) { go.transform.position = bate; Physics.SyncTransforms(); for (int st = 0; st < 25; st++) cc.Move(e * 0.12f + Vector3.down * 0.35f); var dd = go.transform.position - bate; dd.y = 0; sai = Mathf.Max(sai, dd.magnitude); if (sai > 1f) break; }
          if (sai < 0.25f) { p1++; sb.AppendLine($"  PRESO {nome} ({bate.x:F2};{bate.y:F2};{bate.z:F2})"); }
          if (col.Raycast(new Ray(new Vector3(bate.x, b.max.y + 3f, bate.z), Vector3.down), out var hb, 10f) && bate.y < hb.point.y - 0.03f) { a1++; if (a1 < 3) sb.AppendLine($"  AFUNDADO {nome} pe={bate.y:F2} piso={hb.point.y:F2}"); }
        }
        break;
      }
    }
    nS += s1; nP += p1; nAf += a1; nTopo += tent - topo;
    sb.AppendLine($"{nome}: sondas={s1} presos={p1} afundado={a1} raios_de_cima_no_topo={topo}/{tent}");
  }
  Object.DestroyImmediate(go);
  var cab = $"PARQUE sondas={nS} PRESOS={nP} AFUNDADOS={nAf} topo_falhou={nTopo}";
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/v3/parque_pisos.txt", cab + "\n" + sb);
  return cab + " | " + sb.ToString().Replace("\n", " | ").Replace("\"", "'");
}}
