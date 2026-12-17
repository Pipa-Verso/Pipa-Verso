// t01 PROVA 2 (12/11, rodada 2). Roda DENTRO de um Play já aberto com a cidade; não entra/sai do Play, não grava nada, não troca save.
// Por que a 1ª prova não valeu: (a) a fala aberta do Digo ("Esse é o Marreco...") toma a câmera no Dialogo.LateUpdate -> as 8 fotos
// saíram iguais (rosto do Digo); (b) nos quarters LESTE o alvo do raio (x=14,0 y=0,6) ficava NO AR, acima da curva -> o raio passava a
// lateral e batia na curva atrás (7,68 m antes e depois), não media nada.
// Agora: desliga o Dialogo só durante a prova (devolve no fim); alvo DENTRO da lateral (perto do pé da parede de trás, y=0,3);
// conta as arestas abertas da malha que está NA CENA (antes = malha do FBX, depois = *_lateral); confere a posição da câmera na foto.
// Resultado: tools/agentes_12-11/t01_rampa/prova2.txt; fotos t01_r2_antes_*/t01_r2_depois_* em t01_rampa/fotos/.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text; using System.Reflection;
public static class Script {
  const string FBX = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx";
  const string PASTA = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t01_rampa/";
  static readonly string[] ALVOS = { "vila;L;+", "vila;O;-", "laje;L;+", "centro;O;+", "laje;L;-", "vila;O;+" };
  static StringBuilder sb; static int passo; static double t0; static Vector3 camQuer;

