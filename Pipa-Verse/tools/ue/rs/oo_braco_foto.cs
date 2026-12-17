// OO (06/11/2026): conferência no Play da mão para cima segurando a foto (aprovada no Blender 06/11, agente BB).
// ARG: ini | olhar. Só ScreenCapture da câmera DO JOGO (Camera.main): nenhuma câmera temporária / RenderTexture.
// Para as vistas de lado/frente/zoom a própria câmera do jogo é reposicionada só durante o render daquele quadro
// (beginCameraRendering) e devolvida no endCameraRendering — a lógica do jogo não vê a mudança.
// Mede nos ossos de verdade (rotação relativa ao repouso tirado dos bindposes) e na MALHA (BakeMesh) contra a foto.
using UnityEngine; using UnityEditor; using UnityEngine.Rendering;
using System.Reflection; using System.Collections.Generic; using System.Text; using System.Linq;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string DIR = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/braco-foto-2026-11-06/";
  // (tempo s, vista, nome)
  static readonly (float t, string v, string n)[] FOTOS = {
    (0.90f, "olhos", "01_pegar_olhos_descendo"), (1.05f, "chao", "01b_pegar_mao_no_chao_lado"), (1.20f, "chao2", "01c_pegar_mao_no_chao_frente"), (1.40f, "lado", "02_pegar_lado_chegando"), (1.62f, "lado", "03_pegar_lado_pinca_q48"),
    (1.80f, "zoom_mao", "04_pegar_zoom_mao_q54"), (2.05f, "lado", "05_subindo_lado_q61"), (2.35f, "olhos", "06_subindo_olhos_q70"),
    (2.60f, "frente", "07_subindo_frente_q78"),
    (3.30f, "olhos", "08_segurando_olhos"), (3.70f, "frente", "09_segurando_frente"), (4.10f, "lado", "10_segurando_lado"),
    (4.50f, "zoom_punho", "11_zoom_punho_lado"), (4.90f, "zoom_frente", "12_zoom_dedos_frente_polegar"), (5.30f, "zoom_tras", "13_zoom_dedos_tras_indicador_medio"),
    (5.70f, "zoom_mao", "14_zoom_mao_baixo"), (6.20f, "olhos", "15_segurando_olhos_fim") };
  const float FIM = 6.6f;
  static double t0; static int k, ultimoQuadro = -1; static string vista; static int vistaAte;
  static Vector3 camP; static Quaternion camR; static bool mexeu;
  static Animator an; static SkinnedMeshRenderer corpo; static Dictionary<Transform, Quaternion> rRest = new Dictionary<Transform, Quaternion>();
  static Dictionary<Transform, Vector3> pRest = new Dictionary<Transform, Vector3>();
  static Transform B(string n) { foreach (var t in an.GetComponentsInChildren<Transform>(true)) if (t.name == n || t.name.EndsWith(":" + n)) return t; return null; }
  static Transform ARM, FORE, HAND, TW1, TW2, TW3, IDX1, PNK1, MID1, LFORE, LHAND, LARM, NECK, HEAD;
  static int[] grupo; static string[] gnome = { "outro", "polegar", "indicador", "medio", "anelar", "minimo", "palma", "antebraco", "tronco" };
  static Mesh baked; static float chaoY = float.NaN;
  static StringBuilder log = new StringBuilder(); static List<string> linhas = new List<string>();
  static Dictionary<string, float> piorPegar = new Dictionary<string, float>(), piorSeg = new Dictionary<string, float>();

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (ARG == "ini") { typeof(PipaVerse.Jogo).GetMethod("IniciarPrologo", F).Invoke(j, null); typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(j, true); return "prólogo iniciado"; }
    System.IO.Directory.CreateDirectory(DIR);
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    an = null; foreach (var a in jog.GetComponentsInChildren<Animator>()) if (a.isHuman && a.gameObject.activeInHierarchy) { an = a; break; }
    if (an == null) return "sem animator";
    ARM = B("RightArm"); FORE = B("RightForeArm"); HAND = B("RightHand"); TW1 = B("RightForeArmTwist1Bind"); TW2 = B("RightForeArmTwist2Bind"); TW3 = B("RightForeArmTwist3Bind");
    IDX1 = B("RightHandIndex1"); PNK1 = B("RightHandPinky1"); MID1 = B("RightHandMiddle1"); LFORE = B("LeftForeArm"); LHAND = B("LeftHand"); LARM = B("LeftArm"); NECK = B("Neck"); HEAD = B("Head");
    // malha do corpo: o SMR com mais ossos que tem a mão direita
    corpo = null; int mais = 0;
    // 06/11: o SMR com MAIS vértices presos aos dedos da mão direita (a pele; não a mochila nem a roupa)
    foreach (var s in an.transform.root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (s.sharedMesh == null || !s.gameObject.activeInHierarchy || !s.enabled) continue;
      var bs = s.bones; var w0 = s.sharedMesh.boneWeights; int nd = 0;
      foreach (var w in w0) { var o = w.boneIndex0 < bs.Length ? bs[w.boneIndex0] : null; if (o != null && (o.name.Contains("RightHandIndex") || o.name.Contains("RightHandThumb"))) nd++; }
      if (nd > mais) { corpo = s; mais = nd; } }
    rRest.Clear(); pRest.Clear();
    foreach (var s in new[] { corpo }.Concat(an.transform.root.GetComponentsInChildren<SkinnedMeshRenderer>(true))) {
      var bp = s.sharedMesh != null ? s.sharedMesh.bindposes : null; if (bp == null) continue;
      for (int i = 0; i < s.bones.Length && i < bp.Length; i++) { var b = s.bones[i]; if (b == null || rRest.ContainsKey(b)) continue; var m = bp[i].inverse; rRest[b] = m.rotation; pRest[b] = m.GetColumn(3); }
    }
    // grupo de cada vértice pelo osso de maior peso
    var bw = corpo.sharedMesh.boneWeights; grupo = new int[bw.Length];
    var gOsso = new int[corpo.bones.Length];
    for (int i = 0; i < corpo.bones.Length; i++) { var n = corpo.bones[i] != null ? corpo.bones[i].name : ""; int g = 0;
      if (n.Contains("RightHandThumb")) g = 1; else if (n.Contains("RightHandIndex")) g = 2; else if (n.Contains("RightHandMiddle")) g = 3; else if (n.Contains("RightHandRing")) g = 4; else if (n.Contains("RightHandPinky")) g = 5;
      else if (n.EndsWith("RightHand")) g = 6; else if (n.Contains("RightForeArm")) g = 7; else if (n.Contains("Spine") || n.EndsWith("Hips") || n.Contains("Neck") || n.Contains("Chest")) g = 8; gOsso[i] = g; }
    for (int v = 0; v < bw.Length; v++) grupo[v] = gOsso[bw[v].boneIndex0];
    Corpo0(); baked = new Mesh(); chaoY = float.NaN;
    log.Clear(); linhas.Clear(); piorPegar.Clear(); piorSeg.Clear();
    log.Append($"corpo={corpo.name} verts={bw.Length} vertsDedos={mais} ossos: arm={ARM?.name} fore={FORE?.name} hand={HAND?.name} tw={TW1?.name},{TW2?.name},{TW3?.name} handParent={HAND?.parent?.name} tw1Parent={TW1?.parent?.name}\n");
    typeof(PipaVerse.Jogo).GetMethod("OlharFoto", F).Invoke(j, null);
    t0 = EditorApplication.timeSinceStartup; k = 0; vista = null; ultimoQuadro = -1;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    RenderPipelineManager.beginCameraRendering -= Antes; RenderPipelineManager.beginCameraRendering += Antes;
    RenderPipelineManager.endCameraRendering -= Depois; RenderPipelineManager.endCameraRendering += Depois;
    return "OlharFoto + medição " + log;
  }

  static Transform Foto() { var g = GameObject.Find("foto_na_mao"); return g != null && g.transform.childCount > 0 ? g.transform.GetChild(0) : null; }

  // ---------- vistas: a câmera do jogo é posta no lugar só durante o render deste quadro
  static void Antes(ScriptableRenderContext c, Camera cam) {
    if (cam != Camera.main || vista == null || Time.frameCount > vistaAte || vista == "olhos") return;
    var q = Foto(); if (q == null || HAND == null) return;
    camP = cam.transform.position; camR = cam.transform.rotation; mexeu = true;
    Vector3 E = camP, C = q.position, H = HAND.position, W = HAND.position;
    Vector3 f = C - E; f.y = 0; f.Normalize(); Vector3 r = Vector3.Cross(Vector3.up, f).normalized;
    Vector3 pinca = (B("RightHandThumb3").position + B("RightHandIndex3").position) * 0.5f;
    Vector3 p, alvo;
    switch (vista) {
      case "lado": alvo = (H + FORE.position) * 0.5f; p = alvo + r * 0.85f + f * 0.15f + Vector3.up * 0.10f; break;
      case "frente": alvo = (C + NECK.position) * 0.5f; p = alvo + f * 1.25f + r * 0.15f + Vector3.up * 0.05f; break;
      case "zoom_punho": alvo = H; p = H + r * 0.30f + Vector3.up * 0.03f; break;
      case "zoom_frente": alvo = pinca; p = pinca - f * 0.24f + r * 0.06f + Vector3.up * 0.02f; break;
      case "zoom_tras": alvo = pinca; p = pinca + f * 0.24f + r * 0.06f + Vector3.up * 0.02f; break;
      case "chao": alvo = H; p = H + r * 0.40f + Vector3.up * 0.04f - f * 0.05f; break;
      case "chao2": alvo = H; p = H + f * 0.40f + Vector3.up * 0.06f; break;
      case "zoom_mao": alvo = pinca; p = pinca + r * 0.22f - Vector3.up * 0.10f - f * 0.05f; break;
      default: return;
    }
    cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(alvo - p, Vector3.up));
  }
  static void Depois(ScriptableRenderContext c, Camera cam) { if (mexeu && cam == Camera.main) { cam.transform.SetPositionAndRotation(camP, camR); mexeu = false; } }

  // ---------- medidas
  static Quaternion Rel(Transform pai, Transform filho) { // rotação do filho em relação ao pai, descontado o repouso (no referencial do filho)
    var rest = Quaternion.Inverse(rRest[pai]) * rRest[filho]; var cur = Quaternion.Inverse(pai.rotation) * filho.rotation;
    return Quaternion.Inverse(rest) * cur; }
  static Vector3 EixoLocal(Transform osso, Transform ponta) => (Quaternion.Inverse(rRest[osso]) * (pRest[ponta] - pRest[osso])).normalized;
  static float Twist(Quaternion d, Vector3 eixo) { // ângulo de torção (swing-twist) em torno do eixo
    var v = new Vector3(d.x, d.y, d.z); var p = Vector3.Dot(v, eixo) * eixo; var tw = new Quaternion(p.x, p.y, p.z, d.w);
    float m = Mathf.Sqrt(tw.x * tw.x + tw.y * tw.y + tw.z * tw.z + tw.w * tw.w); if (m < 1e-6f) return 0; tw.x /= m; tw.y /= m; tw.z /= m; tw.w /= m;
    float a = 2f * Mathf.Atan2(new Vector3(tw.x, tw.y, tw.z).magnitude, tw.w) * Mathf.Rad2Deg; if (a > 180) a -= 360;
    return Vector3.Dot(new Vector3(tw.x, tw.y, tw.z), eixo) < 0 ? -a : a; }
  static void Punho(Transform fore, Transform hand, Transform idx, Transform pnk, Transform mid, out float flex, out float lat, out float tor) {
    var d = Rel(fore, hand); var a = EixoLocal(hand, mid);
    tor = Twist(d, a);
    // swing = parte que dobra: direção do eixo da mão antes x depois
    var dir = d * a; float th = Vector3.Angle(a, dir); var ax = Vector3.Cross(a, dir).normalized;
    var l = Quaternion.Inverse(rRest[hand]) * (pRest[pnk] - pRest[idx]); l = Vector3.ProjectOnPlane(l, a).normalized; var n = Vector3.Cross(a, l);
    flex = th * Vector3.Dot(ax, l); lat = th * Vector3.Dot(ax, n); }
  // 06/11: punho IGUAL ao tools/animacao/biomecanica.py (_bruto − repouso): eixo do antebraço = ForeArm→Hand, da mão = Hand→Middle1,
  // decomposto na frente/direita do corpo giradas pelo osso ForeArm (delta do repouso). No Unity (mão esquerda) direita = Cross(up, fwd)…
  static Vector3 F0, R0;
  static void Corpo0() {
    var up = (pRest[B("Neck")] - pRest[B("Hips")]).normalized; var rt = pRest[B("RightUpLeg")] - pRest[B("LeftUpLeg")]; rt = (rt - up * Vector3.Dot(rt, up)).normalized;
    var fw = Vector3.Cross(rt, up).normalized; if (Vector3.Dot(pRest[B("RightToeBase")] - pRest[B("RightFoot")], fw) < 0) { fw = -fw; rt = -rt; } F0 = fw; R0 = rt; }
  static void PunhoB(string l, bool repouso, out float flex, out float lat) {
    Transform fo = B(l + "ForeArm"), ha = B(l + "Hand"), mi = B(l + "HandMiddle1"); var sr = corpo.transform.rotation;
    Vector3 pf, ph, pm, ffa, rfa;
    if (repouso) { pf = pRest[fo]; ph = pRest[ha]; pm = pRest[mi]; ffa = F0; rfa = R0; }
    else { pf = fo.position; ph = ha.position; pm = mi.position; var D = Quaternion.Inverse(sr) * fo.rotation * Quaternion.Inverse(rRest[fo]); ffa = sr * (D * F0); rfa = sr * (D * R0); }
    var fr = (ph - pf).normalized; var hd = (pm - ph).normalized; float ang = Vector3.Angle(fr, hd); var dob = hd - fr * Vector3.Dot(fr, hd);
    if (dob.magnitude < 1e-6f) { flex = lat = 0; return; } dob.Normalize(); flex = ang * Vector3.Dot(dob, ffa); lat = ang * Vector3.Dot(dob, rfa) * (l == "Right" ? 1 : -1); }
  static void PunhoBio(string l, out float flex, out float lat) { PunhoB(l, true, out float f0, out float l0); PunhoB(l, false, out flex, out lat); flex -= f0; lat -= l0; }
  static float Cotovelo(Transform arm, Transform fore, Transform hand) => Mathf.Max(0f, Vector3.Angle(fore.position - arm.position, hand.position - fore.position)
    - Vector3.Angle(pRest[fore] - pRest[arm], pRest[hand] - pRest[fore]));   // como na Biomecanica: desconta o repouso
  static void Pior(Dictionary<string, float> d, string k, float v) { if (!d.TryGetValue(k, out var o) || Mathf.Abs(v) > Mathf.Abs(o)) d[k] = v; }

  static string Medir(float t, bool registrar) {
    var q = Foto(); if (q == null || HAND == null) return "sem foto";
    Punho(FORE, HAND, IDX1, PNK1, MID1, out float fx, out float lt, out float tor);
    float t1 = Twist(Rel(FORE, TW1), EixoLocal(FORE, HAND)), t2 = Twist(Rel(FORE, TW2), EixoLocal(FORE, HAND)), t3 = Twist(Rel(FORE, TW3), EixoLocal(FORE, HAND));
    float cot = Cotovelo(ARM, FORE, HAND); PunhoBio("Right", out fx, out lt); PunhoBio("Left", out float lbfx, out float lblt);
    Punho(LFORE, LHAND, B("LeftHandIndex1"), B("LeftHandPinky1"), B("LeftHandMiddle1"), out float lfx, out float llt, out float ltor); lfx = lbfx; llt = lblt;
    float lcot = Cotovelo(LARM, LFORE, LHAND);
    // malha contra a foto
    corpo.BakeMesh(baked); var vs = baked.vertices; var nr = baked.normals; var M = corpo.transform.localToWorldMatrix;
    Vector3 C = q.position, nf = -q.forward, ux = q.right, uy = q.up; float hx = q.lossyScale.x * 0.5f, hy = q.lossyScale.y * 0.5f;
    var cam = Camera.main; float ladoOlho = Mathf.Sign(Vector3.Dot(cam.transform.position - C, nf));
    var mn = new float[9]; var mx = new float[9]; for (int g = 0; g < 9; g++) { mn[g] = 1e9f; mx[g] = -1e9f; }
    var naFoto = new int[9]; float palmaCentro = 0; int np = 0; Vector3 palma = Vector3.zero; float yMin = 1e9f;
    var antebracoP = new List<Vector3>(); var troncoP = new List<Vector3>(); var troncoN = new List<Vector3>();
    for (int i = 0; i < vs.Length; i++) {
      int g = grupo[i]; if (g == 0) continue; var p = M.MultiplyPoint3x4(vs[i]);
      if (g >= 1 && g <= 7) yMin = Mathf.Min(yMin, p.y);
      if (g == 6) { palma += p; np++; }
      if (g >= 1 && g <= 7) antebracoP.Add(p); else if (g == 8) { troncoP.Add(p); troncoN.Add(M.MultiplyVector(nr[i]).normalized); }
      var r = p - C; float u = Vector3.Dot(r, ux), w = Vector3.Dot(r, uy), dd = Vector3.Dot(r, nf) * ladoOlho; // dd > 0 = lado do olho (frente da foto)
      if (Mathf.Abs(u) > hx || Mathf.Abs(w) > hy || Mathf.Abs(dd) > 0.04f) continue;
      naFoto[g]++; mn[g] = Mathf.Min(mn[g], dd); mx[g] = Mathf.Max(mx[g], dd);
    }
    if (np > 0) palmaCentro = Vector3.Distance(palma / np, HAND.position);
    int atravessando = 0; var sb = new StringBuilder();
    for (int g = 1; g <= 8; g++) if (naFoto[g] > 0) { bool cruza = mn[g] < -0.001f && mx[g] > 0.001f; if (cruza) atravessando++; sb.Append($"{gnome[g]}[{naFoto[g]}v {mn[g]*1000:0.0}..{mx[g]*1000:0.0}mm{(cruza ? " ATRAVESSA" : "")}] "); }
    // braço x tronco: vértice do braço/mão perto do tronco e do lado de dentro (normal do tronco)
    float menor = 1e9f; int dentro = 0; var grade = new Dictionary<Vector3Int, List<int>>(); const float CEL = 0.03f;
    for (int i = 0; i < troncoP.Count; i++) { var c = Vector3Int.FloorToInt(troncoP[i] / CEL); if (!grade.TryGetValue(c, out var L)) grade[c] = L = new List<int>(); L.Add(i); }
    foreach (var p in antebracoP) { var c = Vector3Int.FloorToInt(p / CEL); float best = 1e9f; int bi = -1;
      for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (grade.TryGetValue(c + new Vector3Int(x, y, z), out var L)) foreach (var i in L) { float d2 = (troncoP[i] - p).sqrMagnitude; if (d2 < best) { best = d2; bi = i; } }
      if (bi >= 0) { float d = Mathf.Sqrt(best); menor = Mathf.Min(menor, d); if (d < 0.02f && Vector3.Dot(p - troncoP[bi], troncoN[bi]) < -0.002f) dentro++; } }
    var fotoCima = -q.up; // a textura vai com escala (-1,-1): o topo da imagem é o −Y da quad
    if (float.IsNaN(chaoY)) { var jr = Object.FindFirstObjectByType<PipaVerse.Jogador>().transform; foreach (var h in Physics.RaycastAll(q.position + Vector3.up * 0.5f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore)) if (!h.transform.IsChildOf(jr) && (float.IsNaN(chaoY) || h.point.y > chaoY) && h.point.y < q.position.y + 0.02f) chaoY = h.point.y; log.Append($"chão (raio) y={chaoY:0.000} foto y={q.position.y:0.000} jogador y={jr.position.y:0.000}\n"); }
    float chao = chaoY;   // chão real do quarto (raio), não o pé do jogador
    string fase = t < 2.77f ? "pegar" : "segurar";
    var d0 = fase == "pegar" ? piorPegar : piorSeg;
    if (registrar) { Pior(d0, "punho_flex", fx); Pior(d0, "punho_lat", lt); Pior(d0, "torcao_total", tor); Pior(d0, "twist1", t1); Pior(d0, "twist2", t2); Pior(d0, "twist3", t3); Pior(d0, "cotovelo", cot);
      Pior(d0, "L_punho_flex", lfx); Pior(d0, "L_punho_lat", llt); Pior(d0, "L_cotovelo", lcot); Pior(d0, "atravessando", atravessando); Pior(d0, "braco_dentro_tronco_v", dentro);
      if (!d0.ContainsKey("braco_tronco_min_mm") || menor * 1000 < d0["braco_tronco_min_mm"]) d0["braco_tronco_min_mm"] = menor * 1000;
      if (!float.IsNaN(chao)) { float hc = (yMin - chao) * 1000; if (!d0.ContainsKey("mao_acima_chao_min_mm") || hc < d0["mao_acima_chao_min_mm"]) d0["mao_acima_chao_min_mm"] = hc; }
      if (fase == "segurar") { float up = Vector3.Dot(fotoCima, Vector3.up); if (!d0.ContainsKey("foto_cima_dot_min") || up < d0["foto_cima_dot_min"]) d0["foto_cima_dot_min"] = up; } }
    return $"t={t:0.00} {fase} punho flex={fx:0.0} lat={lt:0.0} torção={tor:0.0} twist1/2/3={t1:0.0}/{t2:0.0}/{t3:0.0} cotovelo={cot:0.0} | esq punho={lfx:0.0}/{llt:0.0} cot={lcot:0.0} | foto cima·Y={Vector3.Dot(fotoCima, Vector3.up):0.00} | atravessando={atravessando} {sb}| braço×tronco min={menor*1000:0.0}mm dentro={dentro} | mão−chão={(yMin-chao)*1000:0}mm | palma−osso={palmaCentro*1000:0}mm";
  }

  static string J(Dictionary<string, float> d) => "{" + string.Join(", ", d.Select(kv => $"\"{kv.Key}\": {kv.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}")) + "}";

  static void Tick() {
    double t = EditorApplication.timeSinceStartup - t0;
    if (Time.frameCount != ultimoQuadro) { ultimoQuadro = Time.frameCount;
      try { string m = Medir((float)t, true); if (Time.frameCount % 6 == 0) linhas.Add(m); } catch (System.Exception e) { linhas.Add("ERRO " + e.Message); } }
    if (k < FOTOS.Length && t > FOTOS[k].t) {
      vista = FOTOS[k].v; vistaAte = Time.frameCount + 2;
      ScreenCapture.CaptureScreenshot(DIR + FOTOS[k].n + ".png");
      try { linhas.Add("FOTO " + FOTOS[k].n + " (" + vista + "): " + Medir((float)t, false)); } catch (System.Exception e) { linhas.Add("ERRO " + e.Message); }
      k++;
    }
    if (t > FIM) {
      EditorApplication.update -= Tick; RenderPipelineManager.beginCameraRendering -= Antes; RenderPipelineManager.endCameraRendering -= Depois;
      System.IO.File.WriteAllText(DIR + "medidas_unity.txt", log + string.Join("\n", linhas) + "\n\nPIOR pegar: " + J(piorPegar) + "\nPIOR segurar: " + J(piorSeg) + "\n");
      System.IO.File.WriteAllText(DIR + "medidas_unity_pior.json", "{\n \"pegar\": " + J(piorPegar) + ",\n \"segurar\": " + J(piorSeg) + "\n}\n");
    }
  }
}
