using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
// 29/10/2026 (cenário T14): colisor simplificado (caixa sólida, sem malha visível) no térreo dos 4 prédios do Sketchfab que ainda prendiam
// (Predio_15, Predio_167, Predio_137, Predio_sanzio) e no bolsão da quina da Escadaria_Central da Laje Nova (no fim só as palmeiras do sanzio prendiam). ARG: simular | aplicar
// Caixa = união dos colisores do prédio que descem abaixo de 1,9 m (o que o corpo do jogador toca), de y=chão até chão+2,6 m.
// Mede: sondas presas antes/depois (sonda do t14v3, mais densa: 72 direções x 5 deslocamentos x a pé/bike) e quanto chão de outros objetos a caixa cobre.
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/";
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static readonly string[] ALVOS = { "ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_15_nine_story_building_of_the_post_soviet",
    "ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_167_a_bim_solution_residential_building_mode",
    "ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_137_pr_dio_para_sketchfab",
    "ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_sanzio_-_predio" };
  static readonly string[] BOLSAO_PAI = { "ReeloCityBairros/Bairro_LajeNova/Escadaria_Central" };
  static readonly Vector3[] BOLSAO_P = { new Vector3(-39.66f, 6.67f, 345.47f) };
  static GameObject GOcc; static CharacterController CC;
  public static string Run() {
    string modo = "@ARG@"; var sb = new StringBuilder(); var novos = new List<GameObject>();
    GOcc = new GameObject("t14_cc_tmp"); GOcc.hideFlags = HideFlags.HideAndDontSave; GOcc.layer = 9;
    CC = GOcc.AddComponent<CharacterController>(); CC.radius = 0.32f; CC.height = 1.84f; CC.center = new Vector3(0, 0.92f, 0); CC.stepOffset = 0.2f; CC.slopeLimit = 50; CC.skinWidth = 0.02f; CC.minMoveDistance = 0;
    var unidades = ALVOS.Select(a => GameObject.Find(a)).Where(g => g).Select(g => g.transform).ToList();
    var casa = GameObject.Find("ReeloCityBairros/CasasNovas/LajeNova_Favela/CasaFavela_LN_066_B_7fb0d8"); if (casa) unidades.Add(casa.transform);
    Physics.SyncTransforms();
    sb.AppendLine("unidades testadas: " + string.Join(", ", unidades.Select(u => u.name)));
    var antes = Sondas(unidades); sb.AppendLine("ANTES: " + antes);
    // Predio_sanzio: as palmeiras (Hyophorbe, folhas baixas de 0,91 a 1,63 m) ficam a 0,5 m da fachada (x 416,72): vão menor que o jogador (0,64 m).
    // Cada palmeira ganha UMA caixa sólida da touceira até a parede (y do chão a 1,65 m): o jogador bate na palmeira e desliza, sem entrar no vão.
    var san = GameObject.Find(ALVOS[3]);
    if (san && !san.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("Colisor_Palmeira_T14"))) {
      foreach (var r in san.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Hyophorbe_Lagenicaulis_trunk") && r.name.Contains("Material #39_0") && !r.name.EndsWith("_LOD1"))) {
        var bf = r.bounds; float parede = 416.72f; if (bf.max.x > parede + 0.01f || parede - bf.max.x > 0.70f) { sb.AppendLine("pulei " + r.name + " (não encosta na fachada)"); continue; }
        var min = new Vector3(bf.min.x, 0.15f, bf.min.z); var max = new Vector3(parede, 1.65f, bf.max.z);
        novos.Add(Caixa(r.transform.parent, "Colisor_Palmeira_T14", (min + max) / 2f, max - min, sb)); }
    } else sb.AppendLine("palmeiras: já tinham caixa ou prédio não achado");
    Physics.SyncTransforms();
    var depois = Sondas(unidades); sb.AppendLine("DEPOIS: " + depois);
    bool ok = depois.StartsWith("PRESOS=0");
    if (modo == "aplicar" && ok) { var cena = EditorSceneManager.GetActiveScene(); foreach (var n in novos) EditorUtility.SetDirty(n); EditorSceneManager.MarkSceneDirty(cena); sb.Insert(0, "APLICADO salvo=" + EditorSceneManager.SaveScene(cena) + "\n"); }
    else { foreach (var n in novos) Object.DestroyImmediate(n); sb.Insert(0, (modo == "aplicar" ? "NAO APLICADO (ainda preso)" : "SIMULADO") + "\n"); }
    Object.DestroyImmediate(GOcc); Physics.SyncTransforms();
    System.IO.File.WriteAllText(PASTA + "t14_terreo_" + modo + "_29-10.txt", sb.ToString());
    return sb.ToString();
  }
  // caixa alinhada ao mundo, filha do prédio (compensa escala/rotação do pai)
  static GameObject Caixa(Transform pai, string nome, Vector3 centro, Vector3 tam, StringBuilder sb) {
    var go = new GameObject(nome); go.layer = pai.gameObject.layer; go.transform.SetParent(pai, false);
    go.transform.position = centro; go.transform.rotation = Quaternion.identity;
    var ls = pai.lossyScale; go.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
    Physics.SyncTransforms();
    var bc = go.AddComponent<BoxCollider>(); var s = go.transform.lossyScale; bc.size = new Vector3(tam.x / s.x, tam.y / s.y, tam.z / s.z);
    Physics.SyncTransforms(); var bw = bc.bounds;
    sb.AppendLine($"{pai.name}/{nome}: ({bw.min.x:F2},{bw.min.y:F2},{bw.min.z:F2})..({bw.max.x:F2},{bw.max.y:F2},{bw.max.z:F2}) = {bw.size.x:F2} x {bw.size.y:F2} x {bw.size.z:F2} m");
    sb.AppendLine("   cobre " + Cobre(bw, pai));
    return go;
  }
  // chão andável de OUTROS objetos (calçada, rua) dentro da caixa sem peça do próprio prédio por cima até 2,4 m
  static string Cobre(Bounds b, Transform pred) {
    int n = 0, livre = 0; var nomes = new Dictionary<string, int>();
    for (float x = b.min.x + 0.25f; x < b.max.x; x += 0.5f) for (float z = b.min.z + 0.25f; z < b.max.z; z += 0.5f) {
      n++; var o = new Vector3(x, b.min.y + 2.4f, z);
      var hs = Physics.RaycastAll(o, Vector3.down, 3.0f, MASK, QueryTriggerInteraction.Ignore).Where(h => !h.collider.name.StartsWith("Colisor_")).OrderBy(h => h.distance).ToArray();
      if (hs.Length == 0) continue; var h0 = hs[0];
      if (h0.collider.transform.IsChildOf(pred)) continue;
      livre++; var k = h0.collider.name; nomes[k] = nomes.TryGetValue(k, out var v) ? v + 1 : 1; }
    return $"{livre * 0.25f:F1} m² de chão de outros objetos sem nada do prédio por cima ({string.Join(", ", nomes.OrderByDescending(kv => kv.Value).Take(4).Select(kv => kv.Key + " " + (kv.Value * 0.25f).ToString("F1")))}) em {n * 0.25f:F0} m² de caixa";
  }
  static string Sondas(List<Transform> us) {
    int nP = 0, pres = 0; var sb = new StringBuilder(); float[] passos = { 0.12f, 0.22f };
    foreach (var u in us) { var cols = u.GetComponentsInChildren<Collider>(false).Where(c => c.enabled && !c.isTrigger).ToArray(); if (cols.Length == 0) continue;
      var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds);
      for (int k = 0; k < 72; k++) foreach (var passo in passos) {
        float a = k * 5f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
        float ext = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z; var lado0 = Vector3.Cross(Vector3.up, d);
        foreach (float desl in new[] { -0.7f, -0.35f, 0f, 0.35f, 0.7f }) {
          var alvo = new Vector3(b.center.x, 0, b.center.z) + lado0 * (Mathf.Abs(lado0.x) * b.extents.x + Mathf.Abs(lado0.z) * b.extents.z) * desl;
          var ini = alvo + d * (ext + 2.0f);
          if (!Physics.Raycast(new Vector3(ini.x, b.min.y + 2.5f, ini.z), Vector3.down, out var hc, 8f, MASK, QueryTriggerInteraction.Ignore)) continue;
          ini.y = hc.point.y + 0.03f;
          if (Physics.CheckCapsule(ini + Vector3.up * 0.34f, ini + Vector3.up * 1.5f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
          if (Coberto(ini)) continue; nP++;
          GOcc.transform.position = ini; Physics.SyncTransforms(); int enc = 0; float maxD = ext + 4.0f;
          for (int s = 0; s < 400; s++) { var an = GOcc.transform.position; CC.Move(-d * passo + Vector3.down * 0.35f); var mv = GOcc.transform.position - an; mv.y = 0;
            if (mv.magnitude < 0.03f) { if (++enc >= 6) break; } else enc = 0; if (Vector3.Dot(GOcc.transform.position - ini, -d) > maxD) break; }
          var bate = GOcc.transform.position; float melhor = 0f; var lado = Vector3.Cross(Vector3.up, d);
          foreach (var e in new[] { d, lado, -lado, (d + lado).normalized, (d - lado).normalized }) { GOcc.transform.position = bate; Physics.SyncTransforms();
            for (int s = 0; s < 25; s++) CC.Move(e * 0.12f + Vector3.down * 0.35f); var dd = GOcc.transform.position - bate; dd.y = 0; melhor = Mathf.Max(melhor, dd.magnitude); if (melhor > 1.0f) break; }
          if (melhor < 0.25f) { pres++; if (pres <= 12) sb.Append($" | PRESO {u.name} dir{k * 5} pos=({bate.x:F2};{bate.y:F2};{bate.z:F2})"); }
        } } }
    return $"PRESOS={pres} sondas={nP}" + sb;
  }
  static bool Coberto(Vector3 p) { bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; bool r = Physics.Raycast(p + Vector3.up * 1.0f, Vector3.up, 40f, MASK, QueryTriggerInteraction.Ignore); Physics.queriesHitBackfaces = hb; return r; }
}