  // ---- 12/11 rodada 2: a fala aberta do Digo ("Esse é o Marreco...") toma a câmera no Dialogo.LateUpdate e estragou TODAS as fotos
  // da fase B (todas saíram com o rosto do Digo). Desliga o Dialogo e esconde o cartão SÓ durante a prova; devolve no fim
  // (não mexe na fila de falas nem no fim da missão).
  static readonly System.Collections.Generic.List<(Behaviour d, bool en, GameObject[] o, bool[] at)> dlg = new System.Collections.Generic.List<(Behaviour, bool, GameObject[], bool[])>();
  static string DialogoFora() {
    dlg.Clear(); int abertos = 0; var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var objs = new System.Collections.Generic.List<GameObject>();
      foreach (var campo in new[] { "painel", "canto" }) { var rt = typeof(PipaVerse.Demo.Dialogo).GetField(campo, BF)?.GetValue(d) as RectTransform; if (rt) objs.Add(rt.gameObject); }
      if (d.Ativo) throw new System.Exception("ABORTADO: a fala do Digo continua aberta — rode db_modo_livre.cs e fechar_dialogo.cs antes desta prova");
      var at = new bool[objs.Count]; for (int i = 0; i < at.Length; i++) at[i] = objs[i].activeSelf;
      dlg.Add((d, d.enabled, objs.ToArray(), at));
      d.enabled = false; foreach (var o in objs) o.SetActive(false); }
    return $"fala aberta desligada durante a prova: {abertos} (Dialogo na cena: {dlg.Count})";
  }
  static void DialogoVolta() { foreach (var x in dlg) { if (!x.d) continue; for (int i = 0; i < x.o.Length; i++) if (x.o[i]) x.o[i].SetActive(x.at[i]); x.d.enabled = x.en; } dlg.Clear(); }
  // a câmera ficou onde a prova mandou? (alvo no centro da tela = ninguém tomou a câmera)
  static string Cam(Vector3 alvo) { var c = Camera.main; if (!c) return "sem câmera"; var v = alvo - c.transform.position; float ang = Vector3.Angle(c.transform.forward, v);
    return $"câmera em {c.transform.position.ToString("F1")}, alvo a {v.magnitude:F1} m e {ang:F0}° do centro{(ang > 25f ? " — FORA DO QUADRO, foto não vale" : "")}"; }
  // devolve o jogador num chão SECO (na fase B ele acabou dentro do lago depois do t04): se p0 está na água, vai para a calçada do Centro
  static readonly Vector3 SECO = new Vector3(318.33f, 0.04f, 404.54f);
  static void ChaoSeco(PipaVerse.Jogador jog, Vector3 p0) {
    var alvo = PipaVerse.AguaMundo.Nivel(p0) == null ? p0 : SECO;
    if (Physics.Raycast(alvo + Vector3.up * 3f, Vector3.down, out var h, 8f, ~0, QueryTriggerInteraction.Ignore)) alvo.y = h.point.y + 0.05f;
    jog.Teleportar(alvo);
  }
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
  // arestas abertas (vértices soldados por posição a 1 mm): 0 = casca fechada
  static int Abertas(Mesh m) {
    var v = m.vertices; var id = new int[v.Length]; var mapa = new Dictionary<(int, int, int), int>();
    for (int i = 0; i < v.Length; i++) { var k = (Mathf.RoundToInt(v[i].x * 1000), Mathf.RoundToInt(v[i].y * 1000), Mathf.RoundToInt(v[i].z * 1000)); if (!mapa.TryGetValue(k, out var q)) mapa[k] = q = mapa.Count; id[i] = q; }
    var cont = new Dictionary<(int, int), int>(); var t = m.triangles;
    for (int i = 0; i < t.Length; i += 3) for (int e = 0; e < 3; e++) { int a = id[t[i + e]], b = id[t[i + (e + 1) % 3]]; if (a == b) continue; var k = a < b ? (a, b) : (b, a); cont[k] = cont.TryGetValue(k, out var c) ? c + 1 : 1; }
    return cont.Count(kv => kv.Value == 1);
  }
  static (Vector3 cam, Vector3 alvo, string info) Por(string arg) {
    var a = arg.Split(';'); var pf = GameObject.Find("PF_pista_skate_" + a[0]); if (!pf) return (Vector3.zero, Vector3.zero, "não achei PF_pista_skate_" + a[0]);
    var mf = pf.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.sharedMesh && m.sharedMesh.name.StartsWith("SM_Concreto_PISTA_SkateReelo"));
    if (!mf) return (Vector3.zero, Vector3.zero, "sem malha de concreto em " + a[0]);
    var t = mf.transform; bool leste = a[1] == "L"; float s = a[2] == "+" ? 1 : -1; float zl = s * (leste ? 4f : 5f);
    // laço da lateral (diag_bordas): LESTE x 12,61 (pé) .. 15,68 (parede de trás), y 0..1,49; OESTE x -13,21 .. -16,09, y 0..1,19.
    // alvo a 0,3 m do chão, perto da parede de trás = dentro do perfil nos dois
    var alvo = t.TransformPoint(new Vector3(leste ? 14.9f : -15.3f, 0.3f, zl));
    var cam = t.TransformPoint(new Vector3(leste ? 9.0f : -9.0f, 1.6f, zl + s * 4.5f));
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j) j.Teleportar(t.TransformPoint(new Vector3(leste ? 9.0f : -9.0f, 0.1f, zl + s * 2.5f)));
    var c = Camera.main; var cc = c.GetComponent("CameraCinema") as Behaviour; if (cc) cc.enabled = false;
    c.transform.position = cam; c.transform.rotation = Quaternion.LookRotation(alvo - cam); camQuer = cam;
    var r = mf.GetComponent<MeshRenderer>();
    return (cam, alvo, $"malha={mf.sharedMesh.name} arestas abertas={Abertas(mf.sharedMesh)} staticBatch={(r && r.isPartOfStaticBatch)}");
  }
  static string Raio(Vector3 cam, Vector3 alvo) {
    var d = alvo - cam; return Physics.Raycast(cam, d.normalized, out var h, d.magnitude + 0.5f) ? $"{h.collider.name} a {h.distance:F2} m (lateral a {d.magnitude:F2} m; {(Mathf.Abs(h.distance - d.magnitude) < 0.03f ? "BATEU NA LATERAL" : "bateu em outra coisa")})" : $"nada até {d.magnitude + 0.5f:F2} m (ATRAVESSA = lateral aberta)";
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    sb = new StringBuilder(); passo = 0; t0 = EditorApplication.timeSinceStartup;
    System.IO.Directory.CreateDirectory(SAIDA + "fotos");
    sb.AppendLine("t01_prova2 " + System.DateTime.Now.ToString("HH:mm:ss") + " | " + DialogoFora());
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    System.IO.File.WriteAllText(SAIDA + "prova2.txt", sb.ToString());
    return "t01_prova2 começou; resultado em " + SAIDA + "prova2.txt (~" + ALVOS.Length * 11 + " s, linha FIM)";
  }
  // cada alvo: 0 antes+câmera, 1 (6 s) câmera de novo+raio+foto, 2 (2,5 s) depois+câmera, 3 (2,5 s) raio+foto
  static void Tick() {
    if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
    double t = EditorApplication.timeSinceStartup; int k = passo / 4, f = passo % 4;
    if (k >= ALVOS.Length) {
      if (t - t0 < 3) return;
      sb.AppendLine($"   (câmera na última foto: {Vector3.Distance(Camera.main.transform.position, camQuer):F2} m do lugar pedido)");
      EditorApplication.update -= Tick; Trocar(false);
      var cc = Camera.main.GetComponent("CameraCinema") as Behaviour; if (cc) cc.enabled = true;
      DialogoVolta();
      sb.AppendLine("FIM: malhas corrigidas devolvidas, CameraCinema e fala religados"); System.IO.File.WriteAllText(SAIDA + "prova2.txt", sb.ToString()); return;
    }
    double espera = f == 1 ? 6 : 2.5; if (f != 0 && t - t0 < espera) return;
    string arg = ALVOS[k], nome = arg.Replace(";", "_").Replace("+", "p").Replace("-", "m");
    if (f == 2 || (f == 0 && k > 0)) sb.AppendLine($"   (câmera na foto anterior: {Vector3.Distance(Camera.main.transform.position, camQuer):F2} m do lugar pedido; > 0,05 = algo tomou a câmera, foto NÃO vale)");
    if (f == 0 || f == 2) { Trocar(f == 0); var p = Por(arg); sb.AppendLine($"[{nome}] {(f == 0 ? "ANTES" : "DEPOIS")} {p.info}"); }
    else { var p = Por(arg); string n = $"t01_r2_{(f == 1 ? "antes" : "depois")}_{nome}";
      sb.AppendLine($"[{nome}] {(f == 1 ? "ANTES" : "DEPOIS")} raio: {Raio(p.cam, p.alvo)} | foto {n}.png");
      ScreenCapture.CaptureScreenshot(SAIDA + "fotos/" + n + ".png"); }
    passo++; t0 = t; System.IO.File.WriteAllText(SAIDA + "prova2.txt", sb.ToString());
  }
}
