// 24/11/2026 (P02 CONFIRMAÇÃO: tinta final t=0,5 já gravada; peças separadas — deck/funbox/ledge/bowl/quarter; volta da borda do bowl depois do recorte das frestas). Base: p02_tinta_iter.cs. (P02 iteração da tinta: para cada tinta da lista, aplica no Concreto_skate e nos MAT_Pista_* e mede as mesmas vistas; calçada separada por material). Base: p02_medir2.cs. (P02, critério do coordenador): no jogo, com o URP Lit normal, a pista tem o MESMO desvio de cor que a calçada de concreto
// da rua na mesma foto (|ΔR−B| ≤ 8, ao sol e na sombra), e a face em sombra do funbox ≥ 70% da luminância de uma parede de casa em sombra.
// SÓ em Play (setores). ARG = "prefixo". Para cada vista: teleporta, vira a câmera (ou câmera fixa alta CameraRig.retrato), espera,
// tira a foto, e lança uma GRADE de raios da câmera (64×32) pelos pixels: cada acerto é classificado por objeto/material
// (pista | calcada | parede_casa | outro), por luz (sol/sombra: raio até o sol bloqueado) e por orientação (horizontal/vertical),
// e acumula a cor do pixel da foto (sRGB). Log: tools/pedidos_2026-11-23/p02_pista_concreto/medidas/m2_<prefixo>.txt
// Fotos: production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/m2_<prefixo>_<vista>.png
using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement; using System.Reflection; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p02_pista_concreto/medidas/";
  struct V { public string n; public Vector3 p, alvo; public float hora, pitch, dist; public bool fixa; public Vector3 fixaAlvo; }
  static List<V> lista; static int i, etapa; static double t0, tE; static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static readonly BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static V Vi(string n, float px, float pz, float ax, float az, float h, float pitch, float dist) => new V { n = n, p = new Vector3(px, 1f, pz), alvo = new Vector3(ax, 0f, az), hora = h, pitch = pitch, dist = dist };
  static V Fx(string n, float px, float pz, Vector3 alvo, Vector3 frente, float dist, float h) => new V { n = n, p = new Vector3(px, 1f, pz), alvo = frente, fixaAlvo = alvo, hora = h, dist = dist, fixa = true };
  // t = mistura entre a tinta neutra (0) e a azulada de 17:37 (1); os MAT_Pista_* recebem o mesmo fator relativo
  static readonly float[] TS = { 0.5f };
  static readonly Color NEU = new Color(0.877f, 0.896f, 0.926f), AZ = new Color(0.80f, 1.00f, 1.35f);
  static int it; static string pre0;
  static void Tinta(float t) {
    var c = Color.Lerp(NEU, AZ, t); var f = new Color(c.r / NEU.r, c.g / NEU.g, c.b / NEU.b);
    void S(string p, Color b) { var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) return; var x = new Color(b.r * f.r, b.g * f.g, b.b * f.b, 1f); if (p.Contains("Concreto_skate")) x = new Color(c.r, c.g, c.b, 1f); m.SetColor("_BaseColor", x); m.SetColor("_Color", x); }
    S("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Concreto_skate.mat", c);
    const string R = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Materials/";
    S(R + "MAT_Pista_Piso.mat", new Color(0.87f, 0.87f, 0.87f)); S(R + "MAT_Pista_ConcretoLiso.mat", new Color(0.895f, 0.895f, 0.895f)); S(R + "MAT_Pista_ConcretoLateral.mat", new Color(0.88f, 0.88f, 0.88f));
    log.AppendLine($"######## TINTA t={t:F3}: Concreto_skate {c}, fator Reelo {f}");
  }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    lista = new List<V> {
      Vi("como_foto_12h", 664f, 84f, 660f, 104f, 12f, -0.28f, 5.5f),
      Vi("rua_norte_calcada", 655f, 116f, 655f, 128f, 12f, -0.25f, 5f),
      Vi("ledge1", 654f, 77f, 654f, 83f, 12f, -0.35f, 3.5f),
      Vi("ledge2", 672f, 106f, 678f, 106f, 12f, -0.35f, 3.5f),
      Vi("funbox_lado_sombra", 668f, 82f, 668f, 90f, 12f, -0.30f, 4f),
      Vi("bowl_borda_leste_como_P01", 672f, 108f, 657f, 106f, 9.8f, -0.30f, 5f),   // ângulo da foto do P01 (09:50, lado do bowl)
      Vi("bowl_borda_norte", 657f, 117f, 657f, 106f, 12f, -0.45f, 4f),
      Vi("bowl_borda_sul", 657f, 95f, 657f, 106f, 12f, -0.45f, 4f),
      Vi("bowl_borda_oeste", 644f, 106f, 657f, 106f, 12f, -0.45f, 4f),
      Vi("bowl_borda_leste", 670f, 106f, 657f, 106f, 12f, -0.45f, 4f) };   // câmera fixa a 30 m, 77,5 m da pista, 95 m da célula  // câmera fixa a 15 m, 82–88 m
    { var ga = ARG.Split(' '); string g = ga.Length > 1 ? ga[1] : "praca";   // um setor por vez (lei "carregar por partes")
      lista = lista.Where(v => g == "praca" ? !(v.n.StartsWith("reelo_") || v.n.StartsWith("longe")) : g == "longe" ? v.n.StartsWith("longe") : v.n == "reelo_" + g).ToList(); }
    i = 0; etapa = 0; it = 0; log.Clear(); log.AppendLine("P02 tinta_iter " + ARG + " " + System.DateTime.Now);
    // MODO LEVE (P10/T26 b20): streaming nível 0 e sem multidão/trânsito — não muda material, textura nem luz (a cor medida vale)
    int nv0 = PipaVerse.Mundo.StreamingSetores.Nivel; PipaVerse.Mundo.StreamingSetores.Nivel = 0; int nd = 0;
    foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
      if (mb != null && mb.enabled && (mb.GetType().Name == "MultidaoCidade" || mb.GetType().Name == "MultidaoGenies" || mb.GetType().Name == "TrafegoCidade")) { mb.enabled = false; nd++; }
    log.AppendLine($"modo leve: streaming nível {nv0}->0, {nd} componentes de multidão/trânsito desligados | {PipaVerse.Mundo.OrcamentoVideo.Estado} | Minimo={PipaVerse.Mundo.OrcamentoVideo.Minimo}");
    // PERFIL MÍNIMO (textura 1/4, render 60%) invalida a medida de COR e a foto final: não mede
    if (PipaVerse.Mundo.OrcamentoVideo.Minimo) { Fim("INVALIDO: perfil mínimo ativo (textura 1/4, render 60%) — medida de cor não feita"); return "perfil mínimo ativo: abortado"; }
    Tinta(TS[0]);
    Application.runInBackground = true; EditorApplication.isPaused = false;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "medir2 iniciado " + ARG + " (" + lista.Count + " vistas)";
  }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0; if (i >= lista.Count) { it++; if (it >= TS.Length) { Fim("ok"); return; } Tinta(TS[it]); i = 0; etapa = 0; }
    var v = lista[i]; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) { Fim("sem Jogador"); return; }
    var olhar = v.fixa ? -new Vector3(v.alvo.x, 0, v.alvo.z).normalized : new Vector3(v.alvo.x - v.p.x, 0, v.alvo.z - v.p.z).normalized;
    if (etapa == 0) {
      var sk = j.GetComponent<PipaVerse.Skate>(); if (sk != null && sk.Ativo) sk.Desmontar();
      j.Teleportar(v.p); j.facing = PipaVerse.Tri.YawDe(olhar); PipaVerse.CicloDiaNoite.DefinirHora(v.hora); etapa = 1; tE = t;
    } else if (etapa == 1) { Cam(olhar, v); Dlg(); if (t - tE > (i == 0 && it == 0 ? 40.0 : 15.0)) etapa = 2; }
    else if (etapa == 2) { Cam(olhar, v); Dlg(); EditorApplication.update -= Tick; Medir(v); }
  }
  static string Classe(RaycastHit h) {
    var c = h.collider; string n = c.name, mt = (PipaVerse.Mundo.ColisorSetor.NomeMaterial(c) ?? "");
    for (var t = c.transform; t != null; t = t.parent) { if (t.name == "Pista_skate") break; if (t.name.StartsWith("PF_pista_skate")) return "pista"; }
    if (n.StartsWith("Skate_ledge")) return "pista_ledge"; if (n.StartsWith("Skate_funbox")) return "pista_funbox"; if (n.StartsWith("Skate_bowl")) return "pista_bowl"; if (n.StartsWith("Skate_quarter")) return "pista_quarter";
    if (n.StartsWith("Skate_")) return "pista";
    if (n.StartsWith("Skate_ledge")) return "pista_ledge"; if (n.StartsWith("Skate_funbox")) return "pista_funbox"; if (n.StartsWith("Skate_bowl")) return "pista_bowl"; if (n.StartsWith("Skate_quarter")) return "pista_quarter";
    if (n.StartsWith("Skate_") || mt.StartsWith("Concreto_skate") || mt.StartsWith("MAT_Pista")) return "pista";
    var nl = n.ToLowerInvariant(); var ml = mt.ToLowerInvariant();
    if (nl.Contains("calcada") || ml.Contains("calcada") || nl.Contains("passeio") || ml.Contains("passeio")) return "calcada:" + (mt.Length > 0 ? mt : n);
    if (Mathf.Abs(h.normal.y) < 0.3f && (nl.Contains("casa") || nl.Contains("vila_") || nl.Contains("predio") || nl.Contains("fachada") || nl.Contains("parede") || nl.Contains("muro"))) return "parede_casa";
    return "outro";
  }
  struct Ac { public Color soma; public int n; public float dist; }
  static UnityEngine.Rendering.Universal.ScriptableRendererFeature ssao;
  static async void Medir(V v) {
    if (v.n.EndsWith("SEM_SSAO")) {
      foreach (var f in Resources.FindObjectsOfTypeAll<UnityEngine.Rendering.Universal.ScriptableRendererFeature>()) if (f.name == "SSAO" && f.isActive) { ssao = f; f.SetActive(false); }
      log.AppendLine("   SSAO desligado só nesta medida: " + (ssao != null));
      for (int k = 0; k < 10; k++) await System.Threading.Tasks.Task.Yield();
    }
    await System.Threading.Tasks.Task.Yield();
    var cam = Camera.main; var sol = RenderSettings.sun; var dirSol = sol != null ? -sol.transform.forward : Vector3.up;
    // raios ANTES da foto (mesmo quadro)
    int NX = 64, NY = 32; var amostras = new List<(int x, int y, string k, float d)>();
    for (int gy = 0; gy < NY; gy++) for (int gx = 0; gx < NX; gx++) {
      float sx = (gx + 0.5f) / NX * cam.pixelWidth, sy = (gy + 0.5f) / NY * cam.pixelHeight;
      if (!Physics.Raycast(cam.ScreenPointToRay(new Vector3(sx, sy, 0)), out var h, 300f, ~0, QueryTriggerInteraction.Ignore)) continue;
      if (h.collider.GetComponentInParent<PipaVerse.Jogador>()) continue;
      string k = Classe(h); if (k == "outro") continue;
      bool sombra = Vector3.Dot(h.normal, dirSol) <= 0.02f || Physics.Raycast(h.point + h.normal * 0.05f, dirSol, 400f, ~0, QueryTriggerInteraction.Ignore);
      string ori = Mathf.Abs(h.normal.y) > 0.7f ? "horiz" : "vert";
      amostras.Add(((int)sx, (int)sy, $"{k}|{(sombra ? "sombra" : "sol")}|{ori}", h.distance));
    }
    var tex = ScreenCapture.CaptureScreenshotAsTexture();
    System.IO.File.WriteAllBytes($"{FOTOS}cf_{ARG.Split(' ')[0]}_t{TS[it]:F3}_{v.n}.png", tex.EncodeToPNG());
    float fx = tex.width / (float)cam.pixelWidth, fy = tex.height / (float)cam.pixelHeight;
    var acc = new Dictionary<string, Ac>();
    foreach (var (x, y, k, dd) in amostras) {
      Color s = Color.black; int n = 0;
      for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) { s += tex.GetPixel(Mathf.Clamp((int)(x * fx) + dx, 0, tex.width - 1), Mathf.Clamp((int)(y * fy) + dy, 0, tex.height - 1)); n++; }
      var a = acc.TryGetValue(k, out var q) ? q : new Ac(); a.soma += s / n; a.n++; a.dist += dd; acc[k] = a;
    }
    bool p131 = false, m60 = false; for (int q = 0; q < SceneManager.sceneCount; q++) { var sc = SceneManager.GetSceneAt(q); if (!sc.isLoaded) continue; if (sc.name == "Perto_13_1") p131 = true; if (sc.name == "Medio_6_0") m60 = true; }
    var cp = cam.transform.position; float dCaixa = Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(Mathf.Clamp(cp.x, 648f, 700f), Mathf.Clamp(cp.z, 48f, 100f)));
    float dPista = Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(Mathf.Clamp(cp.x, 642f, 689f), Mathf.Clamp(cp.z, 73f, 117.5f)));
    log.AppendLine($"== {v.n} hora {PipaVerse.CicloDiaNoite.Hora:F2} câmera {cp} (altura {cp.y:F1} m) | câmera→pista {dPista:F1} m, →célula 13_1 {dCaixa:F1} m | Perto_13_1={p131} Medio_6_0={m60}");
    foreach (var kv in acc.OrderBy(k => k.Key)) {
      var c = kv.Value.soma / kv.Value.n; int R = Mathf.RoundToInt(c.r * 255), G = Mathf.RoundToInt(c.g * 255), B = Mathf.RoundToInt(c.b * 255);
      float lum = 0.2126f * R + 0.7152f * G + 0.0722f * B;
      log.AppendLine($"   {kv.Key,-40} n={kv.Value.n,4}  sRGB {R},{G},{B}  R−B {R - B,4}  lum {lum:F0}  dist {kv.Value.dist / kv.Value.n:F0} m");
    }
    Object.Destroy(tex);
    try { System.IO.File.WriteAllText(LOG + "cf_" + ARG.Split(' ')[0] + ".parcial.txt", log.ToString()); } catch { }
    if (ssao != null) { ssao.SetActive(true); ssao = null; }
    i++; etapa = 0; t0 = EditorApplication.timeSinceStartup; EditorApplication.update += Tick;
  }
  static void Dlg() { var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return;
    var d = typeof(PipaVerse.Jogo).GetField("dialogo", BF)?.GetValue(jogo) as PipaVerse.Demo.Dialogo; if (d != null && d.Ativo) d.Cancelar(); }
  static void Cam(Vector3 olhar, V v) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = typeof(PipaVerse.Jogo).GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null) return;
    if (v.fixa) { rig.retrato = (v.fixaAlvo, v.alvo, v.dist); return; }
    rig.retrato = null; rig.yaw = Mathf.Atan2(olhar.x, -olhar.z); rig.pitch = v.pitch; rig.distancia = v.dist; }
  static void Fim(string porque) {
    EditorApplication.update -= Tick;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo ? typeof(PipaVerse.Jogo).GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig : null; if (rig != null) rig.retrato = null;
    log.AppendLine("fim: " + porque); System.IO.File.WriteAllText(LOG + "cf_" + ARG.Split(' ')[0] + ".txt", log.ToString());
  }
}
