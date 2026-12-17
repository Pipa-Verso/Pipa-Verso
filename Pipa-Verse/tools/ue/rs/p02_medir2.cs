// 23/11/2026 (P02, critério do coordenador): no jogo, com o URP Lit normal, a pista tem o MESMO desvio de cor que a calçada de concreto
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
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    lista = new List<V> {
      Vi("como_foto_12h", 664f, 84f, 660f, 104f, 12f, -0.28f, 5.5f),          // enquadramento da foto do Eduardo (calçada e casas ao norte)
      Vi("como_foto_0830", 664f, 84f, 660f, 104f, 8.5f, -0.28f, 5.5f),
      Vi("como_foto_1730", 664f, 84f, 660f, 104f, 17.5f, -0.28f, 5.5f),
      Vi("funbox_lado_sombra", 668f, 82f, 668f, 90f, 12f, -0.30f, 4f),         // face sul do funbox (sombra ao meio-dia, sol vem do norte)
      Vi("funbox_lado_sol", 668f, 98f, 668f, 90f, 12f, -0.30f, 4f),            // pelo lado do sol: face norte iluminada
      Vi("rua_norte_calcada", 655f, 116f, 655f, 128f, 12f, -0.25f, 5f),         // pista + mureta + calçada e casas do outro lado da rua
      Vi("ledge1", 654f, 77f, 654f, 83f, 12f, -0.35f, 3.5f),
      Vi("quarter_leste", 677f, 100f, 686f, 100f, 12f, -0.25f, 4f),
      Vi("bowl", 657f, 97f, 657f, 106f, 12f, -0.45f, 4f),
      Vi("reelo_vila", 72f, -78f, 72f, -95f, 12f, -0.30f, 5f),
      Vi("reelo_laje", -60f, 231f, -76f, 231f, 12f, -0.30f, 5f),
      Vi("reelo_centro", 419f, 363f, 419f, 380f, 12f, -0.30f, 5f),
      Vi("longe_jogador_oeste_sul", 628f, -12f, 662f, 95f, 12f, -0.06f, 5.5f),  // altura do jogador, rua oeste, ~85 m da pista
      Vi("longe_jogador_norte", 700f, 178f, 668f, 100f, 12f, -0.06f, 5.5f),     // altura do jogador, rua norte-leste
      Vi("longe_jogador_campao", 760f, 60f, 668f, 95f, 12f, -0.06f, 5.5f),      // altura do jogador, campão
      Fx("longe_alto_oeste", 560f, 95f, new Vector3(665f, 15f, 95f), new Vector3(-1f, 0f, 0f), 105f, 12f) };  // câmera fixa a 15 m, 82–88 m
    i = 0; etapa = 0; log.Clear(); log.AppendLine("P02 medir2 " + ARG + " " + System.DateTime.Now);
    Application.runInBackground = true; EditorApplication.isPaused = false;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "medir2 iniciado " + ARG + " (" + lista.Count + " vistas)";
  }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0; if (i >= lista.Count) { Fim("ok"); return; }
    var v = lista[i]; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) { Fim("sem Jogador"); return; }
    var olhar = v.fixa ? -new Vector3(v.alvo.x, 0, v.alvo.z).normalized : new Vector3(v.alvo.x - v.p.x, 0, v.alvo.z - v.p.z).normalized;
    if (etapa == 0) {
      var sk = j.GetComponent<PipaVerse.Skate>(); if (sk != null && sk.Ativo) sk.Desmontar();
      j.Teleportar(v.p); j.facing = PipaVerse.Tri.YawDe(olhar); PipaVerse.CicloDiaNoite.DefinirHora(v.hora); etapa = 1; tE = t;
    } else if (etapa == 1) { Cam(olhar, v); Dlg(); if (t - tE > (i == 0 ? 25.0 : 16.0)) etapa = 2; }
    else if (etapa == 2) { Cam(olhar, v); Dlg(); EditorApplication.update -= Tick; Medir(v); }
  }
  static string Classe(RaycastHit h) {
    var c = h.collider; string n = c.name, mt = (PipaVerse.Mundo.ColisorSetor.NomeMaterial(c) ?? "");
    for (var t = c.transform; t != null; t = t.parent) { if (t.name == "Pista_skate" || t.name.StartsWith("PF_pista_skate")) return "pista"; }
    if (n.StartsWith("Skate_") || mt.StartsWith("Concreto_skate") || mt.StartsWith("MAT_Pista")) return "pista";
    var nl = n.ToLowerInvariant(); var ml = mt.ToLowerInvariant();
    if (nl.Contains("calcada") || ml.Contains("calcada") || nl.Contains("passeio") || ml.Contains("passeio")) return "calcada";
    if (Mathf.Abs(h.normal.y) < 0.3f && (nl.Contains("casa") || nl.Contains("vila_") || nl.Contains("predio") || nl.Contains("fachada") || nl.Contains("parede") || nl.Contains("muro"))) return "parede_casa";
    return "outro";
  }
  struct Ac { public Color soma; public int n; }
  static async void Medir(V v) {
    await System.Threading.Tasks.Task.Yield();
    var cam = Camera.main; var sol = RenderSettings.sun; var dirSol = sol != null ? -sol.transform.forward : Vector3.up;
    // raios ANTES da foto (mesmo quadro)
    int NX = 64, NY = 32; var amostras = new List<(int x, int y, string k)>();
    for (int gy = 0; gy < NY; gy++) for (int gx = 0; gx < NX; gx++) {
      float sx = (gx + 0.5f) / NX * cam.pixelWidth, sy = (gy + 0.5f) / NY * cam.pixelHeight;
      if (!Physics.Raycast(cam.ScreenPointToRay(new Vector3(sx, sy, 0)), out var h, 300f, ~0, QueryTriggerInteraction.Ignore)) continue;
      if (h.collider.GetComponentInParent<PipaVerse.Jogador>()) continue;
      string k = Classe(h); if (k == "outro") continue;
      bool sombra = Vector3.Dot(h.normal, dirSol) <= 0.02f || Physics.Raycast(h.point + h.normal * 0.05f, dirSol, 400f, ~0, QueryTriggerInteraction.Ignore);
      string ori = Mathf.Abs(h.normal.y) > 0.7f ? "horiz" : "vert";
      amostras.Add(((int)sx, (int)sy, $"{k}|{(sombra ? "sombra" : "sol")}|{ori}"));
    }
    var tex = ScreenCapture.CaptureScreenshotAsTexture();
    System.IO.File.WriteAllBytes($"{FOTOS}m2_{ARG}_{v.n}.png", tex.EncodeToPNG());
    float fx = tex.width / (float)cam.pixelWidth, fy = tex.height / (float)cam.pixelHeight;
    var acc = new Dictionary<string, Ac>();
    foreach (var (x, y, k) in amostras) {
      Color s = Color.black; int n = 0;
      for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) { s += tex.GetPixel(Mathf.Clamp((int)(x * fx) + dx, 0, tex.width - 1), Mathf.Clamp((int)(y * fy) + dy, 0, tex.height - 1)); n++; }
      var a = acc.TryGetValue(k, out var q) ? q : new Ac(); a.soma += s / n; a.n++; acc[k] = a;
    }
    bool p131 = false, m60 = false; for (int q = 0; q < SceneManager.sceneCount; q++) { var sc = SceneManager.GetSceneAt(q); if (!sc.isLoaded) continue; if (sc.name == "Perto_13_1") p131 = true; if (sc.name == "Medio_6_0") m60 = true; }
    var cp = cam.transform.position; float dCaixa = Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(Mathf.Clamp(cp.x, 648f, 700f), Mathf.Clamp(cp.z, 48f, 100f)));
    float dPista = Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(Mathf.Clamp(cp.x, 642f, 689f), Mathf.Clamp(cp.z, 73f, 117.5f)));
    log.AppendLine($"== {v.n} hora {PipaVerse.CicloDiaNoite.Hora:F2} câmera {cp} (altura {cp.y:F1} m) | câmera→pista {dPista:F1} m, →célula 13_1 {dCaixa:F1} m | Perto_13_1={p131} Medio_6_0={m60}");
    foreach (var kv in acc.OrderBy(k => k.Key)) {
      var c = kv.Value.soma / kv.Value.n; int R = Mathf.RoundToInt(c.r * 255), G = Mathf.RoundToInt(c.g * 255), B = Mathf.RoundToInt(c.b * 255);
      float lum = 0.2126f * R + 0.7152f * G + 0.0722f * B;
      log.AppendLine($"   {kv.Key,-28} n={kv.Value.n,4}  sRGB {R},{G},{B}  R−B {R - B,4}  lum {lum:F0}");
    }
    Object.Destroy(tex);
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
    log.AppendLine("fim: " + porque); System.IO.File.WriteAllText(LOG + "m2_" + ARG + ".txt", log.ToString());
  }
}
