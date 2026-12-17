// 23/11/2026 (P02 LONGE ≥75 m com câmera fixa CameraRig.retrato — sem colisão, olhando a pista do alto; "dist" > 50 = câmera fixa). (P02 cor de CADA obstáculo, 2ª reprovação: caixote marrom, funbox preto). Base: p02_cor.cs. (P02 cor do concreto, reprovação do coordenador: "piso bege-alaranjado, ainda parece terra"). SÓ em Play (setores).
// ARG = "prefixo tinta" — tinta = "r,g,b" (_BaseColor do Concreto_skate durante o teste; "orig" = não mexe).
// No enquadramento da foto do Eduardo (jogador 664;84 olhando NNO), às 12:00 e às 17:30, e de longe (≥75 m, campão sudeste) às 12:00:
//  - foto como o jogador vê (production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/cor_<prefixo>_<vista>.png);
//  - cor na TELA (sRGB 0–255, média 9×9 px) no ponto do piso (670;0,12;85), num ponto do piso de sombra do funbox, na calçada da rua
//    (referência cinza) e no quarter; grava em tools/pedidos_2026-11-23/p02_pista_concreto/medidas/cor_<prefixo>.txt.
// Restaura a tinta original do material no fim (a escolhida é gravada fora do Play pelo p02_cor_aplicar.cs).
using UnityEngine; using UnityEditor; using System.Reflection; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p02_pista_concreto/medidas/";
  static string pre; static Color? tinta; static Color tintaOrig; static Material mat;
  struct V { public string n; public Vector3 p, alvo; public float hora, pitch, dist; }
  static List<V> lista; static int i, etapa; static double t0, tE; static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static readonly BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static (string n, Vector3 p)[] PTS = { ("piso_sol_670_85", new Vector3(670f, 0.12f, 85f)), ("piso_664_92", new Vector3(664f, 0.12f, 92f)),
    ("piso_656_95", new Vector3(656f, 0.12f, 95f)), ("calcada_rua_norte", new Vector3(640f, 0.17f, 121f)), ("quarter_sul_face", new Vector3(655f, 0.9f, 77.6f)) };
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    var a = ARG.Split(' '); pre = a[0]; tinta = null;
    if (a.Length > 1 && a[1] != "orig") { var c = a[1].Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); tinta = new Color(c[0], c[1], c[2], 1); }
    mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Concreto_skate.mat");
    tintaOrig = mat.GetColor("_BaseColor"); if (tinta.HasValue) { mat.SetColor("_BaseColor", tinta.Value); mat.SetColor("_Color", tinta.Value); }
    var alvo = new Vector3(670f, 0.12f, 92f);
    lista = new List<V> {
      new V { n = "longe_leste_campao", p = new Vector3(790f, 1f, 75f), alvo = new Vector3(125f, 0f, -20f), hora = 12f, pitch = 0f, dist = 126.6f },
      new V { n = "longe_sul", p = new Vector3(660f, 1f, -35f), alvo = new Vector3(-5f, 0f, -130f), hora = 12f, pitch = 0f, dist = 130.1f },
      new V { n = "longe_leste_campao_1730", p = new Vector3(790f, 1f, 75f), alvo = new Vector3(125f, 0f, -20f), hora = 17.5f, pitch = 0f, dist = 126.6f } };
    PTS = new (string, Vector3)[] {
      ("funbox_topo", new Vector3(668f, 0.92f, 90f)), ("funbox_rampa_leste", new Vector3(672.2f, 0.52f, 90f)), ("funbox_rampa_oeste", new Vector3(663.8f, 0.52f, 90f)),
      ("funbox_lado_sul", new Vector3(668f, 0.5f, 87.99f)), ("ledge1_topo", new Vector3(653f, 0.6f, 83f)), ("ledge1_lado_sul", new Vector3(654f, 0.35f, 82.69f)),
      ("ledge2_topo", new Vector3(678f, 0.6f, 105f)), ("ledge2_lado_oeste", new Vector3(677.69f, 0.35f, 106f)),
      ("quarter_sul_curva", new Vector3(640f, 0.5f, 75.8f)), ("quarter_leste_curva", new Vector3(686f, 0.5f, 100f)),
      ("bowl_fundo", new Vector3(657f, -1.9f, 106f)), ("bowl_parede_norte", new Vector3(657f, -1.0f, 111.5f)), ("plataforma_topo", new Vector3(649f, 0.69f, 79.5f)),
      ("piso_670_85", new Vector3(670f, 0.12f, 85f)), ("piso_656_95", new Vector3(656f, 0.12f, 95f)) };
    i = 0; etapa = 0; log.Clear(); log.AppendLine($"P02 cor {pre} tinta={(tinta.HasValue ? tinta.Value.ToString() : "orig")} (orig {tintaOrig}) {System.DateTime.Now}");
    Application.runInBackground = true; EditorApplication.isPaused = false;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "cor iniciado " + ARG;
  }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0; if (i >= lista.Count) { Fim("ok"); return; }
    var v = lista[i]; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) { Fim("sem Jogador"); return; }
    var olhar = v.dist > 50f ? new Vector3(-v.alvo.x, 0, -v.alvo.z).normalized : new Vector3(v.alvo.x - v.p.x, 0, v.alvo.z - v.p.z).normalized;
    if (etapa == 0) {
      j.Teleportar(v.p);
      j.facing = PipaVerse.Tri.YawDe(olhar); PipaVerse.CicloDiaNoite.DefinirHora(v.hora); etapa = 1; tE = t;
    } else if (etapa == 1) { Cam(olhar, v); Dlg(); if (t - tE > (i == 0 ? 25.0 : 15.0)) etapa = 2; }
    else if (etapa == 2) { Cam(olhar, v); Dlg(); EditorApplication.update -= Tick; Medir(v); }
  }
  static async void Medir(V v) {
    await System.Threading.Tasks.Task.Yield();
    var tex = ScreenCapture.CaptureScreenshotAsTexture();
    System.IO.File.WriteAllBytes($"{FOTOS}cor_{pre}_{v.n}.png", tex.EncodeToPNG());
    bool p131 = false, m60 = false; for (int q = 0; q < UnityEngine.SceneManagement.SceneManager.sceneCount; q++) { var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(q); if (!sc.isLoaded) continue; if (sc.name == "Perto_13_1") p131 = true; if (sc.name == "Medio_6_0") m60 = true; }
    var cc = Camera.main.transform.position; float dCx = Vector2.Distance(new Vector2(cc.x, cc.z), new Vector2(Mathf.Clamp(cc.x, 648f, 700f), Mathf.Clamp(cc.z, 48f, 100f)));
    log.AppendLine($"   cenas: Perto_13_1 carregada={p131} Medio_6_0 carregada={m60} | câmera→caixa da célula 13_1 = {dCx:F1} m, câmera→(670;85) = {Vector3.Distance(cc, new Vector3(670f, 0.12f, 85f)):F1} m");
    var cam = Camera.main; log.AppendLine($"== {v.n} hora {PipaVerse.CicloDiaNoite.Hora:F2} câmera {cam.transform.position} | tela {tex.width}x{tex.height}");
    foreach (var (n, p) in PTS) {
      var s = cam.WorldToScreenPoint(p);
      if (s.z <= 0 || s.x < 5 || s.y < 5 || s.x > tex.width - 5 || s.y > tex.height - 5) { log.AppendLine($"   {n}: fora da tela"); continue; }
      // quem está na frente nesse pixel (raio da câmera contra colisores) — para não medir outra coisa
      var ray = cam.ScreenPointToRay(s); string quem = Physics.Raycast(ray, out var h, 400f, ~0, QueryTriggerInteraction.Ignore) ? $"{h.collider.name} a {h.distance:F1} m" : "nada";
      Color soma = Color.black; int k = 0;
      for (int dx = -4; dx <= 4; dx++) for (int dy = -4; dy <= 4; dy++) { soma += tex.GetPixel((int)s.x + dx, (int)s.y + dy); k++; }
      var c = soma / k; int R = Mathf.RoundToInt(c.r * 255), G = Mathf.RoundToInt(c.g * 255), B = Mathf.RoundToInt(c.b * 255);
      log.AppendLine($"   {n}: sRGB {R},{G},{B} (R−B {R - B}) px ({s.x:F0},{s.y:F0}) | raio: {quem}");
    }
    Object.Destroy(tex);
    i++; etapa = 0; t0 = EditorApplication.timeSinceStartup; tE = 0; EditorApplication.update += Tick;
  }
  static void Dlg() { var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return;
    var d = typeof(PipaVerse.Jogo).GetField("dialogo", BF)?.GetValue(jogo) as PipaVerse.Demo.Dialogo; if (d != null && d.Ativo) d.Cancelar(); }
  static void Cam(Vector3 olhar, V v) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = typeof(PipaVerse.Jogo).GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null) return;
    if (v.dist > 50f) { rig.retrato = (new Vector3(665f, 15f, 95f), v.alvo.normalized, v.dist); return; }   // câmera a 15 m de altura (por cima das árvores), olhando na horizontal: a pista fica ~7° abaixo do centro
    rig.retrato = null; rig.yaw = Mathf.Atan2(olhar.x, -olhar.z); rig.pitch = v.pitch; rig.distancia = v.dist; }
  static void Fim(string porque) {
    EditorApplication.update -= Tick;
    { var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo ? typeof(PipaVerse.Jogo).GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig : null; if (rig != null) rig.retrato = null; }
    if (mat != null) { mat.SetColor("_BaseColor", tintaOrig); mat.SetColor("_Color", tintaOrig); }
    log.AppendLine("fim: " + porque + " (tinta original restaurada)"); System.IO.File.WriteAllText(LOG + "cor_" + pre + ".txt", log.ToString());
  }
}
