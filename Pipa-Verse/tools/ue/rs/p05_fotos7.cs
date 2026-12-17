// 23/11/2026 (P05): fotos dos postes e fios no Play por setores (cidade, "Continuar sem gravar", mundo livre). ARG = prefixo.
// Gerado por tools/pedidos_2026-11-23/p05_postes_fios/gerar_fotos_cs.py. Duas tomadas por poste: de perto olhando a cruzeta e
// na altura do jogador. Em cada uma, registra o poste achado (nome/posição) e quantos cabos da rede estão carregados a até 30 m.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG0 = "@ARG@"; static string ARG => ARG0.Split('|')[0]; static string CEL => ARG0.Contains("|") ? ARG0.Split('|')[1] : "";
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
      T("luz_Poste_rua_004_pe", 717.90f, 1.15f, 132.10f, 716.70f, 127.60f, -0.1f, 3.2f),
      T("luz_Poste_rua_004_jogador", 716.70f, 1.15f, 136.60f, 716.70f, 127.60f, 0.12f, 5.0f),
      T("luz_Poste_rua_003_pe", 687.90f, 1.15f, 132.10f, 686.70f, 127.60f, -0.1f, 3.2f),
      T("luz_Poste_rua_003_jogador", 686.70f, 1.15f, 136.60f, 686.70f, 127.60f, 0.12f, 5.0f),
      T("luz_Poste_rua_002_pe", 657.90f, 1.15f, 132.10f, 656.70f, 127.60f, -0.1f, 3.2f),
      T("luz_Poste_rua_002_jogador", 656.70f, 1.15f, 136.60f, 656.70f, 127.60f, 0.12f, 5.0f),
      T("luz_Poste_rua_005_pe", 747.90f, 1.15f, 132.10f, 746.70f, 127.60f, -0.1f, 3.2f),
      T("luz_Poste_rua_005_jogador", 746.70f, 1.15f, 136.60f, 746.70f, 127.60f, 0.12f, 5.0f),
      T("luz_Poste_rua_007_pe", 807.90f, 1.15f, 132.10f, 806.70f, 127.60f, -0.1f, 3.2f),
      T("luz_Poste_rua_007_jogador", 806.70f, 1.15f, 136.60f, 806.70f, 127.60f, 0.12f, 5.0f),
      T("luz_Poste_rua_010_pe", 897.90f, 1.15f, 132.10f, 896.70f, 127.60f, -0.1f, 3.2f),
      T("luz_Poste_rua_010_jogador", 896.70f, 1.15f, 136.60f, 896.70f, 127.60f, 0.12f, 5.0f),
      T("luz_Poste_056_pe", 479.50f, 1.15f, 475.38f, 478.31f, 470.88f, -0.1f, 3.2f),
      T("luz_Poste_056_jogador", 478.31f, 1.15f, 479.88f, 478.31f, 470.88f, 0.12f, 5.0f),
    };
    if (CEL != "") lista = lista.Where(x => $"{Mathf.FloorToInt(x.alvo.x / 50f)}_{Mathf.FloorToInt(x.alvo.z / 50f)}" == CEL).ToList();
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
    } else if (etapa == 1) { Cam(olhar, tm); Dlg(); if (t - tEtapa > (i == 0 ? 40.0 : 16.0)) { etapa = 2; tEtapa = t; } }
    else if (etapa == 2) {
      Cam(olhar, tm); ScreenCapture.CaptureScreenshot($"{FOTOS}{ARG}_{tm.n}.png");
      Medir(tm, j.transform.position); etapa = 3; tEtapa = t;
    } else if (etapa == 3 && t - tEtapa > 1.5) { i++; etapa = 0; }
  }
  static void Medir(Tomada tm, Vector3 pj) {
    // poste pelo NOME (parte final do nome da tomada) e cabos da rede cujo desenho passa a até 30 m (bounds do renderer)
    string nome = tm.n; foreach (var pre in new[] { "luz_", "I_", "caixa_", "religado_", "o12g_", "asfalto_", "centro_", "E_" }) if (nome.StartsWith(pre)) nome = nome.Substring(pre.Length);
    foreach (var suf in new[] { "_baixo", "_jogador", "_perto" }) if (nome.EndsWith(suf)) nome = nome.Substring(0, nome.Length - suf.Length);
    Transform achado = null; float dm = 9e9f; int cabos = 0;
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
      if (t.name != nome) continue; var d = new Vector2(t.position.x - tm.alvo.x, t.position.z - tm.alvo.z).magnitude; if (d < dm) { dm = d; achado = t; } }
    var c2 = new Vector2(tm.alvo.x, tm.alvo.z);
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (!(mr.name.StartsWith("Fios_") || mr.name.StartsWith("Ramal_"))) continue;
      var b = mr.bounds; var q = new Vector2(Mathf.Clamp(c2.x, b.min.x, b.max.x), Mathf.Clamp(c2.y, b.min.z, b.max.z));
      if ((q - c2).magnitude < 30f) cabos++; }
    string pe = "";
    if (achado) { var hs = Physics.RaycastAll(achado.position + Vector3.up * 2f + new Vector3(0.35f, 0, 0.35f), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(achado) && !h.collider.name.StartsWith(achado.name)).OrderBy(h => h.distance).ToList();
      pe = hs.Count > 0 ? $" | chão {hs[0].collider.name} y={hs[0].point.y:F3}, pé y={achado.position.y:F3}, diferença={(achado.position.y - hs[0].point.y) * 100f:F1} cm, ligado={achado.gameObject.activeInHierarchy}" : " | chão: nada"; }
    log.AppendLine($"foto {ARG}_{tm.n}: jogador {pj:F2} | {nome}: {(achado ? achado.position.ToString("F2") + $" ({dm:F2} m do previsto)" : "não carregado/sem esse nome")} | cabos da rede carregados a 30 m: {cabos}{pe}");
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
  static void Fim(string porque) { EditorApplication.update -= Tick; log.AppendLine("fim: " + porque); System.IO.File.WriteAllText(LOG + ARG + (CEL != "" ? "_" + CEL : "") + "_fotos_log.txt", log.ToString()); }
}
