// 23/11/2026 (P02b, piso da praça intertravado × terra do t10): fotos como o jogador vê (perto e longe) das pistas de skate e quadras + medição por raio do piso. SÓ em Play,
// cidade por setores, "Continuar sem gravar", mundo livre. ARG = prefixo das fotos ("antes" | "depois").
// Para cada tomada: teleporta o jogador, vira a câmera (CameraRig.yaw/pitch), espera o setor carregar e fotografa.
// Raios: em cada ponto mede o colisor mais alto (nome, y, material lido pela ColisorSetor) — piso de concreto em 0,12 e bowl fundo.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p02b_intertravado/";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p02b_intertravado/medidas/";
  struct Tomada { public string n; public Vector3 p; public Vector3 olhar; public float pitch, dist; }
  static List<Tomada> lista; static int i; static double t0, tEtapa; static int etapa;
  static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static Tomada T(string n, float x, float z, float ox, float oz, float pitch = 0.18f, float dist = 5.5f) => new Tomada { n = n, p = new Vector3(x, 1.0f, z), olhar = new Vector3(ox, 0, oz).normalized, pitch = pitch, dist = dist };
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(FOTOS); System.IO.Directory.CreateDirectory(LOG);
    lista = new List<Tomada> {
      T("aquecer", 666f, 62f, -0.5f, 1f, -0.30f, 3.5f),
      T("banco025_foto3", 666f, 62f, -0.5f, 1f, -0.30f, 3.5f),       // Banco_025 (661;70) + Canteiro_020, intertravado
      T("banco027_foto1", 681f, 63f, 0f, 1f, -0.30f, 4.5f),          // Banco_027 (681;70), faixa de terra
      T("quadra_norte", 881f, 121f, 0f, -1f, -0.25f, 5f),           // quadra de basquete vista do norte (entorno intertravado)
      T("praca_redonda", 667f, -13f, 0f, -1f, -0.30f, 5f),           // Praca_redonda_piso_canteiro (667;-26)
      T("praca_caminho_oeste", 640f, 30f, 1f, 0.2f, -0.25f, 5f),     // caminho da praça a oeste do campão
      T("faixa_terra_sul", 771f, -32f, 0f, 1f, -0.25f, 5f),
      T("pista_longe_campao_alto", 760f, 75f, -1f, 0.15f, -0.40f, 25f),   // câmera ~10 m de altura, ~83 m da célula 13_1 (anel Medio)
      T("pista_longe_campao_alto2", 768f, 100f, -1f, -0.05f, -0.45f, 25f) };
    PipaVerse.CicloDiaNoite.DefinirHora(12f);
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
    var pts = new (string, float, float)[] { ("banco027_terra", 681f, 66f), ("banco025_intertravado", 661f, 66f), ("praca_650_20", 650f, 22f),
      ("quadra_sul", 881f, 78f), ("pista_670_85", 670f, 85f), ("faixa_terra_771_m20", 771f, -20f) };
    foreach (var (n, x, z) in pts) {
      if (medidos.Contains(n) || new Vector2(x - perto.x, z - perto.z).magnitude > 60f) continue; medidos.Add(n);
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
