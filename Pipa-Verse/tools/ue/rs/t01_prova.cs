// t01 PROVA (12/11, rampa com a lateral aberta). Roda DENTRO de um Play já aberto com a cidade carregada; não entra/sai do Play,
// não mexe no save. Para cada quarter pipe escolhido: põe o jogador no flat da pista, desliga o CameraCinema, câmera olhando a
// lateral; foto ANTES (malha original do FBX trocada só na memória) e DEPOIS (malha *_lateral gravada na cena); mede com raio
// da câmera ao centro da lateral (antes: o raio atravessa; depois: bate na lateral). No fim devolve as malhas corrigidas e religa
// o CameraCinema. Resultado em tools/agentes_12-11/t01_rampa/prova.txt; fotos em tools/historia/cap2/missao/fotos/t01_*.png
// (e cópia em t01_rampa/fotos). Retorna na hora; a sequência leva ~40 s (EditorApplication.update).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const string FBX = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx";
  const string PASTA = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t01_rampa/";
  static readonly string[] ALVOS = { "vila;L;+", "vila;O;-", "laje;L;+", "centro;O;+" };
  static StringBuilder sb; static int passo; static double t0; static List<string> fotos;

  static void Trocar(bool antes) {
    var orig = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<Mesh>().Where(x => x.name.StartsWith("SM_Concreto_")).ToDictionary(x => x.name);
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!mf.sharedMesh || !mf.sharedMesh.name.StartsWith("SM_Concreto_PISTA")) continue;
      var nome = mf.sharedMesh.name.Replace("_lateral", "");
      var alvo = antes ? orig[nome] : AssetDatabase.LoadAssetAtPath<Mesh>(PASTA + nome + "_lateral.asset");
      if (alvo) mf.sharedMesh = alvo;
      var mc = mf.GetComponent<MeshCollider>(); if (mc && alvo) mc.sharedMesh = alvo;
    }
  }
  static (Vector3 cam, Vector3 alvo, string info) Por(string arg) {
    var a = arg.Split(';'); var pf = GameObject.Find("PF_pista_skate_" + a[0]); if (!pf) return (Vector3.zero, Vector3.zero, "não achei PF_pista_skate_" + a[0]);
    var mf = pf.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.sharedMesh && m.sharedMesh.name.StartsWith("SM_Concreto_PISTA_SkateReelo"));
    if (!mf) return (Vector3.zero, Vector3.zero, "sem malha de concreto em " + a[0]);
    var t = mf.transform; bool leste = a[1] == "L"; float s = a[2] == "+" ? 1 : -1; float zl = s * (leste ? 4f : 5f);
    var alvo = t.TransformPoint(new Vector3(leste ? 14.0f : -14.6f, 0.6f, zl));
    var cam = t.TransformPoint(new Vector3(leste ? 8.0f : -8.0f, 1.6f, zl + s * 4.5f));
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j) j.Teleportar(t.TransformPoint(new Vector3(leste ? 9.0f : -9.0f, 0.1f, zl + s * 2.5f)));
    var c = Camera.main; var cc = c.GetComponent("CameraCinema") as Behaviour; if (cc) cc.enabled = false;
    c.transform.position = cam; c.transform.rotation = Quaternion.LookRotation(alvo - cam);
    var r = mf.GetComponent<MeshRenderer>();
    return (cam, alvo, $"malha={mf.sharedMesh.name} staticBatch={(r && r.isPartOfStaticBatch)}");
  }
  static string Raio(Vector3 cam, Vector3 alvo) {
    var d = (alvo - cam); return Physics.Raycast(cam, d.normalized, out var h, d.magnitude + 0.5f) ? $"{h.collider.name} a {h.distance:F2} m (alvo a {d.magnitude:F2} m)" : $"nada até {d.magnitude + 0.5f:F2} m (atravessa)";
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    sb = new StringBuilder(); passo = 0; t0 = EditorApplication.timeSinceStartup; fotos = new List<string>();
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "t01_prova começou; resultado em " + SAIDA + "prova.txt (~" + ALVOS.Length * 10 + " s)";
  }
  // cada alvo: 0 antes+câmera, 1 (6 s) câmera de novo+raio+foto, 2 (2 s) depois+câmera, 3 (2 s) raio+foto
  static void Tick() {
    if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
    double t = EditorApplication.timeSinceStartup; int k = passo / 4, f = passo % 4;
    if (k >= ALVOS.Length) {
      if (t - t0 < 3) return;
      EditorApplication.update -= Tick; Trocar(false);
      var cc = Camera.main.GetComponent("CameraCinema") as Behaviour; if (cc) cc.enabled = true;
      foreach (var n in fotos) { var o = FOTOS + n + ".png"; if (System.IO.File.Exists(o)) System.IO.File.Copy(o, SAIDA + "fotos/" + n + ".png", true); }
      sb.AppendLine("FIM: malhas corrigidas devolvidas, CameraCinema religado"); System.IO.File.WriteAllText(SAIDA + "prova.txt", sb.ToString()); return;
    }
    double espera = f == 1 ? 6 : 2.5; if (f != 0 && t - t0 < espera) return;
    string arg = ALVOS[k], nome = arg.Replace(";", "_").Replace("+", "p").Replace("-", "m");
    if (f == 0 || f == 2) { Trocar(f == 0); var p = Por(arg); sb.AppendLine($"[{nome}] {(f == 0 ? "ANTES" : "DEPOIS")} {p.info}"); }
    else { var p = Por(arg); string n = $"t01_{(f == 1 ? "antes" : "depois")}_{nome}";
      sb.AppendLine($"[{nome}] {(f == 1 ? "ANTES" : "DEPOIS")} raio: {Raio(p.cam, p.alvo)} | foto {n}.png");
      ScreenCapture.CaptureScreenshot(FOTOS + n + ".png"); fotos.Add(n); }
    passo++; t0 = t; System.IO.File.WriteAllText(SAIDA + "prova.txt", sb.ToString());
  }
}
