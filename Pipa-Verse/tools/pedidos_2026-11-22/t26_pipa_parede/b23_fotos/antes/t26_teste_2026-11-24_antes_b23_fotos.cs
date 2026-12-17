// 22/11/2026 (T26, Eduardo: "Pipa caiu dentro da parede ... se ela bater na parede ela deve cair no chão"). Teste em Play (cidade
// por setores, save de teste): acha paredes de casas/prédios perto do jogador e joga pipas contra elas em vários ângulos:
//   C = cortada com rabiola de laços (pipa de sempre)   M = cortada pipa-modelo (cauda com física)   V = voando na linha (vira Caída)
//   ângulos: reto (0°), +45°, −45° (de lado) e descendo 35°.   Mais o caso da foto: a pipa DO JOGADOR cortada contra a parede.
// Mede em cada quadro (amostra) e no fim: penetração da malha (corpo, laços/fitas da cauda, linha) no cenário, em mm = raio do ponto
// de fora (centro da pipa / ponto anterior da corrente) até o vértice; se bate antes, profundidade = (vértice − ponto batido)·(−normal).
// Onde parou: altura acima do chão embaixo, normal da superfície, distância da parede. ARG = "nome" (antes | depois).
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/medidas/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t26_pipa_parede/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static void Set(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static int Mask => PipaVerse.Tri.MascaraCenario;

  class Parede { public Vector3 p, n; public string nome; public float alto, chao; }
  class Caso {
    public string id, tipo; public PipaVerse.Pipa k; public Parede w; public Vector3 ini, vel, mao; public float t, penCorpoMax, penCaudaMax, penLinhaMax, parado;
    public bool fim; public string res, quedaInfo = ""; public Vector3 pAnt; public float zProf; public Vector3 zP, zN;
  }
  static string nome; static System.Text.StringBuilder log = new System.Text.StringBuilder(), csv = new System.Text.StringBuilder();
  static List<Caso> casos = new List<Caso>(); static List<Parede> paredes = new List<Parede>();
  static PipaVerse.Jogo jogo; static PipaVerse.Jogador jog; static PipaVerse.Vento vento; static PipaVerse.Pipa minha; static PipaVerse.CameraRig rig;
  static int fase, fotoN, quadro; static double t0, tFase; static Caso fotoCaso; static Parede paredeFoto; static string modeloCauda;
  static void L(string s) { log.AppendLine(s); }
  static Vector3? camPos; static Vector3 camAlvo;
  static void AntesRender(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam) {
    if (!camPos.HasValue || cam != Camera.main) return;
    cam.transform.SetPositionAndRotation(camPos.Value, Quaternion.LookRotation(camAlvo - camPos.Value, Vector3.up));
  }
  static int olharId = -1;
  // foto como o jogador vê: o jogador a ~3 m da pipa (na frente da parede, ou de lado), câmera do jogo virada para a pipa
  static void Olhar(Vector3 alvo, Vector3 n, bool lado) {
    Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    var dlg = Get(jogo, "dialogo") as PipaVerse.Demo.Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar();
    int id = fotoIdx * 7 + (lado ? 1 : 0) + fase * 1000;
    var tang = Vector3.Cross(Vector3.up, n).normalized;
    var pe = alvo + (lado ? (tang * 2.6f + n * 1.2f) : n * 3.0f);
    if (id != olharId) {
      olharId = id;
      if (UnityEngine.AI.NavMesh.SamplePosition(pe, out var nh, 2.5f, UnityEngine.AI.NavMesh.AllAreas)) pe = nh.position; else pe.y = alvo.y;
      jog.Teleportar(pe);
    }
    var d = alvo - jog.transform.position; d.y = 0f;
    jog.facing = PipaVerse.Tri.YawDe(d.normalized);
    rig.yaw = Mathf.Atan2(d.x, -d.z); rig.pitch = -0.45f;
  }
  static float zoomProf; static Vector3 zoomP, zoomN;
  static string pior = "", ultimoHit = "", piorCorpo = "", piorLinha = "";
  static string V(Vector3 v) => string.Format(System.Globalization.CultureInfo.InvariantCulture, "({0:0.00},{1:0.00},{2:0.00})", v.x, v.y, v.z);

  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    nome = ARG.Split(' ')[0];
    System.IO.Directory.CreateDirectory(DIR); System.IO.Directory.CreateDirectory(FOTOS);
    log.Clear(); csv.Clear(); casos.Clear(); paredes.Clear(); fase = 0; fotoN = 0; quadro = 0;
    naoDesenhado = 0; folgasB19.Clear();   // 24/11 b19: só desta passada
    csv.AppendLine("id;tipo;parede;estado;t_s;altura_chao_m;normal_y;dist_parede_m;pen_corpo_max_queda_mm;pen_corpo_fim_mm;pen_cauda_fim_mm;pen_linha_fim_mm;pen_cauda_max_mm;pos;pen_visual_corpo_mm;pen_visual_cauda_mm;malhas_visuais");
    Application.runInBackground = true; EditorApplication.isPaused = false;
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    jog = Get(jogo, "jogador") as PipaVerse.Jogador; vento = Get(jogo, "vento") as PipaVerse.Vento; minha = Get(jogo, "pipa") as PipaVerse.Pipa; rig = Get(jogo, "rig") as PipaVerse.CameraRig;
    if (jog == null || vento == null || minha == null) return "sem jogador/vento/pipa";
    var ag = ARG.Split(' ');
    if (nome == "ir") {   // ir x z : leva o jogador (padrão: meio da Laje Nova, casas de tijolo de vários andares)
      var ci = System.Globalization.CultureInfo.InvariantCulture;
      var alvo = ag.Length >= 3 ? new Vector3(float.Parse(ag[1], ci), 0f, float.Parse(ag[2], ci)) : new Vector3(-10f, 0f, 323f);
      var hs = Physics.RaycastAll(alvo + Vector3.up * 120f, Vector3.down, 200f, Mask, QueryTriggerInteraction.Ignore).Where(h => h.normal.y > 0.8f).OrderBy(h => h.point.y).ToArray();
      if (UnityEngine.AI.NavMesh.SamplePosition(alvo, out var nh, 30f, UnityEngine.AI.NavMesh.AllAreas)) alvo = nh.position; else if (hs.Length > 0) alvo.y = hs[0].point.y;
      jog.Teleportar(alvo); return "jogador em " + V(alvo) + " (chão mais baixo " + (hs.Length > 0 ? hs[0].point.y.ToString("0.0") : "?") + ")";
    }
    if (nome == "tijolo") {   // lista paredes de tijolo (renderers com material de tijolo) carregadas perto do jogador
      var p0 = jog.transform.position; var sb = new System.Text.StringBuilder();
      foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m => m.sharedMaterial != null && m.sharedMaterial.name.ToLower().Contains("tijol")).OrderBy(m => (m.bounds.center - p0).sqrMagnitude).Take(15))
        sb.Append($"{mr.name} {V(mr.bounds.center)} tam {V(mr.bounds.size)} a {Vector3.Distance(mr.bounds.center, p0):0} m | ");
      return sb.ToString();
    }
    var mods = PipaVerse.PipasModelos.Todas; modeloCauda = null;
    foreach (var m in mods) if (m.cauda && !string.IsNullOrEmpty(m.modelo)) { modeloCauda = m.modelo; if (m.altura > 0f && m.nome != null && m.nome.ToLower().Contains("rabiola")) break; }
    L($"modelo com cauda para o caso M: {modeloCauda}");
    AcharParedes(jog.transform.position);
    if (paredes.Count == 0) return "sem parede perto";
    { string b20r = B20LerLote(); if (b20r != null) return b20r; }   // 24/11 b20: lote de casos e teto de memória
    var wdir = vento.DirecaoBase();
    L($"vento base {V(wdir)}; jogador em {V(jog.transform.position)}");
    for (int i = 0; i < paredes.Count; i++) {
      var w = paredes[i]; int nv = MontarVisual(w.p, 1.5f); float dv = -1f; string mats = "";
      foreach (var mc in vis) { if (mc.Raycast(new Ray(w.p + w.n * 2f, -w.n), out var hh, 4f) && (dv < 0f || hh.distance < dv)) dv = hh.distance; }
      LimparVisual();
      foreach (var mr in todosMr) if (mr != null && mr.enabled && mr.bounds.SqrDistance(w.p) < 0.25f && mr.sharedMaterial != null) { mats += mr.sharedMaterial.name + ","; if (mats.Length > 120) break; }
      L($"parede {i}: {w.nome} ponto {V(w.p)} normal {V(w.n)} altura testada {w.alto:0.0} m acima do chão; malha desenhada a {(dv < 0f ? "?" : ((2f - dv) * 100f).ToString("0.0") + " cm")} do colisor (+ = na frente) [{nv} malhas: {mats}]");
    }
    // casos: por parede, 3 tipos × 4 ângulos, espaçados 3,5 m ao longo da parede
    string[] tipos = modeloCauda != null ? new[] { "C", "M", "V" } : new[] { "C", "V" };
    float[] angs = { 0f, 45f, -45f, 999f };
    for (int wi = 0; wi < paredes.Count; wi++) {
      var w = paredes[wi]; var tang = Vector3.Cross(Vector3.up, w.n).normalized; int slot = 0;
      foreach (var tp in tipos) foreach (var a in angs) {
        float off = (slot - (tipos.Length * angs.Length - 1) * 0.5f) * 3.5f; slot++;
        var basep = w.p + tang * off; basep.y = w.chao + w.alto;   // altura testada (a do raio que achou a parede)
        Vector3 dir = a == 999f ? (Quaternion.AngleAxis(35f, tang) * -w.n) : Quaternion.Euler(0f, a, 0f) * -w.n;
        if (a == 999f && dir.y > 0f) dir = Quaternion.AngleAxis(-35f, tang) * -w.n;
        // a pipa sai 2,5 m na frente da parede, na direção contrária à do voo
        var ini = basep - dir * (2.5f / Mathf.Max(0.3f, Vector3.Dot(-dir, w.n))) * 1f; ini = basep + w.n * 2.5f - Vector3.ProjectOnPlane(dir, w.n) * 2.5f / Mathf.Max(0.3f, Vector3.Dot(-dir, w.n));
        if (Physics.Linecast(ini, basep + w.n * 0.3f, Mask, QueryTriggerInteraction.Ignore)) continue;   // algo no caminho
        var c = new Caso { id = $"w{wi}_{tp}{(a == 999f ? "desc" : a.ToString("0"))}", tipo = tp, w = w, ini = ini, vel = dir * (tp == "V" ? 7f : 5f) };
        c.mao = basep + w.n * 25f; c.mao.y = Chao(c.mao) + 1.2f;
        if (!B20NoLote(c.id, tp, wi)) { b20Fora++; continue; }   // 24/11 b20: fora do lote (a posição dos outros casos não muda)
        Criar(c); casos.Add(c);
      }
    }
    L($"{casos.Count} pipas de teste lançadas");
    L(b20Lote == null ? "b20 lote: sem tools/.t26_lote.txt — todos os casos, sem teto" : $"b20 lote: [{string.Join(" ", b20Lote)}] — {casos.Count} casos lançados ({string.Join(" ", casos.Select(x => x.id))}), {b20Fora} fora do lote; teto {(b20Teto > 0 ? b20Teto + " MB" : "nenhum")}; processo agora {B20MemMb()} MB");
    if (b20Lote != null && casos.Count == 0) return "b20 lote: nenhum caso do lote existe nestas paredes (" + string.Join(" ", b20Lote) + ") — teste NÃO iniciado";
    t0 = EditorApplication.timeSinceStartup; fase = 1;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= AntesRender; UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += AntesRender;
    return "teste iniciado: " + log.ToString().Replace("\n", " | ").Replace("\"", "'");
  }

  static float Chao(Vector3 p) => Physics.Raycast(new Vector3(p.x, p.y + 30f, p.z), Vector3.down, out var h, 80f, Mask, QueryTriggerInteraction.Ignore) ? h.point.y : p.y - 1.2f;

  static void AcharParedes(Vector3 p0) {
    var vistos = new HashSet<Collider>();
    var cand = new List<(Parede w, float d)>();
    var origens = new List<Vector3> { p0 };
    for (int k = 0; k < 8; k++) origens.Add(p0 + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * 14f);
    foreach (var oo in origens) {
      float g0 = Chao(oo); if (Mathf.Abs(g0 - p0.y) > 6f) continue;
      for (int k = 0; k < 24; k++) {
        var dir = Quaternion.Euler(0f, k * 15f, 0f) * Vector3.forward;
        foreach (float hy in new[] { 9f, 6f }) {
          var o = new Vector3(oo.x, g0 + hy, oo.z);
          if (Physics.CheckSphere(o, 0.3f, Mask, QueryTriggerInteraction.Ignore)) continue;
          if (!Physics.Raycast(o, dir, out var h, 35f, Mask, QueryTriggerInteraction.Ignore)) continue;
          if (Mathf.Abs(h.normal.y) > 0.15f || h.distance < 4f || vistos.Contains(h.collider)) continue;
          var n = new Vector3(h.normal.x, 0f, h.normal.z).normalized;
          float chao = Physics.Raycast(h.point + n * 1.2f, Vector3.down, out var hc, 60f, Mask, QueryTriggerInteraction.Ignore) ? hc.point.y : h.point.y - 60f;
          float altura = h.point.y - chao; if (altura < 2.5f) continue;
          // a parede continua até perto do chão (não é beiral solto)
          if (!Physics.Raycast(new Vector3(o.x, chao + 1.5f, o.z), dir, out var h2, 40f, Mask, QueryTriggerInteraction.Ignore) || Mathf.Abs(h2.distance - h.distance) > 1.5f) continue;
          // parede de verdade: larga (raios 1,5 m para cada lado batem no mesmo plano), não poste/cabo
          var lat = Vector3.Cross(Vector3.up, n);
          bool larga = true;
          foreach (float sl in new[] { -1.5f, 1.5f }) { if (!Physics.Raycast(o + lat * sl, dir, out var h3, 40f, Mask, QueryTriggerInteraction.Ignore) || Mathf.Abs(Vector3.Dot(h3.point - h.point, n)) > 0.3f || Vector3.Dot(h3.normal, h.normal) < 0.95f) { larga = false; break; } }
          if (!larga) continue;
          vistos.Add(h.collider);
          cand.Add((new Parede { p = h.point, n = n, nome = Caminho(h.collider.transform), alto = altura, chao = chao }, h.distance));
          break;
        }
      }
    }
    // até 4: prédios mais altos primeiro e de lugares diferentes
    foreach (var c in cand.OrderByDescending(c => Mathf.Min(c.w.alto, 9f)).ThenBy(c => c.d)) { if (paredes.Count >= 4) break; if (paredes.Any(o => Vector3.Distance(o.p, c.w.p) < 15f)) continue; paredes.Add(c.w); }
  }
  static string Caminho(Transform t) { string s = t.name; for (int i = 0; i < 2 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; } return s; }

  static void Criar(Caso c) {
    var k = new PipaVerse.Pipa(vento, c.tipo == "V" ? new Color(0.2f, 0.6f, 0.95f) : new Color(0.95f, 0.45f, 0.1f)) { owner = "teste_t26", canCutLines = false, canBeCut = false, colideObstaculos = false };
    if (c.tipo == "M" && modeloCauda != null) k.TrocarModeloRef(modeloCauda);
    k.Lancar(c.mao);
    k.position = c.ini; Set(k, "prev", c.ini); k.velocity = c.vel;
    k.lineLength = Vector3.Distance(c.ini, c.mao) + 3f;
    k.Update(0.0005f, c.mao, new PipaVerse.ControlesPipa());   // desenha a linha (pontos) antes de cortar
    k.position = c.ini; Set(k, "prev", c.ini); k.velocity = c.vel;
    if (c.tipo != "V") { k.Cortar(0.6f); k.velocity = c.vel; }
    c.k = k; c.pAnt = c.ini;
  }

  // ---------------------------------------------------------------- medida de penetração
  // usarVisual: mede contra a MALHA DESENHADA do cenário perto da pipa (colisores temporários feitos das malhas visíveis, só
  // durante a medida, consultados um a um com Collider.Raycast), não contra os colisores do jogo.
  static bool usarVisual; static readonly List<MeshCollider> vis = new List<MeshCollider>(); static MeshRenderer[] todosMr;
  static float Pen(Vector3 o, Vector3 v) {
    var d = v - o; float L = d.magnitude; if (L < 1e-4f) return 0f;
    RaycastHit h; bool ok = false;
    if (!usarVisual) ok = Physics.Raycast(o, d / L, out h, L, Mask, QueryTriggerInteraction.Ignore);
    else { h = default; float best = L; foreach (var mc in vis) { if (mc != null && mc.Raycast(new Ray(o, d / L), out var hh, best)) { best = hh.distance; h = hh; ok = true; } } }
    if (!ok) return 0f;
    float prof = Mathf.Max(0f, Vector3.Dot(v - h.point, -h.normal));
    // um ponto fora da caixa (AABB) do colisor batido não pode estar dentro dele (malha aberta, como a guia do meio-fio, enganava o raio de volta)
    if (h.collider != null) { var cb = h.collider.bounds; cb.Expand(0.002f); if (!cb.Contains(v)) return 0f; }
    if (prof <= 0f) return 0f;
    // de dentro mesmo? (passar de uma quina e pender do outro lado não é estar dentro) — o raio de volta, do vértice para o ponto
    // de fora, com faces de trás ligadas, tem que sair por uma face virada para fora (normal no sentido do raio); ou o vértice
    // está dentro de um colisor sólido (caixa/convexo)
    var volta = (o - v) / L; bool dentro = false; bool bf = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
    try {
      if (!usarVisual) {
        if (Physics.Raycast(v, volta, out var r, L, Mask, QueryTriggerInteraction.Ignore) && Vector3.Dot(r.normal, volta) > 0f) dentro = true;
        else if (Physics.CheckSphere(v, 0.002f, Mask, QueryTriggerInteraction.Ignore)) dentro = true;
      } else {
        float best = L; RaycastHit rb = default; bool achou = false;
        foreach (var mc in vis) if (mc != null && mc.Raycast(new Ray(v, volta), out var rr, best)) { best = rr.distance; rb = rr; achou = true; }
        dentro = achou && Vector3.Dot(rb.normal, volta) > 0f;
      }
    } finally { Physics.queriesHitBackfaces = bf; }
    if (dentro) { ultimoHit = $"{(h.collider != null ? Caminho(h.collider.transform) : "visual")} n={V(h.normal)} pt={V(h.point)}"; if (prof > zoomProf) { zoomProf = prof; zoomP = h.point; zoomN = h.normal; } }
    return dentro ? prof : 0f;
  }
  static int MontarVisual(Vector3 p, float raio) {
    LimparVisual();
    if (todosMr == null) todosMr = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
    int camPipa = PipaVerse.Tri.CamadaPipa;
    foreach (var mr in todosMr) {
      if (mr == null || !mr.enabled || !mr.gameObject.activeInHierarchy || mr.gameObject.layer == camPipa) continue;
      if (!NoLod0(mr)) continue; if (mr.forceRenderingOff) { naoDesenhado++; continue; }   // 24/11 b19: anel que o streaming apagou não aparece na tela   // 23/11: LOD1/LOD2 (de longe) estão ligados mas o LODGroup não os desenha de perto
      if (mr.bounds.SqrDistance(p) > raio * raio) continue;
      var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
      if (mf.sharedMesh.vertexCount > 300000) continue;
      var go = new GameObject("vis:" + Caminho(mr.transform)); go.hideFlags = HideFlags.DontSave;
      if (!mr.isPartOfStaticBatch) { go.transform.SetPositionAndRotation(mr.transform.position, mr.transform.rotation); go.transform.localScale = mr.transform.lossyScale; }
      var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; vis.Add(mc);
    }
    Physics.SyncTransforms();
    return vis.Count;
  }
  /// <summary>24/11 b19: renderizadores pulados por forceRenderingOff; folgas (m) por trecho da fita no pouso, de todos os casos M.</summary>
  static int naoDesenhado; static readonly List<float> folgasB19 = new List<float>();
  static readonly Dictionary<Renderer, bool> lod0 = new Dictionary<Renderer, bool>();
  static bool NoLod0(Renderer mr) {
    if (lod0.TryGetValue(mr, out var v)) return v;
    v = true; var lg = mr.GetComponentInParent<LODGroup>();
    if (lg != null) { var lods = lg.GetLODs(); for (int i = 1; i < lods.Length; i++) if (lods[i].renderers.Contains(mr)) { v = lods[0].renderers.Contains(mr); break; } }
    lod0[mr] = v; return v;
  }
  static void LimparVisual() { foreach (var mc in vis) if (mc != null) Object.DestroyImmediate(mc.gameObject); vis.Clear(); }
  static readonly List<Vector3> vs = new List<Vector3>();
  static float PenCorpo(PipaVerse.Pipa k, int passo) {
    var km = Get(k, "kiteMesh") as Transform; if (km == null || !km.gameObject.activeInHierarchy) return 0f;
    var o = k.position; float mx = 0f;
    if (!usarVisual) { var dentro0 = Physics.OverlapSphere(o, 0.005f, Mask, QueryTriggerInteraction.Ignore); if (dentro0.Length > 0) { mx = 0.999f; piorCorpo = "CENTRO da pipa dentro de " + Caminho(dentro0[0].transform); } }
    foreach (var mf in km.GetComponentsInChildren<MeshFilter>(false)) {
      var m = mf.sharedMesh; if (m == null || !m.isReadable) { if (m != null) { var b = m.bounds; for (int q = 0; q < 8; q++) { var pq = new Vector3((q & 1) == 0 ? b.min.x : b.max.x, (q & 2) == 0 ? b.min.y : b.max.y, (q & 4) == 0 ? b.min.z : b.max.z); mx = Mathf.Max(mx, Pen(o, mf.transform.TransformPoint(pq))); } } continue; }
      var r = mf.GetComponent<Renderer>(); if (r != null && !r.enabled) continue;
      if (mf.name.ToLower().Contains("lod1") || mf.name.ToLower().Contains("lod2")) continue;
      m.GetVertices(vs); var M = mf.transform.localToWorldMatrix;
      for (int i = 0; i < vs.Count; i += passo) { float pv = Pen(o, M.MultiplyPoint3x4(vs[i])); if (pv > mx) { mx = pv; piorCorpo = $"{mf.name} bateu {ultimoHit}"; } }
    }
    return mx;
  }
  static float PenCauda(PipaVerse.Pipa k) {
    float mx = 0f;
    // rabiola de laços: corrente de pontos verificada a partir da pipa; cada laço medido do ponto dele
    var rab = Get(k, "rabiola");
    if (rab != null && k.tail) {
      var pts = Get(rab, "points") as Vector3[]; int n = (int)Get(rab, "n"); var bows = Get(rab, "bows") as Transform[];
      var lr = Get(rab, "obj") as LineRenderer;
      if (pts != null && lr != null && lr.gameObject.activeInHierarchy) {
        var fora = k.position;
        for (int i = 0; i < n; i++) {
          float p = Pen(fora, pts[i]); if (p > mx) { mx = p; pior = $"rabiola ponto {i} bateu {ultimoHit}"; }
          var origem = fora; if (p <= 0f) fora = pts[i];
          if (i >= 1 && bows[i - 1] != null && bows[i - 1].gameObject.activeInHierarchy) {
            var mf = bows[i - 1].GetComponent<MeshFilter>(); var m = mf != null ? mf.sharedMesh : null;
            if (m != null && m.isReadable) { m.GetVertices(vs); var M = bows[i - 1].localToWorldMatrix; for (int j = 0; j < vs.Count; j += 2) { float pl = Pen(fora, M.MultiplyPoint3x4(vs[j])); if (pl > mx) { mx = pl; pior = $"rabiola laço {i} (ponto {V(pts[i])}) bateu {ultimoHit}"; } } }
          }
        }
      }
    }
    // cauda do modelo: ossos em corrente + malha assada, cada vértice medido do osso mais perto
    var km = Get(k, "kiteMesh") as Transform;
    var cf = km != null ? km.GetComponentInChildren<PipaVerse.CaudaFisica>(false) : null;
    if (cf != null) {
      cf.Avancar(0.0001f, true);   // 23/11: a cauda fora da tela fica com os ossos parados (só o LOD desenhado se mexe): aplica a pose atual em todos antes de medir
      foreach (var smr in km.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
        if (!smr.isVisible && !smr.enabled) continue;
        var bones = smr.bones; if (bones == null || bones.Length == 0) continue;
        var bp = new Vector3[bones.Length]; var ok = new bool[bones.Length];
        var ordem = Enumerable.Range(0, bones.Length).Where(b => bones[b] != null && System.Text.RegularExpressions.Regex.IsMatch(bones[b].name, @"^c\d\d_\d\d$")).OrderBy(b => bones[b].name).ToList();
        for (int b = 0; b < bones.Length; b++) { bp[b] = bones[b] != null ? bones[b].position : k.position; ok[b] = !ordem.Contains(b); }
        for (int oi = 0; oi < ordem.Count; oi++) {
          int b = ordem[oi]; string nm = bones[b].name;
          int ant = oi > 0 && bones[ordem[oi - 1]].name.Substring(0, 3) == nm.Substring(0, 3) ? ordem[oi - 1] : -1;
          Vector3 de = ant >= 0 && ok[ant] ? bp[ant] : k.position;
          if (ant < 0) { float bd0 = 1e9f; foreach (int o2 in ordem) if (ok[o2] && o2 != b && bones[o2].name.Substring(0, 3) != nm.Substring(0, 3)) { float dd = (bp[o2] - bp[b]).sqrMagnitude; if (dd < bd0) { bd0 = dd; de = bp[o2]; } } }
          float p = Pen(de, bp[b]); ok[b] = p <= 0f; if (p > mx) { mx = p; pior = $"osso {nm} {V(bp[b])} bateu {ultimoHit}"; }
        }
        BoneWeight[] pesos = null; try { if (smr.sharedMesh != null && smr.sharedMesh.isReadable) pesos = smr.sharedMesh.boneWeights; } catch { }
        var mesh = new Mesh(); smr.BakeMesh(mesh, false); mesh.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);   // 23/11: BakeMesh(false) já vem sem escala (localToWorld dobrava a escala 2,138: vértice a 5 m do osso)
        for (int i = 0; i < vs.Count; i += 2) {
          var v = M.MultiplyPoint3x4(vs[i]); int best = -1;
          if (pesos != null && i < pesos.Length && ok[pesos[i].boneIndex0]) best = pesos[i].boneIndex0;
          else { float bd = 1e9f; for (int b = 0; b < bp.Length; b++) { if (!ok[b]) continue; float dd = (bp[b] - v).sqrMagnitude; if (dd < bd) { bd = dd; best = b; } } }
          float pv = Pen(best >= 0 ? bp[best] : k.position, v);
          if (pv > mx) { mx = pv; pior = $"{smr.name} vértice {V(v)} a {(best >= 0 ? Vector3.Distance(bp[best], v) : -1f):0.00} m do osso {(best >= 0 ? bones[best].name : "-")} (pesos {(pesos != null ? "sim" : "não")}) bateu {ultimoHit} pipa={V(k.position)}"; }
        }
        Object.Destroy(mesh);
      }
    }
    return mx;
  }
  static float PenLinha(PipaVerse.Pipa k, Vector3 mao) {
    var lr = k.Linha; if (lr == null || !lr.enabled || !lr.gameObject.activeInHierarchy) return 0f;
    int n = lr.positionCount; float mx = 0f; var fora = k.state == PipaVerse.EstadoPipa.Cortada ? k.position : mao;
    for (int i = 0; i < n; i++) { int j = i; var p = lr.GetPosition(j); float pe = Pen(fora, p); if (pe > mx) { mx = pe; string col = Physics.Raycast(new Vector3(p.x, p.y + 1f, p.z), Vector3.down, out var hcol, 6f, Mask, QueryTriggerInteraction.Ignore) ? $"{Caminho(hcol.collider.transform)} y={hcol.point.y:0.00} n={V(hcol.normal)}" : "nada"; var pa = i > 0 ? lr.GetPosition(i - 1) : p; piorLinha = $"ponto {i}/{n} {V(p)} (anterior {V(pa)}) bateu {ultimoHit}; raio de chão do ponto (de 1 m acima) acerta: {col}"; } if (pe <= 0f) fora = p; }
    return mx;
  }
  static bool Apoiada(PipaVerse.Pipa k) { var a = Get(k, "apoiada"); return a is bool b && b; }

  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    if (B20Teto()) return;   // 24/11 b20: acima do teto de memória -> grava o que mediu e sai do Play
    double t = EditorApplication.timeSinceStartup - t0; quadro++;
    float dt = Mathf.Clamp(Time.deltaTime, 0.001f, 0.05f);
    if (fase == 1) {
      bool todos = true;
      foreach (var c in casos) {
        if (c.fim) continue;
        c.k.Update(dt, c.mao, new PipaVerse.ControlesPipa()); c.t += dt;
        if ((quadro % 3) == 0) { float pq = PenCorpo(c.k, 4); if (pq > c.penCorpoMax) { c.penCorpoMax = pq; c.quedaInfo = $"t={c.t:0.00}s {c.k.state} y={c.k.position.y - Chao(c.k.position):0.00} vel={V(c.k.velocity)} paredeDist={Vector3.Dot(c.k.position - c.w.p, c.w.n):0.00}"; } }
        float mv = Vector3.Distance(c.k.position, c.pAnt); c.pAnt = c.k.position;
        c.parado = mv < 0.002f ? c.parado + dt : 0f;
        var st = c.k.state;
        bool repouso = st == PipaVerse.EstadoPipa.Perdida || (st == PipaVerse.EstadoPipa.Caida && (Apoiada(c.k) || c.parado > 1.5f));
        if ((repouso && c.parado > 1.0f) || c.t > 25f || st == PipaVerse.EstadoPipa.Guardada) { c.fim = true; Medir(c); }
        else todos = false;
      }
      if (todos) { fase = 2; tFase = t; L($"{t:0.0}s todas paradas"); }
    }
    if (fase == 2) {
      // fotos: 1 de cada tipo na parede mais alta + a pior penetração
      var fotos = new List<Caso>();
      foreach (var tp in new[] { "C", "M", "V" }) { var c = casos.Where(x => x.tipo == tp).OrderByDescending(x => x.w.alto).ThenBy(x => x.id.EndsWith("desc") ? 0 : 1).FirstOrDefault(); if (c != null) fotos.Add(c); }
      var pior = casos.OrderByDescending(x => Mathf.Max(x.penCorpoMax, Mathf.Max(x.penCaudaMax, x.penLinhaMax))).FirstOrDefault(); if (pior != null && !fotos.Contains(pior)) fotos.Add(pior);
      filaFotos = fotos; fase = 3; fotoIdx = 0; tFase = t;
      zooms = casos.Where(x => x.zProf > 0.001f).OrderByDescending(x => x.zProf).Take(8).ToList(); zoomIdx = 0;
    }
    if (fase == 3) {
      if (fotoIdx >= filaFotos.Count * 2 && zoomIdx < zooms.Count) {
        var z = zooms[zoomIdx]; var nz = z.zN.sqrMagnitude > 0.5f ? z.zN : Vector3.up;
        var cp0 = z.zP + nz * 1.6f + Vector3.up * 0.9f + Vector3.Cross(Vector3.up, nz).normalized * 0.4f; var o0 = z.zP + nz * 0.03f;
        if (Physics.Linecast(o0, cp0, out var hcam, Mask, QueryTriggerInteraction.Ignore)) cp0 = o0 + (cp0 - o0).normalized * Mathf.Max(0.25f, hcam.distance - 0.15f);
        camPos = cp0; camAlvo = z.zP;
        if (t > tFase + 1.2) { string f = $"t26_{nome}_zoom_{z.id}.png"; ScreenCapture.CaptureScreenshot(FOTOS + f); L($"  foto {f} (de perto do pior ponto, {z.zProf * 1000f:0} mm, {V(z.zP)})"); zoomIdx++; tFase = t + 0.3; }
      }
      else if (fotoIdx >= filaFotos.Count * 2) { camPos = null; fase = 4; tFase = t; IniciarMinha(); }
      else {
        var c = filaFotos[fotoIdx / 2]; bool lado = (fotoIdx & 1) == 1;
        var tang = Vector3.Cross(Vector3.up, c.w.n).normalized;
        var fr = lado ? (c.w.n * 0.35f + tang * 0.94f) : (c.w.n * 0.94f + tang * 0.35f);
        Olhar(c.k.position, c.w.n, lado);
        if (t > tFase + 1.5) { string f = $"t26_{nome}_{c.id}_{(lado ? "lado" : "frente")}.png"; ScreenCapture.CaptureScreenshot(FOTOS + f); L($"  foto {f}"); ListarPerto(); fotoIdx++; tFase = t + 0.3; }
      }
    }
    if (fase == 4 || fase == 5 || fase == 6) TickMinha(t, dt);
    if (fase == 9) Fim("ok");
  }
  static List<Caso> filaFotos = new List<Caso>(); static int fotoIdx; static List<Caso> zooms = new List<Caso>(); static int zoomIdx;
  // o que aparece na foto: toda pipa a menos de 25 m da câmera (de teste ou de NPC), estado, altura acima do chão, |frente.y|
  static void ListarPerto() {
    var cam = Camera.main; if (cam == null) return;
    var sb = new System.Text.StringBuilder("    pipas perto da câmera: ");
    foreach (var km in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
      if (km.parent == null || km.parent.name != "Pipa" || km.name == "Linha" || km.GetComponentInChildren<Renderer>() == null) continue;
      if ((km.position - cam.transform.position).sqrMagnitude > 625f || !km.gameObject.activeInHierarchy) continue;
      var dono = casos.FirstOrDefault(x => x.k != null && Get(x.k, "kiteMesh") as Transform == km);
      sb.Append($"[{km.name} {(dono != null ? dono.id + " " + dono.k.state : "NPC/outra")} y-chão={km.position.y - Chao(km.position):0.00} |frente.y|={Mathf.Abs(km.forward.y):0.00}] ");
    }
    L(sb.ToString());
  }

  // ---------------------------------------------------------------- caso da foto: a pipa DO JOGADOR cortada contra a parede
  static Caso cm; static bool minhaTail;
  static void IniciarMinha() {
    var w = paredes.OrderByDescending(x => x.alto).First(); paredeFoto = w;
    foreach (var c in casos) { c.k.Destruir(); }
    var pe = w.p + w.n * 9f; pe.y = Chao(pe);
    jog.Teleportar(pe); jog.facing = PipaVerse.Tri.YawDe(-w.n);
    rig.yaw = Mathf.Atan2(-w.n.x, w.n.z);
    if (!minha.InWorld) { minha.Lancar(jog.PosicaoMao()); Set(jogo, "empinando", true); }
    var alvo = w.p; alvo.y = w.chao + w.alto;
    var ini = alvo + w.n * 2.5f;
    minha.position = ini; Set(minha, "prev", ini); minha.velocity = -w.n * 5f;
    minha.Cortar(0.5f); minha.velocity = -w.n * 5f + Vector3.down * 0.5f;
    cm = new Caso { id = "jogador", tipo = minha.EhModeloRef ? "M" : "C", w = w, ini = ini, k = minha, mao = jog.PosicaoMao() };
    L($"caso do jogador: pipa {(minha.EhModeloRef ? "modelo" : "laços")} lançada contra {w.nome} a {alvo.y - Chao(alvo):0.0} m do chão; jogador em {V(pe)}");
  }
  static void TickMinha(double t, float dt) {
    if (fase == 4) {
      cm.t += dt; if (cm.t > 0.2f) cm.penCorpoMax = Mathf.Max(cm.penCorpoMax, PenCorpo(minha, 4));
      if (minha.state == PipaVerse.EstadoPipa.Perdida || cm.t > 25f || minha.state == PipaVerse.EstadoPipa.Guardada) { fase = 5; tFase = t; }
    } else if (fase == 5 && t > tFase + 1.5) {
      Medir(cm);
      { var dlg = Get(jogo, "dialogo") as PipaVerse.Demo.Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar(); }
      ScreenCapture.CaptureScreenshot(FOTOS + $"t26_{nome}_jogador_jogo.png"); L($"  foto t26_{nome}_jogador_jogo.png (câmera do jogo, aviso na tela)");
      fase = 6; tFase = t; fotoIdx = 0;
    } else if (fase == 6) {
      var tang = Vector3.Cross(Vector3.up, paredeFoto.n).normalized;
      bool lado = fotoIdx == 1;
      Olhar(minha.position, paredeFoto.n, lado);
      if (t > tFase + 1.5) { string f = $"t26_{nome}_jogador_{(lado ? "lado" : "frente")}.png"; ScreenCapture.CaptureScreenshot(FOTOS + f); L($"  foto {f}"); fotoIdx++; tFase = t + 0.3; if (fotoIdx >= 2) { camPos = null; if (minha.state == PipaVerse.EstadoPipa.Perdida) minha.Pegar(); Set(jogo, "empinando", false); fase = 9; } }
    }
  }

  static void Medir(Caso c) {
    var k = c.k; var p = k.position;
    pior = ""; piorCorpo = ""; piorLinha = ""; zoomProf = 0f;
    try { B33Antes(c); } catch (System.Exception e33) { L($"    {c.id} b33 ERRO antes da medida: {e33.GetType().Name} {e33.Message}"); }   // 25/11/2026 (T26 b33)
    float pc = PenCorpo(k, 1), pca = PenCauda(k), pl = PenLinha(k, c.mao);
    var kmD = Get(k, "kiteMesh") as Transform; float deit = kmD != null ? Mathf.Abs(kmD.forward.y) : -1f;
    L($"    {c.id}: deitada |frente.y|={deit:0.00} apoiada={Apoiada(k)} encaixada={Get(k, "encaixada")}{(pc > 0.001f ? " corpo: " + piorCorpo : "")}{(pl > 0.001f ? " linha: " + piorLinha : "")}");
    string piorCaudaCol = pior;
    int nvis = MontarVisual(p, 7f); usarVisual = true; piorCorpo = ""; pior = ""; float vc = PenCorpo(k, 1); string pcVis = piorCorpo; float vca = PenCauda(k); usarVisual = false; LimparVisual();
    if (vc > 0.001f) L($"    {c.id}: corpo na MALHA DESENHADA {vc * 1000f:0} mm: {pcVis}");
    if (vca > 0.001f) L($"    {c.id}: cauda na MALHA DESENHADA {vca * 1000f:0} mm: {pior}");
    pior = piorCaudaCol;
    try { B33Depois(c, pca, vca); } catch (System.Exception e33) { L($"    {c.id} b33 ERRO na medida: {e33.GetType().Name} {e33.Message}"); }   // 25/11/2026 (T26 b33)
    c.penCaudaMax = pca; c.penLinhaMax = pl; c.zProf = zoomProf; c.zP = zoomP; c.zN = zoomN;
    if (pca > 0.01f) L($"    pior da cauda {c.id}: {pior}");
    if (c.penCorpoMax > 0.01f) L($"    queda {c.id}: máx {c.penCorpoMax * 1000f:0} mm em {c.quedaInfo}");
    float chao = Physics.Raycast(p + Vector3.up * 0.05f, Vector3.down, out var h, 60f, Mask, QueryTriggerInteraction.Ignore) ? p.y - h.point.y : -1f;
    float ny = h.collider != null ? h.normal.y : 0f;
    float dw = Vector3.Dot(p - c.w.p, c.w.n);
    c.res = string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0};{1};{2};{3};{4:0.0};{5:0.00};{6:0.00};{7:0.00};{8:0};{9:0};{10:0};{11:0};{12:0};{13};{14:0};{15:0};{16}",
      c.id, c.tipo, c.w.nome, k.state, c.t, chao, ny, dw, c.penCorpoMax * 1000f, pc * 1000f, pca * 1000f, pl * 1000f, pca * 1000f, V(p), vc * 1000f, vca * 1000f, nvis);
    csv.AppendLine(c.res);
    L($"  {c.id}: {k.state} em {c.t:0.0}s, {chao:0.00} m acima do chão (normal y {ny:0.00}), {dw:0.00} m da parede; penetração corpo queda {c.penCorpoMax * 1000f:0} mm, fim corpo {pc * 1000f:0} / cauda {pca * 1000f:0} / linha {pl * 1000f:0} mm; contra a malha desenhada ({nvis} malhas): corpo {vc * 1000f:0} / cauda {vca * 1000f:0} mm");
  }

  // ------------------------------------------------------------------ 25/11/2026 (T26 b33): prova do POUSO GEOMÉTRICO da fita
  // Por caso: a regra agiu sozinha (dormindo na hora da medida) ou precisou de passos extras; trechos pousados pela regra; e a
  // medida INDEPENDENTE do jogo (malha assada, osso de maior peso): folga de cada trecho com chão embaixo, trecho DENTRO não
  // conta como assentado, comprimento dos trechos, custo por quadro solta/pousando/dormindo.
  static int casos33, dorm33, extra33, naoDorm33, pous33, trechos33, semChao33, corr33, emp33, conf33, acord33, semPele33, apoio33, ok33, dentro33;
  static float penCol33, penMalha33, piorComp33, piorFolga33; static readonly long[] tk33 = new long[3]; static readonly int[] q33 = new int[3];
  static readonly Dictionary<PipaVerse.CaudaFisica, long[]> visto33 = new Dictionary<PipaVerse.CaudaFisica, long[]>();
  static PipaVerse.CaudaFisica Cf33(Caso c) { var km = Get(c.k, "kiteMesh") as Transform; return km != null ? km.GetComponentInChildren<PipaVerse.CaudaFisica>(false) : null; }
  static void B33Antes(Caso c) {
    var cf = Cf33(c); if (cf == null || !cf.TemCauda) return;
    bool ja = cf.b33Dormindo; int fase = cf.b33Fase, passos = 0;
    while (!cf.b33Dormindo && passos < 900) { cf.Avancar(1f / 60f, true); passos++; }
    if (ja) dorm33++; else extra33 += passos; if (!cf.b33Dormindo) naoDorm33++;
    L($"    {c.id} b33 na hora da medida: dormindo: {(ja ? "sim" : "não")} (fase {fase}: 0 solta, 1 pousando, 2 dormindo){(ja ? "" : $"; passos extras de 1/60 s até dormir: {passos}{(cf.b33Dormindo ? "" : " — NÃO DORMIU")}")}; pouso começou no quadro {cf.b33QuadroComecou} aos {cf.b33TempoComecou:0.00} s de pipa caída por \"{cf.b33Gatilho}\", dormiu no quadro {cf.b33QuadroDormiu}; acordou {cf.b33Acordou} vez(es){(cf.b33Acordou > 0 ? " (última: " + cf.b33Motivo + ")" : "")}{(cf.b33SemPele ? "; MALHA SEM PESOS LEGÍVEIS: a regra não age" : "")}");
  }
  static void B33Depois(Caso c, float pca, float vca) {
    var cf = Cf33(c); if (cf == null || !cf.TemCauda) return;
    var km = Get(c.k, "kiteMesh") as Transform; var comp = cf.ComprimentosB33(); casos33++;
    int nA = 0, nOk = 0, nDentro = 0, nSem = 0; float piorF = 0f, piorC = 0f; var sb = new System.Text.StringBuilder(); var feito = new HashSet<string>();
    foreach (var smr in km.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!smr.isVisible && !smr.enabled) continue;
      var bones = smr.bones; var sm = smr.sharedMesh; if (bones == null || bones.Length == 0 || sm == null) continue;
      BoneWeight[] bw = null; try { if (sm.isReadable) bw = sm.boneWeights; } catch { }
      if (bw == null) { semPele33++; continue; }
      var mesh = new Mesh(); smr.BakeMesh(mesh, false); mesh.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
      var porOsso = new Dictionary<int, List<Vector3>>(); var porNome = new Dictionary<string, Transform>();
      if (bw.Length == vs.Count)
        for (int i = 0; i < vs.Count; i++) {
          int b = bw[i].boneIndex0; if (b < 0 || b >= bones.Length || bones[b] == null) continue;
          if (!porOsso.TryGetValue(b, out var l)) porOsso[b] = l = new List<Vector3>();
          l.Add(M.MultiplyPoint3x4(vs[i]));
        }
      Object.Destroy(mesh);
      for (int b = 0; b < bones.Length; b++) if (bones[b] != null) porNome[bones[b].name] = bones[b];
      foreach (int b in Enumerable.Range(0, bones.Length).Where(x => bones[x] != null && System.Text.RegularExpressions.Regex.IsMatch(bones[x].name, @"^c\d\d_\d\d$")).OrderBy(x => bones[x].name)) {
        var t = bones[b]; string nm = t.name; if (nm.EndsWith("_00") || !porOsso.ContainsKey(b) || !feito.Add(nm)) continue;   // a raiz é da pipa; cada osso uma vez (os LODs repetem os nomes)
        string ant = nm.Substring(0, 4) + (int.Parse(nm.Substring(4, 2)) - 1).ToString("00");
        if (comp.TryGetValue(nm, out float L0) && L0 > 1e-6f && porNome.TryGetValue(ant, out var ta)) piorC = Mathf.Max(piorC, Mathf.Abs(Vector3.Distance(t.position, ta.position) - L0) / L0);
        if (!Physics.Raycast(t.position + Vector3.up * 0.05f, Vector3.down, out var h, 0.35f, Mask, QueryTriggerInteraction.Ignore) || h.normal.y <= 0.5f) { nSem++; continue; }
        float folga = float.MaxValue; var n = h.normal;
        foreach (var v in porOsso[b]) if (Physics.Raycast(v + n * 0.10f, -n, out var hv, 0.40f, Mask, QueryTriggerInteraction.Ignore)) folga = Mathf.Min(folga, hv.distance - 0.10f);
        if (folga == float.MaxValue) folga = 0.30f;   // nenhum vértice com superfície embaixo: conta como alto
        nA++; bool dentro = folga < -0.001f; if (dentro) nDentro++; else if (folga <= 0.008f) nOk++;
        piorF = Mathf.Max(piorF, folga); sb.Append(' ').Append((folga * 1000f).ToString("0"));
      }
    }
    apoio33 += nA; ok33 += nOk; dentro33 += nDentro; piorFolga33 = Mathf.Max(piorFolga33, piorF); piorComp33 = Mathf.Max(piorComp33, piorC);
    penCol33 = Mathf.Max(penCol33, pca); penMalha33 = Mathf.Max(penMalha33, vca);
    pous33 += cf.b33Pousados; trechos33 += cf.b33Trechos; semChao33 += cf.b33SemChao; corr33 += cf.b33Corredor; emp33 += cf.b33Empurrados; conf33 += cf.b33Conflito; acord33 += cf.b33Acordou;
    if (!visto33.TryGetValue(cf, out var antes)) visto33[cf] = antes = new long[6];
    double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency; var custo = new System.Text.StringBuilder();
    for (int f = 0; f < 3; f++) {
      long dt_ = cf.b33Ticks[f] - antes[f]; int dq = cf.b33Quadros[f] - (int)antes[3 + f]; tk33[f] += dt_; q33[f] += dq; antes[f] = cf.b33Ticks[f]; antes[3 + f] = cf.b33Quadros[f];
      custo.Append(f == 0 ? "solta " : f == 1 ? "; pousando " : "; dormindo ").Append(dq > 0 ? (dt_ * ms / dq).ToString("0.000") : "-").Append(" ms em ").Append(dq).Append(" quadros");
    }
    L($"    {c.id} b33 pouso: trechos pousados pela regra nova: {cf.b33Pousados} de {cf.b33Trechos}; sem chão a <= 0,3 m (só conferidos): {cf.b33SemChao}; sem lugar (ficaram como o resolvedor deixou): {cf.b33Corredor}; empurrados para fora pela conferência: {cf.b33Empurrados}; AINDA dentro pela conferência: {cf.b33Conflito}; consultas de física do pouso: {cf.b33Consultas}; dormindo: {(cf.b33Dormindo ? "sim" : "não")}, quadro {cf.b33QuadroDormiu}");
    L($"    {c.id} b33 medida (malha assada, independente do jogo): ossos com chão embaixo (<= 0,3 m) {nA}, com a pele a <= 8 mm {nOk}, DENTRO {nDentro} (não contam como assentados), pior folga {piorF * 1000f:0} mm; sem chão {nSem} (fora da conta); pior trecho esticado/encolhido {piorC * 100f:0.0}%; penetração colisor {pca * 1000f:0.0} mm, malha desenhada {vca * 1000f:0.0} mm; custo por quadro: {custo}");
    L($"    {c.id} b33 folga por trecho com chão (mm):{sb}");
  }
  static void FimB33() {
    double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency; float pct = apoio33 > 0 ? 100f * ok33 / apoio33 : 0f;
    L($"RESUMO b33 regra: casos com cauda {casos33}; já dormindo na hora da medida {dorm33} (os outros precisaram de {extra33} passos extras; não dormiram: {naoDorm33}); trechos pousados pela regra nova {pous33} de {trechos33}; sem chão (só conferidos) {semChao33}; sem lugar {corr33}; empurrados para fora {emp33}; AINDA dentro pela conferência {conf33}; acordou {acord33} vez(es); malhas sem pesos legíveis {semPele33}");
    L($"RESUMO b33 medida: penetração máx no colisor {penCol33 * 1000f:0.0} mm, na malha desenhada {penMalha33 * 1000f:0.0} mm; ossos com chão embaixo (<= 0,3 m): {apoio33}, com a pele a <= 8 mm: {ok33} ({pct:0.0}%), DENTRO (não contam): {dentro33}, pior folga {piorFolga33 * 1000f:0} mm; pior trecho esticado/encolhido {piorComp33 * 100f:0.0}%");
    L($"RESUMO b33 custo (LateUpdate da cauda, pipa caída): solta {(q33[0] > 0 ? tk33[0] * ms / q33[0] : 0):0.000} ms por quadro em {q33[0]} quadros; pousando {(q33[1] > 0 ? tk33[1] * ms / q33[1] : 0):0.000} ms em {q33[1]}; dormindo {(q33[2] > 0 ? tk33[2] * ms / q33[2] : 0):0.000} ms em {q33[2]}");
    bool agiu = casos33 > 0 && pous33 > 0;
    bool passa = agiu && naoDorm33 == 0 && penCol33 <= 0.0005f && penMalha33 <= 0.0005f && dentro33 == 0 && apoio33 > 0 && ok33 >= 0.95f * apoio33 && piorComp33 <= 0.05f;
    L("VEREDITO b33: " + (!agiu ? "REGRA NÃO AGIU (0 trechos pousados pela regra nova) — NÃO PASSA" : passa ? "PASSA" : "NÃO PASSA")
      + " (critério: 0 mm dentro no colisor e na malha desenhada, nenhum trecho DENTRO, >= 95% dos ossos com chão embaixo com a pele a <= 8 mm, trecho sem esticar/encolher mais de 5%, todas as caudas dormindo)");
    casos33 = dorm33 = extra33 = naoDorm33 = pous33 = trechos33 = semChao33 = corr33 = emp33 = conf33 = acord33 = semPele33 = apoio33 = ok33 = dentro33 = 0;
    penCol33 = penMalha33 = piorComp33 = piorFolga33 = 0f; System.Array.Clear(tk33, 0, 3); System.Array.Clear(q33, 0, 3); visto33.Clear();
  }

  // ---------------------------------------------------------------- 24/11 b20: lote de casos e teto de memória (tools/.t26_lote.txt)
  const string B20_ARQ = "D:/Pipa Verse/Pipa-Verse/tools/.t26_lote.txt";
  static string[] b20Lote; static int b20Teto, b20Fora, b20Pico, b20Q;
  [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
  struct B20Mem { public uint cb, PageFaultCount; public System.UIntPtr PeakWorkingSetSize, WorkingSetSize, QuotaPeakPagedPoolUsage, QuotaPagedPoolUsage, QuotaPeakNonPagedPoolUsage, QuotaNonPagedPoolUsage, PagefileUsage, PeakPagefileUsage, PrivateUsage; }
  [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern System.IntPtr GetCurrentProcess();
  [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool K32GetProcessMemoryInfo(System.IntPtr h, out B20Mem m, uint cb);
  /// <summary>24/11 b20: memória do processo do editor em MB (o maior entre working set e bytes privados); sem resposta do Windows, o reservado pelo Unity.</summary>
  static int B20MemMb() {
    try {
      B20Mem m; uint cb = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(B20Mem));
      if (K32GetProcessMemoryInfo(GetCurrentProcess(), out m, cb)) return (int)(System.Math.Max(m.WorkingSetSize.ToUInt64(), m.PrivateUsage.ToUInt64()) / (1024UL * 1024UL));
    } catch { }
    return (int)(UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024L * 1024L));
  }
  /// <summary>24/11 b20: lê o lote e o teto; devolve o motivo da recusa (memória já acima do teto: sai do Play) ou null.</summary>
  static string B20LerLote() {
    b20Lote = null; b20Teto = 0; b20Fora = 0; b20Pico = 0; b20Q = 0;
    if (!System.IO.File.Exists(B20_ARQ)) return null;
    var ids = new List<string>();
    foreach (var linha in System.IO.File.ReadAllLines(B20_ARQ)) {
      if (linha.TrimStart().StartsWith("#")) continue;
      foreach (var tk in linha.Split(new[] { ' ', '\t', ',', ';' }, System.StringSplitOptions.RemoveEmptyEntries)) {
        if (tk.StartsWith("teto=")) { if (!int.TryParse(tk.Substring(5), out b20Teto) || b20Teto < 0) return "b20 lote: teto inválido em tools/.t26_lote.txt (" + tk + ") — teste NÃO iniciado"; }
        else ids.Add(tk);
      }
    }
    b20Lote = ids.Count == 0 || ids.Contains("*") || ids.Contains("todos") ? new[] { "*" } : ids.ToArray();
    int mb = B20MemMb(); b20Pico = mb;
    if (b20Teto > 0 && mb >= b20Teto) { EditorApplication.isPlaying = false; return $"b20 lote: RECUSADO — o processo já está com {mb} MB, teto {b20Teto} MB; teste NÃO iniciado, saindo do Play"; }
    return null;
  }
  /// <summary>24/11 b20: o caso entra no lote? (id exato, tipo "C"/"M"/"V", parede "w0".., ou "*").</summary>
  static bool B20NoLote(string id, string tipo, int parede) {
    if (b20Lote == null) return true;
    foreach (var tk in b20Lote) if (tk == "*" || tk == id || tk == tipo || tk == "w" + parede) return true;
    return false;
  }
  /// <summary>24/11 b20: a cada 20 quadros confere o teto; acima dele grava o que mediu (Fim) e sai do Play. Devolve true se parou.</summary>
  static bool B20Teto() {
    if (b20Teto <= 0 || (++b20Q % 20) != 0) return false;
    int mb = B20MemMb(); if (mb > b20Pico) b20Pico = mb;
    if (mb < b20Teto) return false;
    L($"b20 lote: TETO DE MEMÓRIA — processo com {mb} MB >= teto {b20Teto} MB na fase {fase}; casos medidos {casos.Count(c => c.fim)} de {casos.Count}; saindo do Play");
    Fim($"TETO DE MEMÓRIA {mb} MB >= {b20Teto} MB");
    EditorApplication.isPlaying = false;
    return true;
  }

  static void Fim(string porque) {
    if (b20Lote != null) L($"b20 lote: pico do processo visto {Mathf.Max(b20Pico, B20MemMb())} MB (teto {(b20Teto > 0 ? b20Teto + " MB" : "nenhum")})");
    EditorApplication.update -= Tick; camPos = null;
    UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= AntesRender;
    foreach (var c in casos) { try { if (c.k != null && c.k != minha) c.k.Destruir(); } catch { } }
    LimparVisual();
    int n = casos.Count; int dentro = casos.Count(c => c.res != null && (c.res.Split(';').Skip(9).Take(3).Concat(c.res.Split(';').Skip(14).Take(2)).Any(s => s != "0")));
    {   // 24/11 b19: resumo — fita (casos M) e laço (casos C e V) no colisor e na malha desenhada
      var ci = System.Globalization.CultureInfo.InvariantCulture; float fc = 0f, fv = 0f, lc = 0f, lv = 0f; int nM = 0, nLc = 0;
      foreach (var c in casos) {
        if (c.res == null) continue; var s = c.res.Split(';'); if (s.Length < 16) continue;
        float.TryParse(s[10], System.Globalization.NumberStyles.Float, ci, out float a); float.TryParse(s[15], System.Globalization.NumberStyles.Float, ci, out float b);
        if (c.tipo == "M") { nM++; fc = Mathf.Max(fc, a); fv = Mathf.Max(fv, b); } else { nLc++; lc = Mathf.Max(lc, a); lv = Mathf.Max(lv, b); }
      }
      L($"RESUMO b19 penetração: FITA (casos M: {nM}) máx no colisor {fc:0} mm, na malha desenhada {fv:0} mm; LAÇO (casos C e V: {nLc}) no colisor {lc:0} mm, na malha desenhada {lv:0} mm; malhas puladas por forceRenderingOff: {naoDesenhado}");
    }
    L($"fim: {porque}; casos {n}, com malha dentro no fim: {dentro}");
    try { FimB33(); } catch (System.Exception e33) { L("b33 ERRO no resumo: " + e33.Message); }   // 25/11/2026 (T26 b33)
    System.IO.File.WriteAllText(DIR + nome + "_log.txt", log.ToString());
    System.IO.File.WriteAllText(DIR + nome + "_casos.csv", csv.ToString());
  }
}
