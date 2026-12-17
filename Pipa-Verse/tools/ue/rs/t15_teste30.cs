// T15 (28/10/2026) — teste NO PLAY das animações de "segure E" (arrumar/fazer pipa). ARG:
//  rodar conserto|cortar|cruz|cola_aba|rabiola|simbolo|laje  — põe o jogador no lugar e roda o passo do Cap. 2 com o código do jogo
//        (conserto = JogoCapitulo2.Conserto inteiro; laje = JogoCapitulo2Resenha.ConsertoLaje inteiro; as da 2.2/2.3 = Bancada(etapa)
//        + o mesmo Segurar/PassarCola do roteiro); o "E" é segurado pelo gancho SegurarTeste até o alvo (%).
//  alvo N   — segura o E até N % (0 = solta; 100 = até o fim)
//  estado   — passo, %, quadro da animação, pés, distância mão × objeto
//  parar    — solta tudo
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq; using System.Collections; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) => o.GetType().GetField(n, F)?.GetValue(o);
  static string ger; static double proxDlg; static Vector3 camP, camL; static string camGer;
  static void AntesDeRender(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera c) {
    if (!Application.isPlaying || EditorPrefs.GetString("t15_camger", "") != camGer) { UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= AntesDeRender; return; }
    if (c != Camera.main) return; c.transform.position = camP; c.transform.LookAt(camL); }
  static PipaVerse.Jogo J => Object.FindFirstObjectByType<PipaVerse.Jogo>();
  static IEnumerator Co(string metodo, params object[] a) => (IEnumerator)typeof(PipaVerse.Jogo).GetMethod(metodo, F).Invoke(J, a);
  static Vector3 P(string n) => (Vector3)typeof(PipaVerse.Jogo).GetMethod("P", F, null, new[] { typeof(string) }, null).Invoke(J, new object[] { n });
  static void Bancada(string e) => typeof(PipaVerse.Jogo).GetMethod("Bancada", F).Invoke(J, new object[] { e });
  static IEnumerator Seq(params IEnumerator[] es) { foreach (var e in es) yield return J.StartCoroutine(e); }
  static void Rodar(IEnumerator e) { var j = J; j.StartCoroutine(e); }

  static int PcAtual(out string rot) {
    rot = "";
    foreach (var i in PipaVerse.Demo.Interativo.Todos) {
      if (i == null || !i.name.Contains("cap2_")) continue;
      var m = System.Text.RegularExpressions.Regex.Match(i.rotulo ?? "", @"(\d+)%");
      if (m.Success) { rot = i.rotulo; return int.Parse(m.Groups[1].Value); }
    }
    return -1;
  }

  static void Tique() {
    if (!Application.isPlaying || EditorPrefs.GetString("t15_ger", "") != ger) { EditorApplication.update -= Tique; return; }
    var j = J; if (j == null) return;
    var dlg = (PipaVerse.Demo.Dialogo)G(j, "dialogo");
    if (dlg != null && dlg.Ativo && EditorApplication.timeSinceStartup > proxDlg) { proxDlg = EditorApplication.timeSinceStartup + 0.6; typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F).Invoke(dlg, null); }
    foreach (var i in PipaVerse.Demo.Interativo.Todos.ToList())
      if (i != null && i.name.Contains("cap2_") && i.aoInteragir != null) { var a = i.aoInteragir; a.Invoke(); }
    int alvo = EditorPrefs.GetInt("t15_alvo", 100);
    int pc = PcAtual(out var rot);
    PipaVerse.Jogo.SegurarTeste = alvo >= 100 || (pc >= 0 && pc < alvo);
  }

  static string Estado() {
    var j = J; var jog = (PipaVerse.Jogador)G(j, "jogador");
    int pc = PcAtual(out var rot);
    var tt = G(j, "trabalhoAtual"); string s = $"pc={pc} rot='{rot}' segurar={PipaVerse.Jogo.SegurarTeste} capsula={jog.Posicao:F3}";
    if (tt != null) {
      var t = G(tt, "t"); s += $" clipe={G(t, "clipe")} nq={G(tt, "nq")} tempo={(float)G(tt, "tempo"):F1}";
      var lugar = (Vector3)typeof(PipaVerse.Jogo).GetMethod("LugarDe", F).Invoke(j, new[] { t }); s += $" pes={lugar:F3}";
      var maos = jog.GetComponentsInChildren<Transform>().Where(x => x.name.EndsWith("LeftHand") || x.name.EndsWith("RightHand")).ToList();
      foreach (var o in ((List<Transform>)G(tt, "objs")).Where(o => o != null)) {
        var rs = o.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        s += $"\n  {o.name} ctr={b.center:F3} " + string.Join(" ", maos.Select(m => $"{m.name}={(b.ClosestPoint(m.position) - m.position).magnitude * 100f:F1}cm"));
      }
    } else s += " (sem animação tocando)";
    var cx = GameObject.Find("T15_caixote_laje"); if (cx) s += $"\n caixote={cx.transform.position:F3} " + cx.GetComponent<Renderer>().bounds.ToString("F3");
    var pb = G(j, "pipaBancada") as GameObject; if (pb) { var rs = pb.GetComponentsInChildren<Renderer>(); if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); s += $"\n bancada min={b.min:F3} max={b.max:F3}"; } }
    return s;
  }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = J; var jog = (PipaVerse.Jogador)G(j, "jogador");
    if (ARG.StartsWith("alvo ")) { EditorPrefs.SetInt("t15_alvo", int.Parse(ARG.Substring(5))); return "alvo " + ARG.Substring(5) + "\n" + Estado(); }
    if (ARG == "estado") return Estado();
    if (ARG == "semclique") { typeof(PipaVerse.Jogo).GetField("revisaoFotos", F).SetValue(j, true); return "sem cartao (revisaoFotos)"; }
    if (ARG.StartsWith("bancada ")) { Bancada(ARG.Substring(8)); return "bancada " + ARG.Substring(8); }
    if (ARG == "medircruz") { var lc = new List<string>();
      foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.transform.root.name.StartsWith("trabalho_") && !r.transform.root.name.StartsWith("trabalho_cruz_1") && !r.transform.root.name.StartsWith("trabalho_cruz_3")) lc.Add(r.transform.root.name + " c=" + r.bounds.center.ToString("F4") + " t=" + r.bounds.size.ToString("F3"));
      var pbc = G(j, "pipaBancada") as GameObject; if (pbc) foreach (var r in pbc.GetComponentsInChildren<Renderer>()) lc.Add("bancada/" + r.transform.parent.name + "/" + r.name + " c=" + r.bounds.center.ToString("F4") + " t=" + r.bounds.size.ToString("F3"));
      return string.Join(" | ", lc); }
    if (ARG.StartsWith("olho ")) { var a = ARG.Substring(5).Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; var rig = G(j, "rig"); var tp = rig.GetType();
      tp.GetField("primeiraPessoa", F).SetValue(rig, false); tp.GetField("yaw", F).SetValue(rig, float.Parse(a[0], ci) * Mathf.Deg2Rad); tp.GetField("pitch", F).SetValue(rig, float.Parse(a[1], ci));
      if (a.Length > 2) tp.GetField("distancia", F).SetValue(rig, float.Parse(a[2], ci)); return "olho " + ARG; }
    if (ARG == "perto") { var c0 = new Vector3(-22.0f, 0.3f, 46.9f); var l = new List<string>();
      foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if ((r.bounds.ClosestPoint(c0) - c0).magnitude < 0.8f) l.Add(r.name + (r.enabled && r.gameObject.activeInHierarchy ? "" : "(off)") + (r.isVisible ? "+v" : "")); }
      var jr = jog.GetComponentsInChildren<SkinnedMeshRenderer>(true); return string.Join(", ", l.Take(60)) + " | jogador smr=" + jr.Length + " on=" + jr.Count(x => x.enabled && x.gameObject.activeInHierarchy) + " sombraSo=" + jr.Count(x => x.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly); }
    if (ARG.StartsWith("fixar ")) { var a = ARG.Substring(6).Split(';').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
      EditorPrefs.SetString("t15_cam", ARG.Substring(6)); camP = new Vector3(a[0], a[1], a[2]); camL = new Vector3(a[3], a[4], a[5]); camGer = System.Guid.NewGuid().ToString(); EditorPrefs.SetString("t15_camger", camGer);
      UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= AntesDeRender; UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += AntesDeRender; return "camera fixa " + camP; }
    if (ARG == "soltar_cam") { EditorPrefs.SetString("t15_camger", "solto"); return "camera do jogo"; }
    if (ARG == "mats") { var l = new List<string>(); foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.name.StartsWith("trabalho_") || r.transform.root.name.StartsWith("trabalho_")) l.Add(r.transform.root.name + "/" + r.name + ":" + string.Join("+", r.sharedMaterials.Select(m => m == null ? "NULL" : m.name + "[" + m.shader.name + (m.shader.isSupported ? "" : " NAO SUPORTADO") + "]")));
      return string.Join(" | ", l.Distinct().Take(30)); }
    if (ARG == "matsb") { var pb = G(j, "pipaBancada") as GameObject; if (!pb) return "sem bancada";
      return string.Join(" | ", pb.GetComponentsInChildren<Renderer>(true).Select(r => r.transform.parent.name + "/" + r.name + ":" + string.Join("+", r.sharedMaterials.Select(m => m == null ? "NULL" : m.name + "[" + m.shader.name + "]")))); }
    if (ARG == "papel") { var pb = G(j, "pipaBancada") as GameObject; if (!pb) return "sem bancada"; var l = new List<string>();
      var simb = pb.GetComponentsInChildren<Renderer>(true).Concat(Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)).FirstOrDefault(r => r.name.Contains("simbolo") && r.transform.root.name.Contains("trabalho_simbolo") || r.transform.name == "trabalho_simbolo");
      Vector3 c = simb ? simb.bounds.center : new Vector3(-22.155f, 0.282f, 46.97f); l.Add("simbolo " + (simb ? simb.transform.root.name + " " + simb.bounds.ToString("F3") : "nao achado"));
      foreach (var mf in pb.GetComponentsInChildren<MeshFilter>(true)) { if (!mf.gameObject.activeInHierarchy) continue; float best = 9, by = 0; foreach (var v in mf.sharedMesh.vertices) { var w = mf.transform.TransformPoint(v); float d = new Vector2(w.x - c.x, w.z - c.z).magnitude; if (d < best) { best = d; by = w.y; } }
        l.Add($"{mf.transform.parent.name}/{mf.name}: vert mais perto {best * 100:F1}cm y={by:F3}"); }
      return string.Join(" | ", l); }
    if (ARG == "remendo") { var l = new List<string>();
      foreach (var sk in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) {  if (!(sk.name.Contains("remendo") || sk.name.Contains("simbolo") || sk.name.Contains("papel") || sk.transform.parent != null && (sk.transform.parent.name.Contains("remendo") || sk.transform.parent.name.Contains("simbolo")))) continue;
        var m = new Mesh(); sk.BakeMesh(m); var n = m.normals; var avg = Vector3.zero; foreach (var v in n) avg += sk.transform.TransformDirection(v); avg /= Mathf.Max(1, n.Length);
        var tris = m.triangles; var vs = m.vertices; var fn = Vector3.zero; for (int t = 0; t < tris.Length; t += 3) fn += sk.transform.TransformDirection(Vector3.Cross(vs[tris[t + 1]] - vs[tris[t]], vs[tris[t + 2]] - vs[tris[t]]));
        l.Add($"{sk.transform.root.name}/{sk.name} peso={sk.GetBlendShapeWeight(0):F2} normalMedia={avg:F2} faceMedia={fn.normalized:F2} mat={sk.sharedMaterial?.name}[{sk.sharedMaterial?.shader.name}] cull={(sk.sharedMaterial != null && sk.sharedMaterial.HasProperty("_Cull") ? sk.sharedMaterial.GetFloat("_Cull") : -1)} bounds={sk.bounds.size:F3}"); }
      return string.Join(" | ", l); }
    if (ARG == "faces") { var l = new List<string>();
      foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) { if (!mf.transform.root.name.StartsWith("trabalho_") || mf.sharedMesh == null) continue; var m = mf.sharedMesh; var vs = m.vertices; var tr = m.triangles; var fn = Vector3.zero; var nn = Vector3.zero;
        for (int t = 0; t < tr.Length; t += 3) fn += mf.transform.TransformDirection(Vector3.Cross(vs[tr[t + 1]] - vs[tr[t]], vs[tr[t + 2]] - vs[tr[t]])); foreach (var n in m.normals) nn += mf.transform.TransformDirection(n);
        var mat = mf.GetComponent<Renderer>().sharedMaterial; l.Add($"{mf.name} face={fn.normalized:F2} normal={nn.normalized:F2} cull={(mat && mat.HasProperty("_Cull") ? mat.GetFloat("_Cull") : -1)}"); }
      return string.Join(" | ", l); }
    if (ARG == "cam") { var cm = Camera.main; var rig = G(j, "rig"); return $"cam={cm.transform.position:F2} fw={cm.transform.forward:F2} rig={rig?.GetType().Name} " + string.Join(",", rig.GetType().GetFields(F).Select(f => f.Name + "=" + f.GetValue(rig)).Take(30)); }
    if (ARG == "tique") { try { ger = EditorPrefs.GetString("t15_ger", ""); Tique(); return "tique ok " + string.Join(",", PipaVerse.Demo.Interativo.Todos.Where(i => i != null && i.name.Contains("cap2_")).Select(i => i.name + ":" + (i.aoInteragir != null))) + " | " + Estado(); } catch (System.Exception e) { return "ERRO " + e; } }
    if (ARG == "parar") { EditorPrefs.SetString("t15_ger", "parado"); PipaVerse.Jogo.SegurarTeste = false; return "parado"; }
    if (ARG.StartsWith("rodar ")) {
      var c = ARG.Substring(6); int alvo0 = 100;
      if (c.Contains(" ")) { alvo0 = int.Parse(c.Split(' ')[1]); c = c.Split(' ')[0]; }
      ger = System.Guid.NewGuid().ToString(); EditorPrefs.SetString("t15_ger", ger); EditorPrefs.SetInt("t15_alvo", alvo0);
      EditorApplication.update -= Tique; EditorApplication.update += Tique;
      var oficina = new Vector3(-21.70f, -0.08f, 46.70f) + Vector3.up * 0.05f;
      var meio = P("oficina_conserto") + Vector3.up * 0.05f;
      var pb = new System.Func<GameObject>(() => G(j, "pipaBancada") as GameObject);
      System.Action ok = () => Debug.Log("[t15_teste] " + c + " terminou");
      if (c == "laje") { jog.Teleportar(new Vector3(-25.707f, 5.80f, 51.555f)); jog.Virar(PipaVerse.Tri.YawDe(Vector3.right)); Rodar(Co("ConsertoLaje", ok)); return "laje rodando"; }
      jog.Teleportar(oficina); jog.Virar(PipaVerse.Tri.YawDe(Vector3.left));
      switch (c) {
        case "conserto": Rodar(Co("Conserto", ok)); break;
        case "cortar": Bancada("Soltas"); Rodar(Co("Segurar", meio, "cortar as varetas no risco", 1.5f, pb(), null)); break;
        case "cruz": Bancada("Soltas"); Rodar(Co("Segurar", meio, "amarrar as varetas em cruz", 2.0f, pb(), null)); break;
        case "cortar_papel": Bancada("Armacao"); Rodar(Co("Segurar", meio, "cortar o papel com sobra para a aba", 1.4f, pb(), pb() != null ? pb().transform : null)); break;
        case "papel_cola": Bancada("Armacao"); Rodar(Seq(Co("Segurar", meio, "cortar o papel com sobra para a aba", 1.4f, pb(), pb() != null ? pb().transform : null), Co("PassarCola", meio))); break;
        case "cola_aba": Bancada("Armacao"); Rodar(Co("PassarCola", meio)); break;
        case "rabiola": Bancada("Cabresto"); Rodar(Co("Segurar", meio, "amarrar as tiras da rabiola", 2.0f, null, null)); break;
        case "simbolo": Bancada("Papel"); Rodar(Co("Segurar", meio, "recortar o papel de seda e colar o símbolo", 2.0f, null, pb() != null ? pb().transform : null)); break;
        default: return "cenario? " + c;
      }
      return c + " rodando";
    }
    return "ARG?";
  }
}
