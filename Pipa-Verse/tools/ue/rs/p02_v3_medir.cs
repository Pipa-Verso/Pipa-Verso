// 25/11/2026 (P02_V3) — SÓ em Play, um grupo (setor) por Play. Base: p02_final.cs.
// ARG = "prefixo grupo [t:s,t:s,...]"  grupo = praca | laje | centro | longe.
//  praca: para cada candidato (tinta t do Concreto_skate e Concreto_skate_obst + lisura s), às 12:00 e às 07:00, fotos de PERTO (câmera a
//         3–6 m) do funbox, dos 2 caixotes e do quarter, tiradas do lado da SOMBRA (face lateral sem sol à vista + topo ao sol), e a rua norte
//         (calçada a ≤ 30 m). Depois, juntas e escala: piso a 3 m e a 20 m.
//  laje:  candidatos aplicados só nos MAT_Pista_*_Laje (fator relativo da tinta t + lisura s); vista com a calçada mais perto.
//  centro: direção escolhida por raio com MAIS amostras de pista na sombra (n ≥ 30).
//  longe: câmera de jogo alta (CameraRig.retrato) a 25–35 m de altura e 75–100 m da pista; antes da foto, raio da câmera até 9 pontos da
//         pista (3×3): só fotografa a direção com os 9 livres e dentro do quadro.
// Critério (coordenador 25/11): (b) lum(lateral sombra)/lum(topo sol) ≥ lum(calçada sombra)/lum(calçada sol) da MESMA foto e
//   |R−B lateral| ≤ |R−B calçada sombra| + 8; (c) piso: |R−B piso − média R−B das calçadas a ≤ 30 m| ≤ 8. O log traz os números lado a lado.
// Log: tools/pedidos_2026-11-23/p02_pista_concreto/medidas/v3_<prefixo>.txt  Fotos: .../p02_pista_concreto/v3_<prefixo>_<cand>_<vista>.png
using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement; using System.Reflection; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p02_pista_concreto/medidas/";
  const string M = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/";
  const string R = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Materials/";
  static readonly Color NEU = new Color(0.877f, 0.896f, 0.926f), AZ = new Color(0.80f, 1.00f, 1.35f);
  static readonly string[] REELO = { "MAT_Pista_Piso", "MAT_Pista_ConcretoLiso", "MAT_Pista_ConcretoLateral" };
  static readonly float[] REELO_BASE = { 0.87f, 0.895f, 0.88f };
  static readonly Vector3 PRACA_C = new Vector3(665.5f, 0.15f, 95.25f); const float PX0 = 642f, PX1 = 689f, PZ0 = 73f, PZ1 = 117.5f;
  struct V { public string n, obj; public Vector3 p, alvo; public float hora, pitch, dist; public bool quadra; }
  static List<V> lista; static List<(float t, float s, float k, float fr, float fb)> cands; static int i, etapa, ic; static double t0, tE;
  static System.Text.StringBuilder log = new System.Text.StringBuilder(); static string pre, grupo; static Vector3 olharFixo; static bool usaFixo, precisaPos; static Dictionary<string, (Vector3 p, Vector3 o)> posDia = new Dictionary<string, (Vector3, Vector3)>();
  static readonly BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static readonly System.Globalization.CultureInfo IC = System.Globalization.CultureInfo.InvariantCulture;

  static void Candidato(int k) {
    var (t, s, kf, fr, fb) = cands[k]; var c = Color.Lerp(NEU, AZ, t); var f = new Color(c.r / NEU.r, c.g / NEU.g, c.b / NEU.b); if (fr > 0f) c.r *= fr; if (fb > 0f) c.b *= fb; /* V8: B × fb tira o amarelo; */ /* V7: tinta nos 3 canais (R × fr tira o rosado), depois do fator Reelo */
    void Por(Material m, Color x) { if (m == null) return; x.a = 1f; m.SetColor("_BaseColor", x); m.SetColor("_Color", x); m.SetFloat("_Smoothness", s); m.SetFloat("_Glossiness", s); }
    if (grupo.StartsWith("praca")) { Por(AssetDatabase.LoadAssetAtPath<Material>(M + "Concreto_skate.mat"), c); Por(AssetDatabase.LoadAssetAtPath<Material>(M + "Concreto_skate_obst.mat"), c); }
    // V8: os TAMPOS dos caixotes são Metal_cinza_pista (cantoneira) e saíam bege ao lado do piso: cor por canal para o mesmo matiz do piso
    if (grupo.StartsWith("praca") && fb > 0f) { var mt = AssetDatabase.LoadAssetAtPath<Material>(M + "Metal_cinza_pista.mat");
      if (mt != null) { var mc = new Color(0.526f * 0.94f, 0.582f * 1.07f, 0.80f, 1f);   /* V9: B 0,872 → 0,80 (piso B×1,08; na V8 o tampo saiu 4 mais azul que o piso) */ mt.SetColor("_BaseColor", mc); mt.SetColor("_Color", mc); log.AppendLine($"   Metal_cinza_pista (tampos): {mc}"); } }
    if (grupo == "laje") for (int q = 0; q < REELO.Length; q++) { float b = REELO_BASE[q]; Por(AssetDatabase.LoadAssetAtPath<Material>(R + REELO[q] + "_Laje.mat"), new Color(b * f.r, b * f.g, b * f.b)); }
    var pp = System.Type.GetType("PipaVerse.Mundo.PistaPreenchimento, Assembly-CSharp");
    var fq = pp?.GetField("KQuarter", BindingFlags.Public | BindingFlags.Static); if (fq != null) log.AppendLine($"   KQuarter = {fq.GetValue(null)}");
    if (kf >= 0f) { var fk = pp?.GetField("K", BindingFlags.Public | BindingFlags.Static); if (fk != null) fk.SetValue(null, kf); else log.AppendLine("   ATENÇÃO: PistaPreenchimento não instalado — K ignorado"); }
    log.AppendLine($"######## CANDIDATO {k}: t={t:F2} R×{fr:F2} B×{fb:F2} lisura={s:F2} K={kf:F2} ({grupo}) cor {c} fator {f}");
  }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    var a = ARG.Split(' '); pre = a[0]; grupo = a.Length > 1 ? a[1] : "praca";
    cands = new List<(float, float, float, float, float)>();
    if (a.Length > 2) foreach (var p in a[2].Split(',')) { if (p.Trim().Length == 0) continue;   /* V8: sem candidato o ARG termina em espaço e o float.Parse("") derrubava o Run (Runtime Error da Laje na V7) */ var q = p.Split(':'); cands.Add((float.Parse(q[0], IC), float.Parse(q[1], IC), q.Length > 2 ? float.Parse(q[2], IC) : -1f, q.Length > 3 ? float.Parse(q[3], IC) : -1f, q.Length > 4 ? float.Parse(q[4], IC) : -1f)); }
    if (cands.Count == 0) cands.Add((-1f, -1f, -1f, -1f, -1f));   // sem candidato: mede o que está gravado
    lista = new List<V>();
    if (grupo == "praca") {
      foreach (var h in new[] { 12f, 7f, 20f }) {
        string hh = h == 12f ? "12h" : h == 7f ? "0700" : "2000";
        lista.Add(new V { n = "funbox_perto_" + hh, obj = "Skate_funbox", hora = h, pitch = -0.30f, dist = 3.0f });
        lista.Add(new V { n = "caixote1_perto_" + hh, obj = "Skate_ledge_1", hora = h, pitch = -0.30f, dist = 3.0f });
        lista.Add(new V { n = "caixote2_perto_" + hh, obj = "Skate_ledge_2", hora = h, pitch = -0.30f, dist = 3.0f });
        lista.Add(new V { n = "quarter_perto_" + hh, obj = "Skate_quarter_sul", hora = h, pitch = -0.30f, dist = 3.5f });
        lista.Add(new V { n = "bowl_perto_" + hh, obj = "Skate_bowl", hora = h, pitch = -0.40f, dist = 3.0f });
        if (h != 20f) lista.Add(new V { n = "rua_norte_" + hh, p = new Vector3(655f, 1f, 116f), alvo = new Vector3(655f, 0f, 128f), hora = h, pitch = -0.25f, dist = 5f });
      }
    } else if (grupo == "pracaq") {   // V7: só o quarter (07h, 12h, 20h) e o caixote 1 ao meio-dia (confere o K mais baixo)
      foreach (var h in new[] { 12f, 7f }) { string hh = h == 12f ? "12h" : "0700";
        lista.Add(new V { n = "quarter_perto_" + hh, obj = "Skate_quarter_sul", hora = h, pitch = -0.30f, dist = 3.5f }); }
      foreach (var h in new[] { 12f, 7f }) { string hh = h == 12f ? "12h" : "0700";
        lista.Add(new V { n = "caixote1_perto_" + hh, obj = "Skate_ledge_1", hora = h, pitch = -0.30f, dist = 3.0f });
        lista.Add(new V { n = "funbox_perto_" + hh, obj = "Skate_funbox", hora = h, pitch = -0.30f, dist = 3.0f }); }
      foreach (var h in new[] { 12f, 7f }) { string hh = h == 12f ? "12h" : "0700";
        lista.Add(new V { n = "rua_norte_" + hh, p = new Vector3(655f, 1f, 116f), alvo = new Vector3(655f, 0f, 128f), hora = h, pitch = -0.25f, dist = 5f }); }
    } else if (grupo == "laje") { lista.Add(new V { n = "laje_perto_12h", hora = 12f, pitch = -0.30f, dist = 5f }); lista.Add(new V { n = "laje_perto_0700", hora = 7f, pitch = -0.30f, dist = 5f }); }
    else if (grupo == "vila") { lista.Add(new V { n = "vila_12h", p = new Vector3(60f, 1f, -92f), alvo = new Vector3(74f, 0f, -92f), hora = 12f, pitch = -0.30f, dist = 5f });
      lista.Add(new V { n = "vila_0700", p = new Vector3(60f, 1f, -92f), alvo = new Vector3(74f, 0f, -92f), hora = 7f, pitch = -0.30f, dist = 5f }); }
    else if (grupo == "centro") lista.Add(new V { n = "centro_sombra_12h", p = new Vector3(419f, 1f, 370f), hora = 12f, pitch = -0.32f, dist = 4f });
    else if (grupo == "longe") lista.Add(new V { n = "longe_alto_12h", hora = 12f });
    else if (grupo == "quadras") {   // pente fino: quadras e campos (foto a ~14 m, do sul, meio-dia)
      foreach (var q in new[] { "Quadra_piso_tabelas", "Quadra_basquete", "Campo_grama", "Gramado_campo", "Campinho_Pinturas", "Campinho_Interior" })
        lista.Add(new V { n = "quadra_" + q, obj = q, hora = 12f, pitch = -0.35f, dist = 6f, quadra = true });
    }
    else if (grupo == "juntas") {
      lista.Add(new V { n = "juntas_perto_3m", p = new Vector3(660f, 1f, 86f), alvo = new Vector3(660f, 0f, 96f), hora = 12f, pitch = -0.75f, dist = 2.2f });
      lista.Add(new V { n = "juntas_20m", p = new Vector3(665f, 1f, 70f), alvo = new Vector3(665f, 0f, 100f), hora = 12f, pitch = -0.38f, dist = 6f });
      lista.Add(new V { n = "juntas_funbox_perto", obj = "Skate_funbox", hora = 12f, pitch = -0.45f, dist = 2.0f });
    }
    posDia.Clear(); precisaPos = false; i = 0; etapa = 0; ic = 0; log.Clear(); log.AppendLine("P02_V3 medir " + ARG + " " + System.DateTime.Now);
    int nv0 = PipaVerse.Mundo.StreamingSetores.Nivel; PipaVerse.Mundo.StreamingSetores.Nivel = 0; int nd = 0;
    foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
      if (mb != null && mb.enabled && (mb.GetType().Name == "MultidaoCidade" || mb.GetType().Name == "MultidaoGenies" || mb.GetType().Name == "TrafegoCidade")) { mb.enabled = false; nd++; }
    log.AppendLine($"modo leve: streaming nível {nv0}->0, {nd} componentes de multidão/trânsito desligados | {PipaVerse.Mundo.OrcamentoVideo.Estado} | Minimo={PipaVerse.Mundo.OrcamentoVideo.Minimo}");
    if (PipaVerse.Mundo.OrcamentoVideo.Minimo) { Fim("INVALIDO: perfil mínimo ativo — medida de cor não feita"); return "perfil mínimo ativo: abortado"; }
    if (cands[0].t >= 0f) Candidato(0);
    Application.runInBackground = true; EditorApplication.isPaused = false;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "v3 iniciado " + ARG + " (" + lista.Count + " vistas × " + cands.Count + " candidatos)";
  }
  static Vector3 DirSol() { var s = RenderSettings.sun; return s != null ? -s.transform.forward : Vector3.up; }
  static Bounds? Caixa(string nome) {
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (mr.name == nome) return mr.bounds;
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == nome) {   // grupo: soma dos renderers filhos
      Bounds? b = null; foreach (var r in t.GetComponentsInChildren<Renderer>()) { if (b == null) b = r.bounds; else { var x = b.Value; x.Encapsulate(r.bounds); b = x; } } if (b != null) return b; }
    return null; }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (i >= lista.Count) { ic++; if (ic >= cands.Count) { Fim("ok"); return; } Candidato(ic); i = 0; etapa = 0; }
    var v = lista[i]; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) { Fim("sem Jogador"); return; }
    if (etapa == 0) {
      var sk = j.GetComponent<PipaVerse.Skate>(); if (sk != null && sk.Ativo) sk.Desmontar();
      PipaVerse.CicloDiaNoite.DefinirHora(v.hora);
      Vector3 pTel = v.p; usaFixo = false; var olhar = new Vector3(v.alvo.x - v.p.x, 0, v.alvo.z - v.p.z).normalized;
      if (v.obj != null) {   // peça: jogador do lado SEM sol (a face lateral à vista fica na sombra), olhando para a peça
        var b = Caixa(v.obj); var ds = DirSol(); var dsH = new Vector3(ds.x, 0, ds.z).normalized;
        if (!b.HasValue && !posDia.ContainsKey(v.obj)) {   // cidade em pedaços: a peça só existe depois que o setor carrega — vai perto, espera e recalcula
          pTel = grupo.StartsWith("praca") ? new Vector3(PRACA_C.x, 1f, PRACA_C.z - 30f) : pTel; precisaPos = true; log.AppendLine($"   {v.obj}: setor ainda não carregado — vou para {pTel} e recalculo");
        }
        else if (v.quadra) { if (b.HasValue) { var c = b.Value.center; pTel = new Vector3(c.x, 1f, c.z - b.Value.extents.z - 4f); olhar = Vector3.forward; } }
        else if (posDia.TryGetValue(v.obj, out var pd)) { pTel = pd.p; olhar = pd.o; }
        else if (b.HasValue) { var c = b.Value.center; float ext = Mathf.Abs(Vector3.Dot(b.Value.extents, new Vector3(Mathf.Abs(dsH.x), 0, Mathf.Abs(dsH.z))));
          pTel = new Vector3(c.x, 1f, c.z) - dsH * (ext + 1.6f); olhar = dsH; if (v.hora < 18f) posDia[v.obj] = (pTel, olhar); }
        log.AppendLine($"   {v.obj}: caixa {(b.HasValue ? b.Value.ToString() : "NÃO ACHADA")} sol {ds} → jogador {pTel}");
      }
      if (grupo == "laje") {   // calçada mais perto da pista da Laje (anel 8–30 m), jogador de lado a 10 m
        Vector3 c0 = new Vector3(-74f, 0f, 231f), mc = Vector3.zero; float md = 1e9f;
        for (float r = 8f; r <= 30f; r += 2f) for (int q = 0; q < 36; q++) { var pq = c0 + new Vector3(Mathf.Cos(q * 10f * Mathf.Deg2Rad), 0, Mathf.Sin(q * 10f * Mathf.Deg2Rad)) * r;
          if (Physics.Raycast(pq + Vector3.up * 40f, Vector3.down, out var hc, 80f, ~0, QueryTriggerInteraction.Ignore) && ((PipaVerse.Mundo.ColisorSetor.NomeMaterial(hc.collider) ?? "") + hc.collider.name).ToLowerInvariant().Contains("calcada") && r < md) { md = r; mc = hc.point; } }
        if (md < 1e8f) { var meio = (c0 + mc) * 0.5f; var lado = Vector3.Cross(Vector3.up, (mc - c0).normalized); pTel = meio + lado * 10f + Vector3.up; olhar = (new Vector3(meio.x, 0, meio.z) - new Vector3(pTel.x, 0, pTel.z)).normalized; }
        log.AppendLine($"   Laje: calçada mais perto a {md:F0} m; jogador {pTel}");
      }
      if (grupo == "longe") pTel = new Vector3(665f, 1f, 20f);
      olharFixo = olhar; j.Teleportar(pTel); j.facing = PipaVerse.Tri.YawDe(olhar); etapa = 1; tE = t;
    } else if (etapa == 1) {
      // V9 (guarda de memória da Laje): segue assim que o setor carregou — chão com colisor a ≤ 3 m sob o jogador e ≥ 6 s de espera
      // (sombras/texturas) — em vez de 40 s fixos no 1º; teto de 40 s se o chão não aparecer
      { bool chao = Physics.Raycast(j.transform.position + Vector3.up * 1.5f, Vector3.down, 4.5f, ~0, QueryTriggerInteraction.Ignore);
        double minimo = 6.0, teto = (i == 0 && ic == 0) ? 120.0 : 30.0;   /* 25/11 10:08: a pista pode levar > 60 s para carregar */
        if (!(t - tE >= teto || (chao && t - tE >= minimo))) { if (!usaFixo) Cam(olharFixo, v); Dlg(); return; }
        if (i == 0 && ic == 0) log.AppendLine($"   setor carregado em {t - tE:F1} s (chão sob o jogador={chao})"); }
      if (precisaPos) { precisaPos = false; var b2 = Caixa(v.obj); if (!b2.HasValue) { log.AppendLine($"== {v.n}: {v.obj} NÃO ACHADO depois de carregar — sem foto"); i++; etapa = 0; return; }
        var ds2 = DirSol(); var dH = new Vector3(ds2.x, 0, ds2.z).normalized; var c2 = b2.Value.center; Vector3 p2; Vector3 o2;
        if (v.quadra) { p2 = new Vector3(c2.x, 1f, c2.z - b2.Value.extents.z - 4f); o2 = Vector3.forward; }
        else { float e2 = Mathf.Abs(Vector3.Dot(b2.Value.extents, new Vector3(Mathf.Abs(dH.x), 0, Mathf.Abs(dH.z)))); p2 = new Vector3(c2.x, 1f, c2.z) - dH * (e2 + 1.6f); o2 = dH; if (v.hora < 18f) posDia[v.obj] = (p2, o2); }
        log.AppendLine($"   {v.obj}: caixa {b2.Value} → jogador {p2}"); olharFixo = o2; j.Teleportar(p2); j.facing = PipaVerse.Tri.YawDe(o2); tE = t; return; }
      if (grupo == "centro") EscolherSombra(j, v);
      if (grupo == "longe" && !EscolherLonge()) { log.AppendLine("== longe_alto: NENHUMA direção com a pista inteira livre — sem foto"); i++; etapa = 0; return; }
      etapa = 2; tE = t;
    } else if (etapa == 2) { if (!usaFixo) Cam(olharFixo, v); Dlg(); if (t - tE > 3.0) { EditorApplication.update -= Tick; Medir(v); } }
  }
  // centro: das 12 direções, a que tem mais raios em pista na sombra (cone da câmera simulado do olho do jogador)
  static void EscolherSombra(PipaVerse.Jogador j, V v) {
    var ds = DirSol(); var olho = j.transform.position + Vector3.up * 2.5f; int melhor = -1; Vector3 mo = olharFixo;
    for (int k = 0; k < 12; k++) { var f = Quaternion.Euler(0, k * 30f, 0) * Vector3.forward; int n = 0;
      for (int gx = -8; gx <= 8; gx++) for (int gy = 1; gy <= 8; gy++) { var d = Quaternion.AngleAxis(gx * 4f, Vector3.up) * Quaternion.AngleAxis(gy * 3f, Vector3.Cross(f, Vector3.up) * -1f) * f;
        if (Physics.Raycast(olho, d, out var h, 60f, ~0, QueryTriggerInteraction.Ignore) && Classe(h).StartsWith("pista") && (Vector3.Dot(h.normal, ds) <= 0.02f || Physics.Raycast(h.point + h.normal * 0.05f, ds, 400f, ~0, QueryTriggerInteraction.Ignore))) n++; }
      if (n > melhor) { melhor = n; mo = f; } }
    olharFixo = mo; j.facing = PipaVerse.Tri.YawDe(mo); log.AppendLine($"   centro: direção com mais pista na sombra {mo} ({melhor} raios de 136)");
  }
  // longe: câmera alta (retrato) olhando a pista; 9 pontos livres por raio e dentro do quadro
  static bool EscolherLonge() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = typeof(PipaVerse.Jogo).GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig; var cam = Camera.main; if (rig == null || cam == null) return false;
    var pts = new List<Vector3>(); for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) pts.Add(new Vector3(Mathf.Lerp(PX0 + 2f, PX1 - 2f, a / 2f), 0.2f, Mathf.Lerp(PZ0 + 2f, PZ1 - 2f, b / 2f)));
    float meioV = cam.fieldOfView * 0.5f, meioH = Mathf.Atan(Mathf.Tan(meioV * Mathf.Deg2Rad) * cam.aspect) * Mathf.Rad2Deg; int mvis = -1; (Vector3, Vector3, float) melhor = default;
    foreach (float h in new[] { 30f, 25f, 35f }) foreach (float d in new[] { 85f, 80f, 92f }) for (int k = 0; k < 16; k++) {
      var f = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward; var pc = new Vector3(PRACA_C.x, h, PRACA_C.z) + f * d; float d3 = Vector3.Distance(pc, PRACA_C); if (d3 < 75f || d3 > 100f) continue;
      var rot = Quaternion.LookRotation(-f, Vector3.up); int vis = 0;
      foreach (var q in pts) { var lp = Quaternion.Inverse(rot) * (q - pc); if (lp.z <= 0) continue;
        if (Mathf.Abs(Mathf.Atan2(lp.y, lp.z) * Mathf.Rad2Deg) > meioV - 2f || Mathf.Abs(Mathf.Atan2(lp.x, lp.z) * Mathf.Rad2Deg) > meioH - 2f) continue;
        float dq = Vector3.Distance(pc, q); if (Physics.Raycast(pc, (q - pc) / dq, dq - 2.5f, ~0, QueryTriggerInteraction.Ignore)) continue; vis++; }
      if (vis > mvis) { mvis = vis; melhor = (new Vector3(PRACA_C.x, h, PRACA_C.z), f, d); } if (vis == 9) goto achou; }
    achou:
    log.AppendLine($"   longe: melhor câmera alvo {melhor.Item1} direção {melhor.Item2} dist {melhor.Item3} → {mvis}/9 pontos da pista livres e no quadro");
    if (mvis < 9) return false;
    rig.retrato = melhor; usaFixo = true; return true;
  }
  static string Classe(RaycastHit h) {
    var c = h.collider; string n = c.name, mt = (PipaVerse.Mundo.ColisorSetor.NomeMaterial(c) ?? "");
    if (n.StartsWith("Skate_ledge")) return "pista_ledge"; if (n.StartsWith("Skate_funbox")) return "pista_funbox"; if (n.StartsWith("Skate_quarter")) return "pista_quarter"; if (n.StartsWith("Skate_bowl")) return "pista_bowl";
    if (n.StartsWith("Skate_") || mt.StartsWith("Concreto_skate") || mt.StartsWith("MAT_Pista")) return "pista";
    for (var t = c.transform; t != null; t = t.parent) if (t.name.StartsWith("PF_pista_skate") || t.name.Contains("PISTA_SkateReelo")) return "pista";
    var nl = n.ToLowerInvariant(); var ml = mt.ToLowerInvariant();
    if (nl.Contains("calcada") || ml.Contains("calcada") || nl.Contains("passeio") || ml.Contains("passeio")) return "calcada";
    if (Mathf.Abs(h.normal.y) < 0.3f && (nl.Contains("casa") || nl.Contains("vila_") || nl.Contains("predio") || nl.Contains("fachada") || nl.Contains("parede") || nl.Contains("muro"))) return "parede_casa";
    return "outro";
  }
  struct Ac { public Color soma; public int n; public float dist; }
  static string Matiz(Dictionary<string, Ac> acc, System.Func<string, bool> f) {
    Color s = Color.black; int n = 0; foreach (var kv in acc) if (f(kv.Key)) { s += kv.Value.soma; n += kv.Value.n; }
    if (n == 0) return "— (n=0)"; var c = s / n; int R = Mathf.RoundToInt(c.r * 255), G = Mathf.RoundToInt(c.g * 255), B = Mathf.RoundToInt(c.b * 255);
    return $"{R},{G},{B} R−G {R - G:+0;-0} G−B {G - B:+0;-0} (n={n})"; }
  static (int rb, float lum, int n, float d) Le(Dictionary<string, Ac> acc, System.Func<string, bool> f) {
    Color s = Color.black; int n = 0; float d = 0; foreach (var kv in acc) if (f(kv.Key)) { s += kv.Value.soma; n += kv.Value.n; d += kv.Value.dist; }
    if (n == 0) return (0, -1f, 0, 0); var c = s / n; int R = Mathf.RoundToInt(c.r * 255), G = Mathf.RoundToInt(c.g * 255), B = Mathf.RoundToInt(c.b * 255);
    return (R - B, 0.2126f * R + 0.7152f * G + 0.0722f * B, n, d / n); }
  static async void Medir(V v) {
    await System.Threading.Tasks.Task.Yield();
    var cam = Camera.main; var dirSol = DirSol();
    int NX = 96, NY = 48; var amostras = new List<(int x, int y, string k, float d)>();
    for (int gy = 0; gy < NY; gy++) for (int gx = 0; gx < NX; gx++) {
      float sx = (gx + 0.5f) / NX * cam.pixelWidth, sy = (gy + 0.5f) / NY * cam.pixelHeight;
      if (!Physics.Raycast(cam.ScreenPointToRay(new Vector3(sx, sy, 0)), out var h, 300f, ~0, QueryTriggerInteraction.Ignore)) continue;
      if (h.collider.GetComponentInParent<PipaVerse.Jogador>()) continue;
      string k = Classe(h); if (k == "outro") continue;
      bool sombra = Vector3.Dot(h.normal, dirSol) <= 0.02f || Physics.Raycast(h.point + h.normal * 0.05f, dirSol, 400f, ~0, QueryTriggerInteraction.Ignore);
      string ori = Mathf.Abs(h.normal.y) > 0.7f ? "horiz" : "vert";
      amostras.Add(((int)sx, (int)sy, $"{k}|{(sombra ? "sombra" : "sol")}|{ori}|{(h.distance <= 30f ? "perto" : "longe")}", h.distance));
    }
    var tex = ScreenCapture.CaptureScreenshotAsTexture();
    string cn = cands[ic].t >= 0f ? $"t{cands[ic].t:F2}s{cands[ic].s:F2}{(cands[ic].k >= 0f ? $"k{cands[ic].k:F2}" : "")}".Replace(',', '.') : "gravado";
    System.IO.File.WriteAllBytes($"{FOTOS}v3_{pre}_{cn}_{v.n}.png", tex.EncodeToPNG());
    float fx = tex.width / (float)cam.pixelWidth, fy = tex.height / (float)cam.pixelHeight;
    var acc = new Dictionary<string, Ac>();
    if (grupo == "longe") for (int a = 0; a < 5; a++) for (int b = 0; b < 5; b++) {   // a pista na cena Medio não tem colisor: pontos projetados
      var q = new Vector3(Mathf.Lerp(PX0 + 2f, PX1 - 2f, a / 4f), 0.2f, Mathf.Lerp(PZ0 + 2f, PZ1 - 2f, b / 4f)); var sp = cam.WorldToScreenPoint(q);
      if (sp.z <= 0 || sp.x < 2 || sp.y < 2 || sp.x > cam.pixelWidth - 3 || sp.y > cam.pixelHeight - 3) continue;
      bool tap = Physics.Raycast(cam.transform.position, (q - cam.transform.position).normalized, Vector3.Distance(cam.transform.position, q) - 2.5f, ~0, QueryTriggerInteraction.Ignore);
      string kk = tap ? "pista_proj_TAPADO" : "pista_proj|sol|horiz|longe"; var cc = tex.GetPixel((int)(sp.x * fx), (int)(sp.y * fy));
      var a0 = acc.TryGetValue(kk, out var qq) ? qq : new Ac(); a0.soma += cc; a0.n++; a0.dist += Vector3.Distance(cam.transform.position, q); acc[kk] = a0; }
    foreach (var (x, y, k, dd) in amostras) {
      Color s = Color.black; int n = 0;
      for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) { s += tex.GetPixel(Mathf.Clamp((int)(x * fx) + dx, 0, tex.width - 1), Mathf.Clamp((int)(y * fy) + dy, 0, tex.height - 1)); n++; }
      var a = acc.TryGetValue(k, out var q) ? q : new Ac(); a.soma += s / n; a.n++; a.dist += dd; acc[k] = a;
    }
    var cp = cam.transform.position; float dPista = grupo.StartsWith("praca") || grupo == "longe" || grupo == "juntas" ? Vector3.Distance(cp, new Vector3(Mathf.Clamp(cp.x, PX0, PX1), 0f, Mathf.Clamp(cp.z, PZ0, PZ1))) : -1f;
    log.AppendLine($"== {v.n} [{cn}] hora {PipaVerse.CicloDiaNoite.Hora:F2} câmera {cp} (altura {cp.y:F1} m) câmera→pista {dPista:F1} m");
    foreach (var kv in acc.OrderBy(k => k.Key)) {
      var c = kv.Value.soma / kv.Value.n; int R = Mathf.RoundToInt(c.r * 255), G = Mathf.RoundToInt(c.g * 255), B = Mathf.RoundToInt(c.b * 255);
      log.AppendLine($"   {kv.Key,-36} n={kv.Value.n,4}  sRGB {R},{G},{B}  R−B {R - B,4}  lum {0.2126f * R + 0.7152f * G + 0.0722f * B:F0}  dist {kv.Value.dist / kv.Value.n:F0} m");
    }
    // números do critério, lado a lado (observação, não veredito)
    string pk = v.obj == null ? "pista" : Classe0(v.obj);
    var topo = Le(acc, k => k.StartsWith(pk + "|sol|horiz")); var lat = Le(acc, k => k.StartsWith(pk + "|sombra|vert"));
    var cSol = Le(acc, k => k.StartsWith("calcada|sol|horiz")); var cSom = Le(acc, k => k.StartsWith("calcada|sombra|horiz"));
    var piso = Le(acc, k => k.StartsWith("pista|sol|horiz") || k.StartsWith("pista_proj|sol")); var cPerto = Le(acc, k => k.StartsWith("calcada|sol|horiz|perto"));
    string Fm(float x) => x < 0 ? "—" : x.ToString("F2");
    log.AppendLine($"   (b) {pk}: lateral sombra lum {lat.lum:F0} (n={lat.n}) ÷ topo sol {topo.lum:F0} (n={topo.n}) = {Fm(lat.lum > 0 && topo.lum > 0 ? lat.lum / topo.lum : -1)}  | calçada sombra {cSom.lum:F0} (n={cSom.n}) ÷ sol {cSol.lum:F0} (n={cSol.n}) = {Fm(cSom.lum > 0 && cSol.lum > 0 ? cSom.lum / cSol.lum : -1)}");
    var pisoSol = Le(acc, k => k.StartsWith("pista|sol|horiz"));
    log.AppendLine($"   (b') lateral sombra lum {lat.lum:F0} ÷ PISO ao sol lum {pisoSol.lum:F0} (n={pisoSol.n}) = {Fm(lat.lum > 0 && pisoSol.lum > 0 ? lat.lum / pisoSol.lum : -1)}  (concreto real: 0,45–0,60)");
    var parS = Le(acc, k => k.StartsWith("parede_casa|sombra|vert"));
    log.AppendLine($"       R−B lateral {lat.rb} (alvo 0…+14) | calçada sombra {cSom.rb} (n={cSom.n}) | parede de casa na sombra {parS.rb} (n={parS.n}, lum {parS.lum:F0})");
    log.AppendLine($"   (c) piso R−B {piso.rb} (n={piso.n}) × calçada ≤ 30 m R−B {cPerto.rb} (n={cPerto.n}, {cPerto.d:F0} m) → Δ {(cPerto.n > 0 && piso.n > 0 ? Mathf.Abs(piso.rb - cPerto.rb).ToString() : "—")}");
    log.AppendLine($"   matiz: piso sol {Matiz(acc, k => k.StartsWith("pista|sol|horiz|perto"))} | calçada sol ≤30 m {Matiz(acc, k => k.StartsWith("calcada|sol|horiz|perto"))}");
    log.AppendLine($"          topo ao sol {Matiz(acc, k => k.StartsWith(pk + "|sol|horiz|perto"))} × piso ao sol (acima)  [alvo |ΔR−G| ≤ 4, |ΔG−B| ≤ 4, lum ±8%]");
    log.AppendLine($"          rampa/topo do funbox ao sol {Matiz(acc, k => k.StartsWith("pista_funbox|sol|horiz|perto"))} × piso  [alvo Δ ≤ 4]");
    log.AppendLine($"          lateral sombra {Matiz(acc, k => k.StartsWith(pk + "|sombra|vert|perto"))} | calçada sombra {Matiz(acc, k => k.StartsWith("calcada|sombra|horiz"))}");
    Object.Destroy(tex);
    try { System.IO.File.WriteAllText(LOG + "v3_" + pre + ".parcial.txt", log.ToString()); } catch { }
    if (grupo == "longe") { var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = typeof(PipaVerse.Jogo).GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig; if (rig != null) rig.retrato = null; }
    i++; etapa = 0; t0 = EditorApplication.timeSinceStartup; EditorApplication.update += Tick;
  }
  static string Classe0(string obj) => obj.StartsWith("Skate_ledge") ? "pista_ledge" : obj.StartsWith("Skate_funbox") ? "pista_funbox" : obj.StartsWith("Skate_quarter") ? "pista_quarter" : obj.StartsWith("Skate_bowl") ? "pista_bowl" : "pista";
  static void Dlg() { var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return;
    var d = typeof(PipaVerse.Jogo).GetField("dialogo", BF)?.GetValue(jogo) as PipaVerse.Demo.Dialogo; if (d != null && d.Ativo) d.Cancelar(); }
  static void Cam(Vector3 olhar, V v) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = typeof(PipaVerse.Jogo).GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null) return;
    rig.retrato = null; rig.yaw = Mathf.Atan2(olhar.x, -olhar.z); rig.pitch = v.pitch; rig.distancia = v.dist; }
  static void Fim(string porque) {
    EditorApplication.update -= Tick;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo ? typeof(PipaVerse.Jogo).GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig : null; if (rig != null) rig.retrato = null;
    log.AppendLine("fim: " + porque); System.IO.File.WriteAllText(LOG + "v3_" + pre + ".txt", log.ToString());
  }
}
