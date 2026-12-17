// 23/11/2026 (P02, prova de LONGE na distância da cena Medio): SÓ em Play por setores. Para cada posição candidata (vista aberta, a mais
// de 75 m da caixa da célula 13_1 = fora do anel PERTO no campo de visão e dentro do MÉDIO até 110–170 m):
//  - teleporta, vira a câmera para a pista, espera os setores trocarem;
//  - LOG: Perto_13_1 carregada? Medio_6_0 carregada? distância câmera→pista;
//  - raio da câmera até (670; 0,12; 85) contra as MALHAS visíveis (renderers, não colisores — a cena Medio não tem colisor):
//    primeiro renderer atingido, material e y; e raio vertical em (670;85) e no centro do bowl (657;106): renderer mais alto e y;
//  - foto como o jogador vê: production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/geracao_p05_praca_medio_<nome>.png
using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement; using System.Reflection; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p02_pista_concreto/";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p02_pista_concreto/medidas/medio_geracao_p05_log.txt";
  struct C { public string n; public Vector3 p; public float dist, pitch; }
  static List<C> lista; static int i, etapa; static double t0, tE; static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static readonly Vector3 ALVO = new Vector3(670f, 0.12f, 85f), BOWL = new Vector3(657f, 0f, 106f);
  static readonly BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    lista = new List<C> {
      new C { n = "campao_leste", p = new Vector3(790f, 1f, 75f), dist = 7f, pitch = -0.12f },
      new C { n = "campao_nordeste", p = new Vector3(790f, 1f, 110f), dist = 7f, pitch = -0.12f },
      new C { n = "campao_sudeste", p = new Vector3(782f, 1f, 15f), dist = 7f, pitch = -0.12f },
      new C { n = "sul", p = new Vector3(660f, 1f, -35f), dist = 7f, pitch = -0.12f } };
    i = 0; etapa = 0; log.Clear(); log.AppendLine("P02 medio " + System.DateTime.Now);
    Application.runInBackground = true; EditorApplication.isPaused = false;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "medio iniciado (" + lista.Count + ")";
  }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play"); return; }
    double t = EditorApplication.timeSinceStartup - t0; if (i >= lista.Count) { Fim("ok"); return; }
    var c = lista[i]; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) { Fim("sem Jogador"); return; }
    var olhar = new Vector3(ALVO.x - c.p.x, 0, ALVO.z - c.p.z).normalized;
    if (etapa == 0) {
      var sk = j.GetComponent<PipaVerse.Skate>(); if (sk != null && sk.Ativo) sk.Desmontar();
      var pd = j.GetComponent<PipaVerse.Pedalar>(); if (pd != null && pd.Ativo) pd.Desmontar();
      j.Teleportar(c.p); j.facing = PipaVerse.Tri.YawDe(olhar); etapa = 1; tE = t;
    } else if (etapa == 1) { Cam(olhar, c); Dlg(); if (t - tE > 22.0) { etapa = 2; } }
    else if (etapa == 2) {
      Cam(olhar, c); Dlg(); Medir(c, j);
      ScreenCapture.CaptureScreenshot($"{FOTOS}geracao_p05_praca_medio_{c.n}.png"); etapa = 3; tE = t;
    } else if (etapa == 3 && t - tE > 1.5) { i++; etapa = 0; }
  }
  static void Dlg() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return;
    var d = typeof(PipaVerse.Jogo).GetField("dialogo", BF)?.GetValue(jogo) as PipaVerse.Demo.Dialogo; if (d != null && d.Ativo) d.Cancelar(); }
  static void Cam(Vector3 olhar, C c) {
    Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = typeof(PipaVerse.Jogo).GetField("rig", BF)?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null) return;
    rig.yaw = Mathf.Atan2(olhar.x, -olhar.z); rig.pitch = c.pitch; rig.distancia = c.dist;
  }
  static bool Carregada(string nome) { for (int k = 0; k < SceneManager.sceneCount; k++) { var s = SceneManager.GetSceneAt(k); if (s.name == nome && s.isLoaded) return true; } return false; }
  static void Medir(C c, PipaVerse.Jogador j) {
    var cam = Camera.main; var cp = cam != null ? cam.transform.position : j.transform.position + Vector3.up * 2f;
    float dCaixa = Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(Mathf.Clamp(cp.x, 648f, 700f), Mathf.Clamp(cp.z, 48f, 100f)));
    log.AppendLine($"== {c.n}: jogador {j.transform.position} câmera {cp} | distância câmera→caixa da célula 13_1 = {dCaixa:F1} m, câmera→(670;85) = {Vector3.Distance(cp, ALVO):F1} m");
    log.AppendLine($"   cenas: Perto_13_1 carregada={Carregada("Perto_13_1")} | Medio_6_0 carregada={Carregada("Medio_6_0")} | Perto_13_2={Carregada("Perto_13_2")} Perto_12_1={Carregada("Perto_12_1")}");
    var rs = new List<(Renderer r, Mesh m)>();
    for (int k = 0; k < SceneManager.sceneCount; k++) { var s = SceneManager.GetSceneAt(k); if (!s.isLoaded) continue;
      foreach (var go in s.GetRootGameObjects()) foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(false)) {
        if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue; var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue; rs.Add((mr, mf.sharedMesh)); } }
    // raio da câmera ao alvo (o que o jogador vê nesse ponto)
    var dir = (ALVO - cp).normalized; float dist = Vector3.Distance(cp, ALVO) + 0.5f;
    var vis = Primeiro(rs, new Ray(cp, dir), dist, out int naoLegiveis);
    log.AppendLine($"   câmera→(670;0,12;85): {vis} (renderers sem leitura de malha ignorados no teste exato: {naoLegiveis})");
    foreach (var (n, q) in new[] { ("pista (670;85)", ALVO), ("centro do bowl (657;106)", BOWL), ("parede do bowl (651,5;106)", new Vector3(651.5f, 0, 106f)) }) {
      var r = Primeiro(rs, new Ray(new Vector3(q.x, 30f, q.z), Vector3.down), 40f, out _);
      log.AppendLine($"   vertical {n}: {r}");
    }
  }
  static string Primeiro(List<(Renderer r, Mesh m)> rs, Ray ray, float maxD, out int naoLeg) {
    naoLeg = 0; float best = maxD; string res = "NADA (céu/fundo)";
    foreach (var (r, m) in rs) {
      if (!r.bounds.IntersectRay(ray, out float db) || db > best) continue;
      if (!m.isReadable) { naoLeg++; continue; }
      var M = r.transform.localToWorldMatrix; var v = m.vertices;
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s);
        for (int k = 0; k < tr.Length; k += 3) {
          var a = M.MultiplyPoint3x4(v[tr[k]]); var b = M.MultiplyPoint3x4(v[tr[k + 1]]); var c = M.MultiplyPoint3x4(v[tr[k + 2]]);
          if (Tri(ray, a, b, c, out float d) && d < best) { best = d; var mats = r.sharedMaterials; res = $"{Cam(r.transform)} mat={(s < mats.Length && mats[s] ? mats[s].name : "?")} ponto y={(ray.origin + ray.direction * d).y:F3} a {d:F1} m"; } } } }
    return res;
  }
  static bool Tri(Ray r, Vector3 a, Vector3 b, Vector3 c, out float t) {
    t = 0; var e1 = b - a; var e2 = c - a; var p = Vector3.Cross(r.direction, e2); float det = Vector3.Dot(e1, p); if (Mathf.Abs(det) < 1e-9f) return false;
    float inv = 1f / det; var s = r.origin - a; float u = Vector3.Dot(s, p) * inv; if (u < 0 || u > 1) return false;
    var q = Vector3.Cross(s, e1); float w = Vector3.Dot(r.direction, q) * inv; if (w < 0 || u + w > 1) return false; t = Vector3.Dot(e2, q) * inv; return t > 0.01f; }
  static string Cam(Transform t) { var s = t.name; for (int k = 0; k < 3 && t.parent != null; k++) { t = t.parent; s = t.name + "/" + s; } return t.gameObject.scene.name + ":" + s; }
  static void Fim(string porque) { EditorApplication.update -= Tick; log.AppendLine("fim: " + porque); System.IO.File.WriteAllText(LOG, log.ToString()); }
}
