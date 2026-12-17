// agente X (setores) 05/11/2026 — EM PLAY, editor da CÓPIA PipaVerse-Web. Para cada vista: põe o jogador no ponto, vira a câmera
// do jogo, espera assentar e mede 90 quadros (UnityStats: batches, draw calls, setpass, triângulos, vértices, tempo de render) com
// os setores ligados (StreamingSetores normal) e desligados (todas as células com detalhe, versão distante escondida), e tira
// a foto do jogo (ScreenCapture, sem câmera nova). Saída: production/qa/evidence/setores-2026-11-05/.
using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using System.Text;
using UnityEditor; using UnityEngine; using PipaVerse.Mundo;
public static class Script {
  const string Saida = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/setores-2026-11-05/";
  static string PREFIXO = "play_";
  struct Vista { public string nome; public Vector3 pe; public float yaw, pitch, dist; }
  static List<Vista> vistas; static int iv, modo, fase; static double t0; static int quadros;
  static double sB, sD, sS, sT, sV, sR, sF; static List<float> assenta = new List<float>(); static StringBuilder sb; static SetorCidade[] cel; static StreamingSetores ss;
  public static string Run() {
    if (!Application.isPlaying) return "ERRO: precisa estar em Play";
    Directory.CreateDirectory(Saida);
    var arq = Saida + "X_vistas.txt"; if (File.Exists(arq)) PREFIXO = File.ReadAllLines(arq)[0].Trim();
    cel = Object.FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    var go = GameObject.Find("StreamingSetores"); ss = go != null ? go.GetComponent<StreamingSetores>() : null;
    vistas = new List<Vista>();
    float Chao(float x, float z) => Physics.Raycast(new Vector3(x, 400, z), Vector3.down, out var h, 800, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
    float Yaw(Vector3 de, Vector3 para) { var d = para - de; return Mathf.Atan2(d.x, -d.z); }   // yaw 0 = norte (−Z)
    var centro = new Vector3(371, 20, 371);
    var rua = new Vector3(4, 0, 62); rua.y = Chao(rua.x, rua.z);
    vistas.Add(new Vista { nome = "rua_vila_para_centro", pe = rua, yaw = Yaw(rua, centro), pitch = 0.05f, dist = 5.5f });
    // morro: ponto mais alto do chão da cidade (o mesmo critério do C2)
    Vector3 morro = Vector3.zero; float my = -1e9f;
    for (float x = -200; x <= 1000; x += 8) for (float z = -250; z <= 540; z += 8)
      if (Physics.Raycast(new Vector3(x, 400, z), Vector3.down, out var h, 800, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { var n = h.collider.name.ToLower(); if ((n.Contains("morro") || n.Contains("terreno") || n.Contains("colina") || n.Contains("chao")) && h.point.y > my) { my = h.point.y; morro = h.point; } }
    vistas.Add(new Vista { nome = "morro_para_cidade", pe = morro, yaw = Yaw(morro, new Vector3(400, 10, 200)), pitch = -0.25f, dist = 9f });
    // alto do Centro: telhado mais alto entre x 200..450, z 200..560
    Vector3 alto = Vector3.zero; float ay = -1e9f;
    for (float x = 200; x <= 450; x += 6) for (float z = 200; z <= 560; z += 6) { float y = Chao(x, z); if (y > ay && y < 150) { ay = y; alto = new Vector3(x, y, z); } }
    vistas.Add(new Vista { nome = "alto_centro_para_vila", pe = alto, yaw = Yaw(alto, new Vector3(0, 0, 0)), pitch = -0.3f, dist = 9f });
    vistas.Add(new Vista { nome = "alto_centro_para_praca", pe = alto, yaw = Yaw(alto, new Vector3(750, 0, 50)), pitch = -0.3f, dist = 9f });
    var lage = new Vector3(-80, 0, 280); lage.y = Chao(lage.x, lage.z);
    vistas.Add(new Vista { nome = "laje_nova_para_vila", pe = lage, yaw = Yaw(lage, new Vector3(0, 0, 0)), pitch = 0.02f, dist = 5.5f });
    sb = new StringBuilder();
    sb.AppendLine($"medição em Play, editor da cópia, {System.DateTime.Now:dd/MM HH:mm}; tela {Screen.width}x{Screen.height}; qualidade {QualitySettings.names[QualitySettings.GetQualityLevel()]}; lodBias {QualitySettings.lodBias}; células {cel.Length}; streaming {(ss != null)}");
    sb.AppendLine("vista | setores | batches | draw calls | setpass | triângulos mil | vértices mil | render ms (média) | quadro ms (média) | células com detalhe | assentar 4 s depois do teleporte: quadro p95/máx ms");
    iv = 0; modo = 0; fase = 0; t0 = EditorApplication.timeSinceStartup;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"medindo {vistas.Count} vistas × 2 modos; morro {morro}; alto {alto}";
  }
  static float P95() { var l = assenta.Skip(1).OrderBy(x => x).ToList(); return l.Count == 0 ? 0f : l[Mathf.Clamp((int)(l.Count * 0.95f), 0, l.Count - 1)]; }
  static void Modo(bool ligado) {
    if (ss != null) ss.enabled = ligado;
    if (!ligado) foreach (var s in cel) s.Mostrar(true, true);
    // ligado: quem troca é o StreamingSetores (6 células por 0,2 s), como no jogo — o p95/máx do assentar mede o custo da troca
  }
  static void Pose(Vista v) {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    j.Teleportar(v.pe + Vector3.up * 0.05f);
    rig.distancia = v.dist; rig.pitch = v.pitch; rig.yaw = v.yaw; rig.primeiraPessoa = false;
  }
  static void Tick() {
    if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
    double t = EditorApplication.timeSinceStartup - t0; var v = vistas[iv];
    if (fase == 0) { Pose(v); Modo(modo == 0); fase = 1; assenta.Clear(); t0 = EditorApplication.timeSinceStartup; return; }
    if (fase == 1) { Pose(v); assenta.Add(Time.unscaledDeltaTime * 1000f); if (t < 4.0) return; fase = 2; quadros = 0; sB = sD = sS = sT = sV = sR = sF = 0; return; }
    if (fase == 2) {
      sB += UnityStats.batches; sD += UnityStats.drawCalls; sS += UnityStats.setPassCalls; sT += UnityStats.triangles; sV += UnityStats.vertices; sR += UnityStats.renderTime * 1000.0; sF += UnityStats.frameTime * 1000.0;
      if (++quadros < 90) return;
      int perto = cel.Count(s => s.Perto); double n = quadros;
      sb.AppendLine(string.Format(CultureInfo.GetCultureInfo("pt-BR"), "{0} | {1} | {2:F0} | {3:F0} | {4:F0} | {5:F0} | {6:F0} | {7:F2} | {8:F2} | {9}/{10} | {11:F0}/{12:F0}", v.nome, modo == 0 ? "LIGADOS" : "desligados", sB / n, sD / n, sS / n, sT / n / 1000, sV / n / 1000, sR / n, sF / n, perto, cel.Length, P95(), assenta.Count > 1 ? assenta.Skip(1).Max() : 0f));
      ScreenCapture.CaptureScreenshot($"{Saida}{PREFIXO}{v.nome}_{(modo == 0 ? "setores" : "sem_setores")}.png");
      fase = 3; t0 = EditorApplication.timeSinceStartup; return;
    }
    if (fase == 3) { if (t < 1.0) return;
      if (modo == 0) { modo = 1; fase = 0; return; }
      modo = 0; iv++;
      if (iv >= vistas.Count) { if (ss != null) ss.enabled = true; File.WriteAllText($"{Saida}{PREFIXO}medidas.txt", sb.ToString()); EditorApplication.update -= Tick; return; }
      fase = 0; }
  }
}
