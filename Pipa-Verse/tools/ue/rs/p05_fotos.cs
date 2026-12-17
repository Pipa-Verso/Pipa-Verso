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
      T("o12g_Poste_RE_0509_perto", 529.64f, 1.15f, 385.55f, 526.64f, 385.55f, 0.42f, 3.5f),
      T("o12g_Poste_RE_0509_jogador", 537.64f, 1.15f, 385.55f, 526.64f, 385.55f, 0.16f, 5.5f),
      T("o12g_Poste_RE_0480_perto", 417.72f, 1.15f, 526.75f, 417.72f, 523.75f, 0.42f, 3.5f),
      T("o12g_Poste_RE_0480_jogador", 417.72f, 1.15f, 534.75f, 417.72f, 523.75f, 0.16f, 5.5f),
      T("o12g_Poste_RE_0576_perto", 426.63f, 1.15f, 361.62f, 426.12f, 364.58f, 0.42f, 3.5f),
      T("o12g_Poste_RE_0576_jogador", 427.97f, 1.15f, 353.74f, 426.12f, 364.58f, 0.16f, 5.5f),
      T("o12g_Poste_RE_0565_perto", 425.07f, 1.15f, 360.06f, 422.12f, 360.58f, 0.42f, 3.5f),
      T("o12g_Poste_RE_0565_jogador", 432.95f, 1.15f, 358.68f, 422.12f, 360.58f, 0.16f, 5.5f),
      T("caixa_Poste_44.001_perto", -83.39f, 7.00f, -20.02f, -77.39f, -20.02f, 0.42f, 3.5f),
      T("caixa_Poste_44.001_jogador", -88.39f, 7.00f, -20.02f, -77.39f, -20.02f, 0.16f, 5.5f),
      T("caixa_Poste_09_perto", -71.92f, 7.00f, 3.78f, -66.00f, 4.79f, 0.42f, 3.5f),
      T("caixa_Poste_09_jogador", -76.85f, 7.00f, 2.94f, -66.00f, 4.79f, 0.16f, 5.5f),
      T("caixa_Poste_33_perto", -49.06f, 1.02f, 60.39f, -49.08f, 57.39f, 0.42f, 3.5f),
      T("caixa_Poste_33_jogador", -49.00f, 1.02f, 68.39f, -49.08f, 57.39f, 0.16f, 5.5f),
      T("caixa_Poste_03_perto", 43.45f, 3.90f, 50.20f, 43.41f, 44.20f, 0.42f, 3.5f),
      T("caixa_Poste_03_jogador", 43.49f, 3.90f, 55.20f, 43.41f, 44.20f, 0.16f, 5.5f),
      T("caixa_Poste_21_perto", -61.00f, 10.00f, -47.21f, -55.00f, -47.21f, 0.42f, 3.5f),
      T("caixa_Poste_21_jogador", -66.00f, 10.00f, -47.21f, -55.00f, -47.21f, 0.16f, 5.5f),
      T("caixa_Poste_15_perto", -22.08f, 10.00f, -52.84f, -22.08f, -46.84f, 0.42f, 3.5f),
      T("caixa_Poste_15_jogador", -22.08f, 10.00f, -57.84f, -22.08f, -46.84f, 0.16f, 5.5f),
      T("caixa_Poste_39.001_perto", -27.16f, 10.00f, -52.42f, -27.16f, -46.42f, 0.42f, 3.5f),
      T("caixa_Poste_39.001_jogador", -27.16f, 10.00f, -57.42f, -27.16f, -46.42f, 0.16f, 5.5f),
      T("caixa_Poste_27_perto", 46.94f, 1.02f, 60.39f, 46.92f, 57.39f, 0.42f, 3.5f),
      T("caixa_Poste_27_jogador", 47.00f, 1.02f, 68.39f, 46.92f, 57.39f, 0.16f, 5.5f),
      T("caixa_Poste_50_perto", 44.43f, 10.00f, -78.84f, 44.43f, -72.84f, 0.42f, 3.5f),
      T("caixa_Poste_50_jogador", 44.43f, 10.00f, -83.84f, 44.43f, -72.84f, 0.16f, 5.5f),
      T("asfalto_Poste_rua_004_perto", 717.20f, 1.15f, 133.04f, 717.20f, 136.04f, 0.42f, 3.5f),
      T("asfalto_Poste_rua_004_jogador", 717.20f, 1.15f, 125.04f, 717.20f, 136.04f, 0.16f, 5.5f),
      T("asfalto_Poste_rua_003_perto", 687.45f, 1.15f, 133.19f, 687.45f, 136.19f, 0.42f, 3.5f),
      T("asfalto_Poste_rua_003_jogador", 687.45f, 1.15f, 125.19f, 687.45f, 136.19f, 0.16f, 5.5f),
      T("asfalto_Poste_rua_002_perto", 657.80f, 1.15f, 133.19f, 657.80f, 136.19f, 0.42f, 3.5f),
      T("asfalto_Poste_rua_002_jogador", 657.80f, 1.15f, 125.19f, 657.80f, 136.19f, 0.16f, 5.5f),
      T("asfalto_Poste_rua_005_perto", 746.85f, 1.15f, 133.65f, 746.85f, 137.18f, 0.42f, 3.5f),
      T("asfalto_Poste_rua_005_jogador", 746.85f, 1.15f, 126.18f, 746.85f, 137.18f, 0.16f, 5.5f),
      T("asfalto_Poste_rua_007_perto", 807.47f, 1.15f, 133.25f, 807.47f, 136.25f, 0.42f, 3.5f),
      T("asfalto_Poste_rua_007_jogador", 807.47f, 1.15f, 125.25f, 807.47f, 136.25f, 0.16f, 5.5f),
      T("asfalto_Poste_rua_010_perto", 896.51f, 1.15f, 133.12f, 896.51f, 136.12f, 0.42f, 3.5f),
      T("asfalto_Poste_rua_010_jogador", 896.51f, 1.15f, 125.12f, 896.51f, 136.12f, 0.16f, 5.5f),
      T("asfalto_Poste_056_perto", 480.81f, 1.15f, 477.65f, 480.81f, 472.88f, 0.42f, 3.5f),
      T("asfalto_Poste_056_jogador", 480.81f, 1.15f, 483.88f, 480.81f, 472.88f, 0.16f, 5.5f),
      T("centro_Poste_031_perto", 349.01f, 1.15f, 418.47f, 349.01f, 424.47f, 0.42f, 3.5f),
      T("centro_Poste_031_jogador", 349.01f, 1.15f, 413.47f, 349.01f, 424.47f, 0.16f, 5.5f),
      T("D_LN015_RE0403_perto", -78.69f, 6.55f, 320.07f, -77.54f, 317.24f, 0.42f, 3.5f),
      T("D_LN015_RE0403_jogador", -81.69f, 6.55f, 327.43f, -77.54f, 317.24f, 0.16f, 5.5f),
      T("D_RE0461_RE0561_perto", 486.20f, 1.15f, 403.11f, 486.20f, 406.86f, 0.42f, 3.5f),
      T("D_RE0461_RE0561_jogador", 486.20f, 1.15f, 395.86f, 486.20f, 406.86f, 0.16f, 5.5f),
      T("C_R1_RE0815_perto", -20.69f, 1.18f, 478.16f, -20.69f, 475.16f, 0.42f, 3.5f),
      T("C_R1_RE0815_jogador", -20.69f, 1.18f, 486.16f, -20.69f, 475.16f, 0.16f, 5.5f),
      T("E_Poste_rua_011_perto", 597.49f, 1.10f, -51.25f, 597.49f, -54.97f, 0.42f, 3.5f),
      T("E_Poste_rua_011_jogador", 597.49f, 1.10f, -43.97f, 597.49f, -54.97f, 0.16f, 5.5f),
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
    // poste mais perto do alvo e cabos carregados
    Transform melhor = null; float dm = 9e9f; int cabos = 0;
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      var n = mr.name; var p = mr.transform.position;
      if (new Vector2(p.x - tm.alvo.x, p.z - tm.alvo.z).magnitude > 30f) continue;
      if (n.StartsWith("Fios_") || n.StartsWith("Ramal_")) { cabos++; continue; }
      if (!n.StartsWith("Poste") && !(mr.transform.parent && mr.transform.parent.name.StartsWith("Poste"))) continue;
      var r = mr.transform; while (r.parent != null && r.parent.name.StartsWith("Poste")) r = r.parent;
      var d = new Vector2(r.position.x - tm.alvo.x, r.position.z - tm.alvo.z).magnitude; if (d < dm) { dm = d; melhor = r; }
    }
    log.AppendLine($"foto {ARG}_{tm.n}: jogador {pj:F2} | poste {(melhor ? melhor.name + " " + melhor.position.ToString("F2") : "NENHUM")} a {dm:F2} m do previsto | cabos carregados a 30 m: {cabos}");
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
