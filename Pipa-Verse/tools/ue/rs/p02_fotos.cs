// 23/11/2026 (P02): fotos como o jogador vê (perto e longe) das pistas de skate e quadras + medição por raio do piso. SÓ em Play,
// cidade por setores, "Continuar sem gravar", mundo livre. ARG = prefixo das fotos ("antes" | "depois").
// Para cada tomada: teleporta o jogador, vira a câmera (CameraRig.yaw/pitch), espera o setor carregar e fotografa.
// Raios: em cada ponto mede o colisor mais alto (nome, y, material lido pela ColisorSetor) — piso de concreto em 0,12 e bowl fundo.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p02_pista_concreto/medidas/";
  struct Tomada { public string n; public Vector3 p; public Vector3 olhar; public float pitch, dist; }
  static List<Tomada> lista; static int i; static double t0, tEtapa; static int etapa;
  static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static Tomada T(string n, float x, float z, float ox, float oz, float pitch = 0.18f, float dist = 5.5f) => new Tomada { n = n, p = new Vector3(x, 1.0f, z), olhar = new Vector3(ox, 0, oz).normalized, pitch = pitch, dist = dist };
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(FOTOS); System.IO.Directory.CreateDirectory(LOG);
    lista = new List<Tomada> {
      // Praça (Pista_skate: deck x 642..689, z 73..117,5; bowl centro 657,106)
      T("praca_perto_como_foto", 664f, 84f, -0.35f, 1f, -0.28f),      // mesmo enquadramento da foto: bowl à esquerda, quarter ao fundo
      T("praca_perto_chao", 670f, 86f, 1f, 0.4f, -0.55f, 4f),          // chão de perto (juntas)
      T("praca_perto_bowl", 657f, 97f, 0f, 1f, -0.45f, 5f),            // bowl de perto
      T("praca_longe_sul", 666f, 64f, 0f, 1f, -0.12f, 6f),             // 45 m ao sul
      T("praca_longe_leste", 715f, 96f, -1f, 0f, -0.10f, 6f),          // 50 m a leste
      // 3 pistas da Reelo (PF_pista_skate_*) e quadra de basquete da Praça
      T("vila_perto", 72f, -82f, 0f, -1f, -0.3f), T("vila_longe", 72f, -55f, 0f, -1f, -0.12f, 6f),
      T("laje_perto", -64f, 231f, -1f, 0f, -0.3f), T("laje_longe", -40f, 231f, -1f, 0f, -0.12f, 6f),
      T("centro_perto", 419f, 367f, 0f, 1f, -0.3f), T("centro_longe", 419f, 340f, 0f, 1f, -0.12f, 6f),
      T("quadra_perto", 881f, 86f, 0f, 1f, -0.3f), T("quadra_longe", 881f, 60f, 0f, 1f, -0.12f, 6f) };
    i = 0; etapa = 0; log.Clear(); log.AppendLine("P02 fotos " + ARG + " " + System.DateTime.Now);
    Application.runInBackground = true; EditorApplication.isPaused = false;
    medidos.Clear();
    t0 = EditorApplication.timeSinceStartup; tEtapa = 0;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "fotos iniciadas " + ARG + " (" + lista.Count + " tomadas)";
  }
  static readonly BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (i >= lista.Count) { Fim("ok"); return; }
    var tm = lista[i];
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) { Fim("sem Jogador"); return; }
    if (etapa == 0) {
      var sk = j.GetComponent<PipaVerse.Skate>(); if (sk != null && sk.Ativo) sk.Desmontar();
      var pd = j.GetComponent<PipaVerse.Pedalar>(); if (pd != null && pd.Ativo) pd.Desmontar();
      j.Teleportar(tm.p); j.facing = PipaVerse.Tri.YawDe(tm.olhar);
      etapa = 1; tEtapa = t;
    } else if (etapa == 1) {
      Cam(tm);
      Dlg(); if (t - tEtapa > (i == 0 ? 25.0 : 18.0)) { etapa = 2; tEtapa = t; }
    } else if (etapa == 2) {
      Cam(tm);
      ScreenCapture.CaptureScreenshot($"{FOTOS}{ARG}_{tm.n}.png");
      log.AppendLine($"foto {ARG}_{tm.n}: jogador {j.transform.position}"); Medir(j.transform.position);
      etapa = 3; tEtapa = t;
    } else if (etapa == 3 && t - tEtapa > 1.5) { i++; etapa = 0; }
  }
  static void Dlg() {   // fecha balão/diálogo da missão para a foto (como no db_modo_livre)
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return;
    var f = typeof(PipaVerse.Jogo).GetField("dialogo", BF); var d = f?.GetValue(jogo) as PipaVerse.Demo.Dialogo; if (d != null && d.Ativo) d.Cancelar(); }
  static void Cam(Tomada tm) {
    Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("rig", BF);
    var rig = f?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null) return;
    rig.yaw = Mathf.Atan2(tm.olhar.x, -tm.olhar.z); rig.pitch = tm.pitch; rig.distancia = tm.dist;
  }
  static HashSet<string> medidos = new HashSet<string>();
  static void Medir(Vector3 perto) {
    var pts = new (string, float, float)[] { ("praca_deck_meio", 670f, 85f), ("praca_deck_oeste", 646f, 80f), ("praca_deck_norte", 672f, 114f),
      ("praca_pe_funbox", 662.8f, 90f), ("praca_bowl_centro", 657f, 106f), ("praca_bowl_parede", 651.5f, 106f), ("praca_bowl_borda_fora", 648.0f, 106f),
      ("vila_centro", 72f, -92f), ("laje_centro", -74f, 231f), ("centro_centro", 419f, 377f), ("quadra_centro", 881f, 98f) };
    foreach (var (n, x, z) in pts) {
      if (medidos.Contains(n) || new Vector2(x - perto.x, z - perto.z).magnitude > 40f) continue; medidos.Add(n);
      var hs = Physics.RaycastAll(new Vector3(x, 8f, z), Vector3.down, 14f, ~0, QueryTriggerInteraction.Ignore)
        .Where(h => !h.collider.GetComponentInParent<PipaVerse.Jogador>()).OrderBy(h => h.distance).ToList();
      if (hs.Count == 0) { log.AppendLine($"raio {n} ({x},{z}): NADA (setor não carregado?)"); continue; }
      var h0 = hs[0];
      log.AppendLine($"raio {n} ({x},{z}): y={h0.point.y:F3} colisor={Caminho(h0.collider.transform)} mat={PipaVerse.Mundo.ColisorSetor.NomeMaterial(h0.collider)} | embaixo: " +
        string.Join("; ", hs.Skip(1).Take(3).Select(h => $"{h.collider.name} y={h.point.y:F3}")));
    }
  }
  static string Caminho(Transform t) { var s = t.name; for (int k = 0; k < 3 && t.parent != null; k++) { t = t.parent; s = t.name + "/" + s; } return s; }
  static void Fim(string porque) {
    EditorApplication.update -= Tick;
    log.AppendLine("fim: " + porque);
    System.IO.File.WriteAllText(LOG + ARG + "_fotos_log.txt", log.ToString());
  }
}
