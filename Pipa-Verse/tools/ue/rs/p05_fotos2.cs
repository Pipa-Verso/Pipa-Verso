// 23/11/2026 (P05): fotos dos postes e fios no Play por setores (cidade, "Continuar sem gravar", mundo livre). ARG = prefixo.
// Gerado por tools/pedidos_2026-11-23/p05_postes_fios/gerar_fotos_cs.py. Duas tomadas por poste: de perto olhando a cruzeta e
// na altura do jogador. Em cada uma, registra o poste achado (nome/posição) e quantos cabos da rede estão carregados a até 30 m.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p05_postes_fios/";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/medidas/";
  struct Tomada { public string n; public Vector3 p, alvo; public float pitch, dist; }
  static List<Tomada> lista; static int i, etapa; static double t0, tEtapa;
  static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static Tomada T(string n, float x, float y, float z, float ax, float az, float pitch, float dist) => new Tomada { n = n, p = new Vector3(x, y, z), alvo = new Vector3(ax, y, az), pitch = pitch, dist = dist };
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(FOTOS); System.IO.Directory.CreateDirectory(LOG);
    lista = new List<Tomada> {
      T("caixa_Poste_44.001_baixo", -70.94f, 7.00f, -20.79f, -77.39f, -20.02f, 0.55f, 2.5f),
      T("caixa_Poste_44.001_jogador", -65.48f, 7.00f, -21.44f, -77.39f, -20.02f, 0.22f, 5.0f),
      T("caixa_Poste_09_baixo", -59.50f, 7.00f, 4.84f, -66.00f, 4.79f, 0.55f, 2.5f),
      T("caixa_Poste_09_jogador", -54.00f, 7.00f, 4.88f, -66.00f, 4.79f, 0.22f, 5.0f),
      T("caixa_Poste_33_baixo", -42.58f, 1.02f, 57.39f, -49.08f, 57.39f, 0.55f, 2.5f),
      T("caixa_Poste_33_jogador", -37.08f, 1.02f, 57.39f, -49.08f, 57.39f, 0.22f, 5.0f),
      T("caixa_Poste_03_baixo", 47.36f, 3.90f, 39.03f, 43.41f, 44.20f, 0.55f, 2.5f),
      T("caixa_Poste_03_jogador", 50.69f, 3.90f, 34.66f, 43.41f, 44.20f, 0.22f, 5.0f),
      T("caixa_Poste_21_baixo", -55.06f, 10.00f, -40.71f, -55.00f, -47.21f, 0.55f, 2.5f),
      T("caixa_Poste_21_jogador", -55.10f, 10.00f, -35.21f, -55.00f, -47.21f, 0.22f, 5.0f),
      T("caixa_Poste_15_baixo", -19.83f, 10.00f, -52.93f, -22.08f, -46.84f, 0.55f, 2.5f),
      T("caixa_Poste_15_jogador", -17.93f, 10.00f, -58.10f, -22.08f, -46.84f, 0.22f, 5.0f),
      T("caixa_Poste_39.001_baixo", -20.67f, 10.00f, -46.34f, -27.16f, -46.42f, 0.55f, 2.5f),
      T("caixa_Poste_39.001_jogador", -15.17f, 10.00f, -46.27f, -27.16f, -46.42f, 0.22f, 5.0f),
      T("caixa_Poste_50_baixo", 38.21f, 10.00f, -70.98f, 44.43f, -72.84f, 0.55f, 2.5f),
      T("caixa_Poste_50_jogador", 32.94f, 10.00f, -69.40f, 44.43f, -72.84f, 0.22f, 5.0f),
      T("centro_Poste_031_baixo", 355.51f, 1.15f, 424.47f, 349.01f, 424.47f, 0.55f, 2.5f),
      T("centro_Poste_031_jogador", 361.01f, 1.15f, 424.47f, 349.01f, 424.47f, 0.22f, 5.0f),
      T("religado_PosteEnergia_LN_020_baixo", -46.73f, 7.40f, 336.77f, -40.43f, 338.39f, 0.55f, 2.5f),
      T("religado_PosteEnergia_LN_020_jogador", -52.06f, 7.40f, 335.40f, -40.43f, 338.39f, 0.22f, 5.0f),
      T("religado_PosteEnergia_LN_016_baixo", -86.92f, 6.18f, 313.11f, -81.56f, 316.80f, 0.55f, 2.5f),
      T("religado_PosteEnergia_LN_016_jogador", -91.45f, 6.18f, 310.00f, -81.56f, 316.80f, 0.22f, 5.0f),
      T("religado_PosteEnergia_LN_015_baixo", -74.94f, 7.32f, 319.89f, -69.08f, 322.71f, 0.55f, 2.5f),
      T("religado_PosteEnergia_LN_015_jogador", -79.89f, 7.32f, 317.50f, -69.08f, 322.71f, 0.22f, 5.0f),
      T("religado_PosteEnergia_LN_022_baixo", -80.33f, 5.95f, 326.02f, -86.13f, 323.09f, 0.55f, 2.5f),
      T("religado_PosteEnergia_LN_022_jogador", -75.42f, 5.95f, 328.50f, -86.13f, 323.09f, 0.22f, 5.0f),
      T("religado_PosteEnergia_LN_024_baixo", -112.39f, 1.30f, 274.61f, -112.75f, 268.12f, 0.55f, 2.5f),
      T("religado_PosteEnergia_LN_024_jogador", -112.08f, 1.30f, 280.10f, -112.75f, 268.12f, 0.22f, 5.0f),
      T("religado_Poste_28_baixo", 30.39f, 1.06f, 50.88f, 31.96f, 57.19f, 0.55f, 2.5f),
      T("religado_Poste_28_jogador", 29.07f, 1.06f, 45.54f, 31.96f, 57.19f, 0.22f, 5.0f),
      T("religado_Poste_27_baixo", 53.42f, 1.06f, 57.39f, 46.92f, 57.39f, 0.55f, 2.5f),
      T("religado_Poste_27_jogador", 58.92f, 1.06f, 57.38f, 46.92f, 57.39f, 0.22f, 5.0f),
      T("religado_Poste_25_baixo", 73.46f, 1.06f, 57.13f, 79.96f, 57.19f, 0.55f, 2.5f),
      T("religado_Poste_25_jogador", 67.96f, 1.06f, 57.09f, 79.96f, 57.19f, 0.22f, 5.0f),
      T("D_LN015_RE0403_baixo", -82.69f, 6.55f, 313.28f, -77.54f, 317.24f, 0.55f, 2.5f),
      T("D_LN015_RE0403_jogador", -87.05f, 6.55f, 309.93f, -77.54f, 317.24f, 0.22f, 5.0f),
      T("D_RE0461_RE0561_baixo", 483.02f, 1.15f, 401.19f, 486.20f, 406.86f, 0.55f, 2.5f),
      T("D_RE0461_RE0561_jogador", 480.32f, 1.15f, 396.40f, 486.20f, 406.86f, 0.22f, 5.0f),
    };
    i = 0; etapa = 0; log.Clear(); log.AppendLine("P05 fotos " + ARG + " " + System.DateTime.Now);
    Application.runInBackground = true; EditorApplication.isPaused = false;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "fotos iniciadas " + ARG + " (" + lista.Count + " tomadas)";
  }
  static readonly BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (i >= lista.Count) { Fim("ok"); return; }
    var tm = lista[i]; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) { Fim("sem Jogador"); return; }
    var olhar = tm.alvo - tm.p; olhar.y = 0; olhar.Normalize();
    if (etapa == 0) {
      var sk = j.GetComponent<PipaVerse.Skate>(); if (sk != null && sk.Ativo) sk.Desmontar();
      var pd = j.GetComponent<PipaVerse.Pedalar>(); if (pd != null && pd.Ativo) pd.Desmontar();
      j.Teleportar(tm.p); j.facing = PipaVerse.Tri.YawDe(olhar); etapa = 1; tEtapa = t;
    } else if (etapa == 1) { Cam(olhar, tm); Dlg(); if (t - tEtapa > (i == 0 ? 25.0 : 16.0)) { etapa = 2; tEtapa = t; } }
    else if (etapa == 2) {
      Cam(olhar, tm); ScreenCapture.CaptureScreenshot($"{FOTOS}{ARG}_{tm.n}.png");
      Medir(tm, j.transform.position); etapa = 3; tEtapa = t;
    } else if (etapa == 3 && t - tEtapa > 1.5) { i++; etapa = 0; }
  }
  static void Medir(Tomada tm, Vector3 pj) {
    // poste pelo NOME (parte final do nome da tomada) e cabos da rede cujo desenho passa a até 30 m (bounds do renderer)
    string nome = tm.n; foreach (var pre in new[] { "caixa_", "religado_", "o12g_", "asfalto_", "centro_", "E_" }) if (nome.StartsWith(pre)) nome = nome.Substring(pre.Length);
    foreach (var suf in new[] { "_baixo", "_jogador", "_perto" }) if (nome.EndsWith(suf)) nome = nome.Substring(0, nome.Length - suf.Length);
    Transform achado = null; float dm = 9e9f; int cabos = 0;
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
      if (t.name != nome) continue; var d = new Vector2(t.position.x - tm.alvo.x, t.position.z - tm.alvo.z).magnitude; if (d < dm) { dm = d; achado = t; } }
    var c2 = new Vector2(tm.alvo.x, tm.alvo.z);
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (!(mr.name.StartsWith("Fios_") || mr.name.StartsWith("Ramal_"))) continue;
      var b = mr.bounds; var q = new Vector2(Mathf.Clamp(c2.x, b.min.x, b.max.x), Mathf.Clamp(c2.y, b.min.z, b.max.z));
      if ((q - c2).magnitude < 30f) cabos++; }
    log.AppendLine($"foto {ARG}_{tm.n}: jogador {pj:F2} | {nome}: {(achado ? achado.position.ToString("F2") + $" ({dm:F2} m do previsto)" : "não carregado/sem esse nome")} | cabos da rede carregados a 30 m: {cabos}");
  }
  static void Dlg() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return;
    var f = typeof(PipaVerse.Jogo).GetField("dialogo", BF); var d = f?.GetValue(jogo) as PipaVerse.Demo.Dialogo; if (d != null && d.Ativo) d.Cancelar(); }
  static void Cam(Vector3 olhar, Tomada tm) {
    Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("rig", BF);
    var rig = f?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null) return;
    rig.yaw = Mathf.Atan2(olhar.x, -olhar.z); rig.pitch = tm.pitch; rig.distancia = tm.dist;
  }
  static void Fim(string porque) { EditorApplication.update -= Tick; log.AppendLine("fim: " + porque); System.IO.File.WriteAllText(LOG + ARG + "_fotos_log.txt", log.ToString()); }
}
