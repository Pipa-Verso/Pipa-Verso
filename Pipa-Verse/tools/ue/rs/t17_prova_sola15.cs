// t17 rodada15 (16/11/2026; base rodada14: o .sh leva antes o jogador à calçada da prova 8; malha visível × colisor até 3 cm, e a diferença
// vai para o relatório) — DIAGNÓSTICO da sola "−20…−24 mm em todo apoio" (rodada 13: pose calculada da escada E IK relativo do
// andar_jogador). Play já aberto com a cidade (db_modo_livre + fechar_dialogo antes). Não grava nada; devolve tudo.
// Num chão plano (círculo de 1,5 m e 6 m retos, malha visível = colisor ±1 cm), SEM escada antes:
//   A) parado 1,5 s (idle, PesNoChao absoluto)   B) andando 3 s com a tecla D (andar_jogador, IK relativo)
//   C) andando 3 s com o PesNoChao do avatar DESLIGADO (o clipe puro)   D) parado de novo
// Quadro a quadro: (1) a sola de CADA malha (SkinnedMeshRenderer) do avatar visível sob cada pé — vértice mais baixo × malha VISÍVEL do
// chão e × colisor físico; nome da malha, se está ligada/visível e o material (para ver se o vértice mais baixo é do tênis que se vê ou
// de outra malha); (2) o estado do PesNoChao por reflexão (peso, tornozeloE/D, minRelE/D, offQuadril, calibrado, ativo()), qual
// componente/Animator é o visível (há dois PesNoChao com raiz = jogador: o do motor e o do Genies); (3) Jogador.PoseAtiva/PosePeso;
// (4) altura do tornozelo sobre a base no apoio. Fotos na altura do pé (câmera do jogo de lado, retrato baixo) parado e no apoio.
// Linhas finais: T17_SOLA=MEDIDOR|REAL_CLIPE|REAL_IK_DESLIGADO|OK (+ números) e TORNOZELO_APOIO_CLIPE=<m> (altura do tornozelo do
// andar_jogador no apoio com o IK desligado = a sola do calçado do Blender; o aplicar.sh da rodada 14 usa este número).
// Saída: tools/agentes_12-11/t17_andar/rodada15/sola/prova_sola_resumo.txt, med_sola.txt, fotos/t17r15_sola_NN.png
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
using System.Collections.Generic; using System.Linq; using System.Text; using System.Reflection;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada15/sola/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const int MASK = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12));
  const float CAMINHO = 6f;
  static readonly System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
  static Transform jogT; static StringBuilder res = new StringBuilder(), med = new StringBuilder();
  static Vector3 S, dirC, lado, seedOrig; static bool temCam; static float facingOrig, yaw0, pitch0, dist0, t0, ultT; static bool pp0, encerrar;
  static int fase, nFoto; static Key[] teclas = new Key[0];
  static Animator anV; static PipaVerse.PesNoChao pesV; static System.Func<bool> ativoOrig;
  static SkinnedMeshRenderer[] smrs; static List<int>[][] idx; static Mesh malha;
  static readonly List<string> linhasFase = new List<string>();
  // por fase: sola mínima por malha no apoio, tornozelo no apoio
  class Acum { public Dictionary<string, float> solaVis = new Dictionary<string, float>(), solaFis = new Dictionary<string, float>(); public List<float> torApoio = new List<float>(), solaApoio = new List<float>(); public List<string> pes = new List<string>(); }
  static readonly Dictionary<string, Acum> AC = new Dictionary<string, Acum>();

  static PipaVerse.CameraRig Rig() { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); return jg == null ? null : typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jg) as PipaVerse.CameraRig; }
  static void Cartao(bool esconder) { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("revisaoFotos", F); if (f != null && j != null) f.SetValue(j, esconder); }
  static bool DoJogador(Collider c) => jogT != null && c.transform.IsChildOf(jogT);
  static bool Chao(Vector3 p, float sobe, float desce, out RaycastHit h) {
    h = default; bool ok = false; float best = float.MaxValue;
    foreach (var x in Physics.RaycastAll(p + Vector3.up * sobe, Vector3.down, sobe + desce, MASK, QueryTriggerInteraction.Ignore))
      if (!DoJogador(x.collider) && x.distance < best) { best = x.distance; h = x; ok = true; }
    return ok;
  }
  static readonly Dictionary<Collider, bool> cacheVis = new Dictionary<Collider, bool>();
  static bool Visivel(Collider c) {
    if (cacheVis.TryGetValue(c, out bool v)) return v;
    var r = c.GetComponent<Renderer>(); v = r != null && r.enabled;
    if (!v && c is MeshCollider mc && mc.sharedMesh != null)
      foreach (var mf in c.transform.parent != null ? c.transform.parent.GetComponentsInChildren<MeshFilter>() : c.GetComponents<MeshFilter>())
        if (mf.sharedMesh == mc.sharedMesh) { var rr = mf.GetComponent<Renderer>(); if (rr != null && rr.enabled) { v = true; break; } }
    cacheVis[c] = v; return v;
  }
  static readonly RaycastHit[] hits = new RaycastHit[12]; static int mascaraMalha;
  static float TopoVisivel(Vector3 p) {
    int n = Physics.RaycastNonAlloc(p + Vector3.up * 0.30f, Vector3.down, hits, 0.75f, mascaraMalha, QueryTriggerInteraction.Ignore);
    float y = float.NaN;
    for (int i = 0; i < n; i++) { var hc = hits[i].collider; if (hc == null || DoJogador(hc) || hits[i].normal.y < 0.3f || !Visivel(hc)) continue; if (float.IsNaN(y) || hits[i].point.y > y) y = hits[i].point.y; }
    return y;
  }
  static float TopoFisico(Vector3 p) => Chao(p, 0.3f, 0.45f, out var h) ? h.point.y : float.NaN;
  static bool Livre(Vector3 o, float raio, Vector3 d, float L) { foreach (var x in Physics.SphereCastAll(o, raio, d, L, MASK, QueryTriggerInteraction.Ignore)) if (!DoJogador(x.collider)) return false; return true; }
  static float difVisFis;
  static bool Plano(Vector3 p, float raio) {
    for (int k = 0; k < 16; k++) for (float rr = 0f; rr <= raio + 1e-3f; rr += 0.5f) {
      var q = p + Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward * rr;
      if (!Chao(q, 0.5f, 0.5f, out var h) || Mathf.Abs(h.point.y - p.y) > 0.01f) return false;
      float yv = TopoVisivel(q + Vector3.up * 0.04f); if (float.IsNaN(yv) || Mathf.Abs(yv - h.point.y) > 0.03f) return false;
      difVisFis = Mathf.Max(difVisFis, Mathf.Abs(yv - h.point.y));
    }
    return true;
  }
  static bool AcharLugar(Vector3 seed) {
    var cand = new List<(Vector3 p, float d)>();
    foreach (var extra in new[] { seed, new Vector3(4.00f, 0.16f, 74.50f), new Vector3(769.98f, 0.12f, 82.63f) })
      if (Chao(extra + Vector3.up * 1f, 0f, 3f, out var he)) cand.Add((he.point, -1f));
    for (float dx = -40f; dx <= 40f; dx += 2f) for (float dz = -40f; dz <= 40f; dz += 2f) {
      float dd = Mathf.Sqrt(dx * dx + dz * dz); if (dd > 40f) continue;
      if (Chao(new Vector3(seed.x + dx, seed.y + 2f, seed.z + dz), 0f, 4f, out var h) && h.normal.y > 0.995f && !(h.collider is TerrainCollider)) cand.Add((h.point, dd));
    }
    foreach (var (p, _) in cand.OrderBy(x => x.d).Take(400)) {
      difVisFis = 0f; if (!Plano(p, 1.5f)) continue;
      for (int a = 0; a < 24; a++) {
        var d = Quaternion.Euler(0f, a * 15f, 0f) * Vector3.forward; bool ok = true;
        for (float x = 0f; x <= CAMINHO && ok; x += 0.5f) { var q = p + d * x; if (!Chao(q, 0.5f, 0.5f, out var h) || Mathf.Abs(h.point.y - p.y) > 0.01f) ok = false; else { float yv = TopoVisivel(q + Vector3.up * 0.04f); if (float.IsNaN(yv) || Mathf.Abs(yv - h.point.y) > 0.03f) ok = false; } }
        if (!ok || !Livre(p + Vector3.up * 0.95f, 0.35f, d, CAMINHO) || !Livre(p + Vector3.up * 0.3f, 0.3f, d, CAMINHO)) continue;
        S = p; dirC = d; var perp = new Vector3(-d.z, 0f, d.x); temCam = false;
        foreach (var sg in new[] { 1f, -1f }) { var lv = perp * sg; var m = p + d * (CAMINHO * 0.5f) + Vector3.up * 0.15f; if (!Livre(m, 0.1f, lv, 2.0f)) continue; lado = lv; temCam = true; break; }
        res.AppendLine($"  lugar: {S.ToString("F2")} direção {dirC.ToString("F2")} (círculo de 1,5 m e {CAMINHO:F0} m planos; malha visível × colisor físico até {difVisFis * 1000:F0} mm); superfície {(Chao(S, 0.5f, 0.5f, out var hs) ? hs.collider.name : "?")}; câmera baixa de lado {(temCam ? "sim" : "não")}");
        return true;
      }
    }
    return false;
  }
  static void B() {
    var kb = Keyboard.current; if (kb == null) return;
    if (!Application.isPlaying || encerrar) { InputSystem.onBeforeUpdate -= B; InputState.Change(kb, new KeyboardState(), InputUpdateType.Dynamic); return; }
    if (InputState.currentUpdateType == InputUpdateType.Dynamic) InputState.Change(kb, teclas.Length > 0 ? new KeyboardState(teclas) : new KeyboardState(), InputUpdateType.Dynamic);
  }
  // o avatar VISÍVEL: Animator humano sob o jogador com malha ligada que a câmera vê (há o do motor, escondido, e o do Genies)
  static void AcharVisivel(PipaVerse.Jogador jog) {
    anV = null; int melhor = -1;
    foreach (var an in jog.GetComponentsInChildren<Animator>()) {
      if (!an.isHuman || !an.gameObject.activeInHierarchy) continue;
      int nv = an.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled && s.isVisible && s.sharedMesh != null).Sum(s => s.sharedMesh.vertexCount);
      if (nv > melhor) { melhor = nv; anV = an; }
    }
    var todos = Object.FindObjectsByType<PipaVerse.PesNoChao>(FindObjectsSortMode.None).Where(p => p.raiz == jog.transform).ToList();
    pesV = todos.FirstOrDefault(p => anV != null && (anV.transform.IsChildOf(p.transform) || p.transform.IsChildOf(anV.transform)));
    res.AppendLine($"  PesNoChao com raiz = jogador: {todos.Count} ({string.Join("; ", todos.Select(p => $"{p.name} peso {Campo(p, "peso"):F2}{(p == pesV ? " ← o do avatar visível" : "")}"))}); Animator visível: {(anV != null ? anV.name : "nenhum")}");
  }
  static float Campo(object o, string n) { var f = o?.GetType().GetField(n, F); if (f == null) return float.NaN; var v = f.GetValue(o); return v is float x ? x : v is bool b ? (b ? 1f : 0f) : float.NaN; }
  static void EscolherVertices() {
    smrs = anV.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.sharedMesh != null && s.gameObject.activeInHierarchy).ToArray();
    idx = new List<int>[smrs.Length][];
    var pE = anV.GetBoneTransform(HumanBodyBones.LeftFoot).position; var pD = anV.GetBoneTransform(HumanBodyBones.RightFoot).position;
    for (int s = 0; s < smrs.Length; s++) {
      idx[s] = new[] { new List<int>(), new List<int>() };
      smrs[s].BakeMesh(malha, true); var mt = smrs[s].transform.localToWorldMatrix; var vs = malha.vertices;
      for (int i = 0; i < vs.Length; i++) {
        var v = mt.MultiplyPoint3x4(vs[i]); float e2 = (v.x - pE.x) * (v.x - pE.x) + (v.z - pE.z) * (v.z - pE.z), d2 = (v.x - pD.x) * (v.x - pD.x) + (v.z - pD.z) * (v.z - pD.z);
        if (e2 < 0.18f * 0.18f && e2 < d2 && v.y < pE.y + 0.02f) idx[s][0].Add(i);
        if (d2 < 0.18f * 0.18f && d2 < e2 && v.y < pD.y + 0.02f) idx[s][1].Add(i);
      }
    }
    // no máximo 250 por malha e pé, os MAIS BAIXOS (a sola) — 2 raios por vértice por quadro
    for (int s = 0; s < smrs.Length; s++) {
      smrs[s].BakeMesh(malha, true); var mt = smrs[s].transform.localToWorldMatrix; var vs = malha.vertices;
      for (int k = 0; k < 2; k++) if (idx[s][k].Count > 250) idx[s][k] = idx[s][k].OrderBy(i => mt.MultiplyPoint3x4(vs[i]).y).Take(250).ToList();
    }
    var sb = new StringBuilder("  malhas do avatar visível sob os pés: ");
    for (int s = 0; s < smrs.Length; s++) if (idx[s][0].Count + idx[s][1].Count > 0) {
      var r = smrs[s]; sb.Append($"[{r.name}: {idx[s][0].Count}+{idx[s][1].Count} vért., ligada={r.enabled}, visível={r.isVisible}, material {(r.sharedMaterial != null ? r.sharedMaterial.name : "-")}] ");
    }
    res.AppendLine(sb.ToString());
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
    var rg = Rig(); if (rg == null) return "sem CameraRig";
    var dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); if (dlg != null && dlg.Ativo) return "ABORTADO: diálogo aberto";
    jogT = jog.transform; cacheVis.Clear(); AC.Clear(); med.Clear(); mascaraMalha = PipaVerse.Tri.MascaraCamera; if (malha == null) malha = new Mesh();
    System.IO.Directory.CreateDirectory(PASTA + "fotos"); foreach (var f in System.IO.Directory.GetFiles(PASTA + "fotos", "t17r15_sola_*.png")) System.IO.File.Delete(f);
    res.Clear(); res.AppendLine($"t17 rodada15 diagnóstico da sola {System.DateTime.Now:HH:mm:ss}; jogador em {jog.transform.position.ToString("F2")}; PoseAtiva={jog.PoseAtiva} PosePeso={jog.PosePeso:F3}");
    seedOrig = jog.transform.position; facingOrig = jog.facing;
    if (!AcharLugar(seedOrig)) { res.AppendLine("T17_SOLA=ERRO (nenhum chão plano de 1,5 m + 6 m até 40 m)"); res.AppendLine("FIM"); Gravar(); return res.ToString(); }
    jog.Teleportar(S + Vector3.up * 0.05f); jog.facing = PipaVerse.Tri.YawDe(dirC); jog.transform.rotation = PipaVerse.Tri.Rot(jog.facing); Physics.SyncTransforms();
    yaw0 = rg.yaw; pitch0 = rg.pitch; dist0 = rg.distancia; pp0 = rg.primeiraPessoa; rg.primeiraPessoa = false;
    Time.captureDeltaTime = 1f / 60f; encerrar = false; teclas = new Key[0]; InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    fase = -1; t0 = -1f; ultT = -1f; nFoto = 0;
    EditorApplication.update -= Q; EditorApplication.update += Q; Gravar();
    return "diagnóstico da sola t17 começou (~12 s de jogo) — " + PASTA + "prova_sola_resumo.txt";
  }
  static readonly string[] FASES = { "A_parado", "B_andando_IK", "C_andando_semIK", "D_parado" };
  static readonly float[] DUR = { 1.8f, 3.0f, 3.0f, 1.5f };
  static Vector3 antE, antD;
  static void Q() {
    var jog = PipaVerse.Jogador.Atual;
    if (!Application.isPlaying || jog == null) { Encerrar(null, "ABORTADO: Play parou"); return; }
    float t = Time.time; if (t == ultT) return; ultT = t;
    var rg = Rig();
    if (rg != null) { rg.primeiraPessoa = false; rg.yaw = Mathf.Atan2(-dirC.z, -dirC.x); rg.retrato = temCam ? (S + dirC * (CAMINHO * 0.5f) + Vector3.up * 0.15f, lado, 1.6f) : ((Vector3, Vector3, float)?)null; Cartao(true); }
    if (fase == -1) { if (t0 < 0f) t0 = t; if (t - t0 < 0.8f) return; AcharVisivel(jog); if (anV == null) { Encerrar(jog, "ABORTADO: avatar visível não achado"); return; } EscolherVertices(); fase = 0; t0 = t; Iniciar(jog); return; }
    float tt = t - t0;
    Medir(jog, tt);
    if (tt >= DUR[fase]) {
      teclas = new Key[0];
      if (fase == 2 && pesV != null) { pesV.ativo = ativoOrig; }
      fase++; t0 = t;
      if (fase >= FASES.Length) { Encerrar(jog, null); return; }
      Iniciar(jog);
    }
  }
  static void Iniciar(PipaVerse.Jogador jog) {
    if (fase == 1 || fase == 2) { jog.Teleportar(S + Vector3.up * 0.05f); jog.facing = PipaVerse.Tri.YawDe(dirC); jog.transform.rotation = PipaVerse.Tri.Rot(jog.facing); Physics.SyncTransforms(); teclas = new[] { Key.D }; }
    if (fase == 2 && pesV != null) { ativoOrig = pesV.ativo; pesV.ativo = () => false; }
    if (fase == 3) jog.Teleportar(S + Vector3.up * 0.05f);
    antE = anV.GetBoneTransform(HumanBodyBones.LeftFoot).position; antD = anV.GetBoneTransform(HumanBodyBones.RightFoot).position;
  }
  static void Medir(PipaVerse.Jogador jog, float tt) {
    string fn = FASES[fase]; if (!AC.ContainsKey(fn)) AC[fn] = new Acum(); var A = AC[fn];
    float baseY = jog.transform.position.y;
    var sb = new StringBuilder(); sb.Append(string.Format(ci, "{0} {1:F3} base {2:F4} anim {3} poseAtiva {4} posePeso {5:F2}", fn, tt, baseY, jog.personagem != null ? jog.personagem.Animacao : "?", jog.PoseAtiva ? 1 : 0, jog.PosePeso));
    if (pesV != null) sb.Append(string.Format(ci, " ik[peso {0:F2} ativo {1} tornE {2:F4} tornD {3:F4} minRelE {4:F4} minRelD {5:F4} offQ {6:F4} calib {7}]", Campo(pesV, "peso"), pesV.ativo != null && pesV.ativo() ? 1 : 0, Campo(pesV, "tornozeloE"), Campo(pesV, "tornozeloD"), Campo(pesV, "minRelE"), Campo(pesV, "minRelD"), Campo(pesV, "offQuadril"), Campo(pesV, "calibrado")));
    var pe = new[] { anV.GetBoneTransform(HumanBodyBones.LeftFoot).position, anV.GetBoneTransform(HumanBodyBones.RightFoot).position };
    var vel = new[] { (pe[0] - antE), (pe[1] - antD) }; antE = pe[0]; antD = pe[1];
    for (int k = 0; k < 2; k++) {
      float solaMin = float.PositiveInfinity; string qual = "";
      for (int s = 0; s < smrs.Length; s++) {
        if (idx[s][k].Count == 0 || smrs[s] == null) continue;
        smrs[s].BakeMesh(malha, true); var mt = smrs[s].transform.localToWorldMatrix; var vs = malha.vertices;
        float mv = float.PositiveInfinity, mf = float.PositiveInfinity;
        foreach (var i in idx[s][k]) { if (i >= vs.Length) continue; var v = mt.MultiplyPoint3x4(vs[i]); float yv = TopoVisivel(v), yf = TopoFisico(v); if (!float.IsNaN(yv)) mv = Mathf.Min(mv, v.y - yv); if (!float.IsNaN(yf)) mf = Mathf.Min(mf, v.y - yf); }
        if (float.IsInfinity(mv)) continue;
        string nm = smrs[s].name; sb.Append(string.Format(ci, " {0}:{1}:{2:F4}/{3:F4}", k == 0 ? "E" : "D", nm, mv, mf));
        if (!A.solaVis.ContainsKey(nm + (k == 0 ? "_E" : "_D")) || mv < A.solaVis[nm + (k == 0 ? "_E" : "_D")]) { A.solaVis[nm + (k == 0 ? "_E" : "_D")] = mv; A.solaFis[nm + (k == 0 ? "_E" : "_D")] = mf; }
        if (mv < solaMin) { solaMin = mv; qual = nm; }
      }
      float vh = new Vector2(vel[k].x, vel[k].z).magnitude * 60f;
      sb.Append(string.Format(ci, " tor{0} {1:F4} v {2:F2}", k == 0 ? "E" : "D", pe[k].y - baseY, vh));
      if (vh < 0.25f && solaMin < 0.03f) { A.torApoio.Add(pe[k].y - baseY); A.solaApoio.Add(solaMin); A.pes.Add(qual); if (nFoto < 6 && (fase == 1 || fase == 2) && Random.value < 0.15f) { nFoto++; ScreenCapture.CaptureScreenshot(PASTA + $"fotos/t17r15_sola_{nFoto:00}_{fn}.png"); } }
    }
    if (fase == 0 && Mathf.Abs(tt - 1.4f) < 0.01f && nFoto < 6) { nFoto++; ScreenCapture.CaptureScreenshot(PASTA + $"fotos/t17r15_sola_{nFoto:00}_{FASES[fase]}.png"); }
    med.AppendLine(sb.ToString());
  }
  static void Encerrar(PipaVerse.Jogador jog, string motivo) {
    EditorApplication.update -= Q; Time.captureDeltaTime = 0f; teclas = new Key[0]; encerrar = true;
    if (pesV != null && ativoOrig != null) pesV.ativo = ativoOrig;
    var rg = Rig(); if (rg != null) { rg.retrato = null; rg.yaw = yaw0; rg.pitch = pitch0; rg.distancia = dist0; rg.primeiraPessoa = pp0; }
    Cartao(false);
    if (jog != null) { jog.Teleportar(seedOrig + Vector3.up * 0.05f); jog.facing = facingOrig; jog.transform.rotation = PipaVerse.Tri.Rot(facingOrig); Physics.SyncTransforms(); }
    System.IO.File.WriteAllText(PASTA + "med_sola.txt", med.ToString());
    if (motivo != null) { res.AppendLine(motivo); res.AppendLine("T17_SOLA=ERRO"); res.AppendLine("FIM"); Gravar(); return; }
    float Med(List<float> l) => l.Count == 0 ? float.NaN : l.OrderBy(x => x).ElementAt(l.Count / 2);
    foreach (var fn in FASES) {
      if (!AC.TryGetValue(fn, out var A)) continue;
      res.AppendLine($"== {fn}: apoios {A.solaApoio.Count} quadros; sola no apoio (mediana) {Med(A.solaApoio) * 1000:F1} mm, mín {(A.solaApoio.Count > 0 ? A.solaApoio.Min() * 1000 : float.NaN):F1} mm; tornozelo sobre a base no apoio (mediana) {Med(A.torApoio) * 1000:F1} mm; malha mais baixa: {string.Join(", ", A.pes.GroupBy(x => x).Select(g => $"{g.Key} ×{g.Count()}"))}");
      res.AppendLine("   sola mínima por malha (visível / colisor): " + string.Join("; ", A.solaVis.OrderBy(k => k.Key).Select(kv => $"{kv.Key} {kv.Value * 1000:F1}/{A.solaFis[kv.Key] * 1000:F1} mm")));
    }
    float sA = AC.ContainsKey("A_parado") ? Med(AC["A_parado"].solaApoio) : float.NaN, sB = AC.ContainsKey("B_andando_IK") ? Med(AC["B_andando_IK"].solaApoio) : float.NaN;
    float sC = AC.ContainsKey("C_andando_semIK") ? Med(AC["C_andando_semIK"].solaApoio) : float.NaN, tC = AC.ContainsKey("C_andando_semIK") ? Med(AC["C_andando_semIK"].torApoio) : float.NaN;
    float pesoB = float.NaN; foreach (var ln in med.ToString().Split('\n')) if (ln.StartsWith("B_andando_IK")) { var m = System.Text.RegularExpressions.Regex.Match(ln, @"peso ([0-9.]+)"); if (m.Success) pesoB = float.Parse(m.Groups[1].Value, ci); }
    bool invis = AC.Values.SelectMany(a => a.pes).Distinct().Any(n => smrs.Any(s => s != null && s.name == n && (!s.enabled || !s.isVisible)));
    string v;
    if (invis) v = "MEDIDOR (o vértice mais baixo é de malha desligada/invisível)";
    else if (sA > -0.002f && sA < 0.009f && sB < -0.010f && pesoB < 0.5f) v = "REAL_IK_DESLIGADO (parado ok, andando o PesNoChao está com peso < 0,5)";
    else if (sA > -0.002f && sA < 0.009f && sB < -0.010f) v = "REAL_CLIPE (parado o IK põe a sola no chão; andando a sola do clipe fica abaixo — o calçado do jogo é mais fundo que o do Blender)";
    else if (sB >= -0.002f && sB <= 0.009f) v = "OK";
    else v = "INDEFINIDO (ver números)";
    res.AppendLine($"T17_SOLA={v}; parado {sA * 1000:F1} mm, andando com IK {sB * 1000:F1} mm (peso {pesoB:F2}), sem IK {sC * 1000:F1} mm");
    res.AppendLine(string.Format(ci, "TORNOZELO_APOIO_CLIPE={0:F4}", tC));
    res.AppendLine($"FIM {System.DateTime.Now:HH:mm:ss}: teclas/relógio/câmera devolvidos, PesNoChao religado, jogador devolvido a {seedOrig.ToString("F2")}.");
    Gravar();
  }
  static void Gravar() { System.IO.File.WriteAllText(PASTA + "prova_sola_resumo.txt", res.ToString()); }
}
