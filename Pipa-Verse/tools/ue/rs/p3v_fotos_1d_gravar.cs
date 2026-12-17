// 11/11/2026 (agente 1D-quadrada-unity): prova em MODO DE EDIÇÃO da pipa QUADRADA (sem Play, sem abrir a ReeloCity).
// 1) cena de prévia com luz de frente (sol + preenchimento + contraluz + rebatida): skins da loja, pipa padrão frente/costas
//    com rabiola, rasgada; e a MESMA foto com a luz do p3v_fotos.cs antigo (2 sóis por trás da pipa e a cena aberta Abertura
//    com ambiente preto) para mostrar a causa do "quase preto". Mede a cor média do papel em cada foto.
// 2) cenário: remonta o entorno (loja Reelo Pipas, oficina G125, Hall da Fama) a partir de tools/pipas_3varetas/1D/
//    contexto_cenario.json (exportado do YAML da cena por contexto_cenario.py) e as 50 PipaDecorativa com PipaDecorativa.Montar()
//    (o mesmo do Awake); mede malha da pipa/rabiola × malha do entorno e rabiola × pipa vizinha; fotos de perto e de perfil.
// Nada é salvo: as cenas de prévia são fechadas no fim.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string RAIZ = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1D/";
  const string SAI = RAIZ + "fotos";
  static RenderTexture rt;
  static readonly Dictionary<string, Object[]> cache = new Dictionary<string, Object[]>();
  static Material cinza;

  static Texture2D Foto(Camera cam, string nome, StringBuilder sb, params (string, Vector3)[] pontos) {
    cam.targetTexture = rt; cam.Render();
    var prev = RenderTexture.active; RenderTexture.active = rt;
    var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
    RenderTexture.active = prev; File.WriteAllBytes($"{SAI}/{nome}.png", t.EncodeToPNG());
    sb.Append($"{SAI}/{nome}.png");
    foreach (var (n, w) in pontos) {
      var s = cam.WorldToScreenPoint(w); int cx = (int)s.x, cy = (int)s.y; Color m = Color.black; int c = 0;
      for (int y = cy - 6; y <= cy + 6; y++) for (int x = cx - 6; x <= cx + 6; x++) if (x >= 0 && y >= 0 && x < t.width && y < t.height) { m += t.GetPixel(x, y); c++; }
      if (c > 0) m /= c; sb.Append($" | {n} RGB={(int)(m.r * 255)},{(int)(m.g * 255)},{(int)(m.b * 255)}");
    }
    sb.AppendLine(); Object.DestroyImmediate(t); return null;
  }

  static Light[] Luzes(Scene s) {
    float[] it = { 0.8f, 0.3f, 0.3f, 0.2f };
    Color[] c = { new Color(1f, 0.96f, 0.9f), new Color(0.85f, 0.9f, 1f), Color.white, new Color(0.8f, 0.85f, 0.95f) };
    var l = new Light[4];
    for (int k = 0; k < 4; k++) {
      var go = new GameObject("luz" + k); SceneManager.MoveGameObjectToScene(go, s);
      l[k] = go.AddComponent<Light>(); l[k].type = LightType.Directional; l[k].intensity = it[k]; l[k].color = c[k]; l[k].shadows = LightShadows.None;
    }
    return l;
  }
  static void Apontar(Light[] l, Camera cam) {
    var f = cam.transform.forward; var r = cam.transform.right; var u = Vector3.up;
    l[0].transform.rotation = Quaternion.LookRotation(f - u * 0.7f + r * 0.45f);   // sol: de cima, por trás da câmera
    l[1].transform.rotation = Quaternion.LookRotation(f - u * 0.2f - r * 0.6f);    // preenchimento
    l[2].transform.rotation = Quaternion.LookRotation(-f - u * 0.5f);              // contraluz (as costas)
    l[3].transform.rotation = Quaternion.LookRotation(f + u * 0.6f);               // rebatida do chão
  }
  static Camera Cam(Scene s, float fov) {
    var go = new GameObject("cam"); SceneManager.MoveGameObjectToScene(go, s);
    var cam = go.AddComponent<Camera>(); cam.scene = s; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.74f, 0.88f);
    cam.fieldOfView = fov; cam.nearClipPlane = 0.02f; cam.farClipPlane = 200f; cam.targetTexture = rt; return cam;
  }
  static T Ref<T>(JToken r) where T : Object {
    string guid = (string)r[1]; if (string.IsNullOrEmpty(guid)) return null;
    var path = AssetDatabase.GUIDToAssetPath(guid); if (string.IsNullOrEmpty(path)) return null;
    if (!cache.TryGetValue(path, out var objs)) { objs = AssetDatabase.LoadAllAssetsAtPath(path); cache[path] = objs; }
    long fid = long.Parse((string)r[0]);
    foreach (var o in objs) if (o is T && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string g, out long l) && l == fid) return (T)o;
    return null;
  }
  static void Pos(Transform t, JToken j) {
    var m = new Matrix4x4(); for (int i = 0; i < 16; i++) m[i] = (float)j[i];
    var s = m.lossyScale; if (m.determinant < 0) { s.x = -s.x; m = m * Matrix4x4.Scale(new Vector3(-1, 1, 1)); }
    t.position = m.GetColumn(3); t.rotation = m.rotation; t.localScale = s;
  }
  static GameObject Novo(Scene s, string n) { var g = new GameObject(n); SceneManager.MoveGameObjectToScene(g, s); return g; }
  static Color Cor(JToken c) => new Color((float)c[0], (float)c[1], (float)c[2], (float)c[3]);

  // ======================================================================= cenário
  const string ARG = "gravar";   // "gravar" = grava a tabela medida em Assets/PipaVerse/Resources/PipaRealista/cenario_ajustes.json
  const string TABELA_ASSET = "Assets/PipaVerse/Resources/PipaRealista/cenario_ajustes.json";
  static readonly Dictionary<string, float> tabela = new Dictionary<string, float>();

  static Transform CorpoDe(PipaVerse.PipaDecorativa d) => d.transform.Find("Corpo");
  static bool EhRabiola(MeshFilter mf) => mf.name == "Rabiola" || (mf.name == "Linha" && mf.sharedMesh.bounds.min.y < -0.5f);
  static IEnumerable<(MeshFilter, Vector3)> Pontos(Transform corpo, int max) {
    foreach (var mf in corpo.GetComponentsInChildren<MeshFilter>(true)) {
      if (mf.sharedMesh == null || mf.transform.parent == null || mf.transform.parent.name != "LOD0") continue;
      var vs = mf.sharedMesh.vertices; var M = mf.transform.localToWorldMatrix; int passo = Mathf.Max(1, vs.Length / max);
      for (int i = 0; i < vs.Length; i += passo) yield return (mf, M.MultiplyPoint3x4(vs[i]));
    }
  }
  /// dentro da faixa da vela da pipa (unidades do Corpo: vela de x ±0,42, y −0,45..0,48; ±0,02 de espessura)
  static bool NaVela(Transform corpo, Vector3 w) { var l = corpo.InverseTransformPoint(w); return Mathf.Abs(l.z) < 0.02f && Mathf.Abs(l.x) < 0.42f && l.y > -0.45f && l.y < 0.48f; }

  static void Cenario(string arq, StringBuilder sb) {
    var ctx = JObject.Parse(File.ReadAllText(RAIZ + arq));
    var pc = EditorSceneManager.NewPreviewScene();   // fotos + colisores do jogo
    var pm = EditorSceneManager.NewPreviewScene();   // medição: as malhas de render do entorno como colisores
    try {
      sb.AppendLine($"===== {arq} | física própria da prévia: {pc.GetPhysicsScene() != Physics.defaultPhysicsScene && pm.GetPhysicsScene() != Physics.defaultPhysicsScene}");
      int nm = 0, nf = 0;
      foreach (var m in ctx["malhas"]) {
        var mesh = Ref<Mesh>(m["mesh"]); if (mesh == null) { nf++; continue; }
        var g = Novo(pc, (string)m["nome"]); Pos(g.transform, m["m"]);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterials = m["mats"].Select(x => Ref<Material>(x) ?? cinza).ToArray(); nm++;
        var h = Novo(pm, (string)m["nome"]); Pos(h.transform, m["m"]); h.AddComponent<MeshCollider>().sharedMesh = mesh;
      }
      int nc = 0;
      foreach (var m in ctx["mcol"]) { var mesh = Ref<Mesh>(m["mesh"]); if (mesh == null) continue; var g = Novo(pc, "col_" + (string)m["nome"]); Pos(g.transform, m["m"]); var mc = g.AddComponent<MeshCollider>(); mc.sharedMesh = mesh; mc.convex = (bool)m["convex"]; nc++; }
      foreach (var m in ctx["caixas"]) { if ((bool)m["trigger"]) continue; var g = Novo(pc, "cx_" + (string)m["nome"]); Pos(g.transform, m["m"]); var bc = g.AddComponent<BoxCollider>(); bc.size = new Vector3((float)m["size"][0], (float)m["size"][1], (float)m["size"][2]); bc.center = new Vector3((float)m["center"][0], (float)m["center"][1], (float)m["center"][2]); nc++; }
      sb.AppendLine($"entorno: {nm} malhas ({nf} sem malha no projeto), {nc} colisores do jogo");
      Physics.SyncTransforms();
      var grupos = new Dictionary<string, Transform>(); var decs = new List<PipaVerse.PipaDecorativa>();
      foreach (var d in ctx["decor"]) {
        string pai = (string)d["pai"]; if (!grupos.TryGetValue(pai, out var gp)) { gp = Novo(pc, pai).transform; grupos[pai] = gp; }
        var g = new GameObject((string)d["nome"]); g.transform.SetParent(gp, false); Pos(g.transform, d["m"]);
        var pd = g.AddComponent<PipaVerse.PipaDecorativa>();
        pd.tipo = (PipaVerse.PipaDecorativa.Tipo)(int)d["tipo"]; pd.cima = Cor(d["cima"]); pd.baixo = Cor(d["baixo"]); pd.altura = (float)d["altura"];
        pd.comRabiola = (int)d["comRabiola"] == 1; pd.escalaRabiola = (float)d["escalaRabiola"]; pd.material = (PipaVerse.MaterialPipa)(int)d["material"];
        pd.coresRabiola = d["coresRabiola"].Select(Cor).ToArray(); if (pd.coresRabiola.Length == 0) pd.coresRabiola = null;
        decs.Add(pd);
      }
      var pipas = decs.Where(x => x.tipo == PipaVerse.PipaDecorativa.Tipo.Pipa).ToList();
      foreach (var pd in decs) pd.Montar();
      var fm = pm.GetPhysicsScene();
      // ---- tabela: espaço livre embaixo da ponta, medido na MALHA do entorno (os colisores do jogo não pegam os carretéis da vitrine)
      foreach (var pd in pipas) {
        var corpo = CorpoDe(pd); var tip = corpo.TransformPoint(new Vector3(0f, -0.45f, 0f));
        float cheio = (pd.comRabiola ? pd.escalaRabiola : 0.3f) * 3.28f * pd.altura;   // a rabiola inteira (1 = 3,28 alturas)
        if (fm.SphereCast(tip + Vector3.up * 0.005f, 0.015f, Vector3.down, out var hit, cheio + 0.1f, ~0, QueryTriggerInteraction.Ignore)) {
          float lim = Mathf.Max(0f, hit.distance - 0.005f - 0.02f);
          if (lim < cheio) tabela[pd.name] = Mathf.Floor(lim * 1000f) / 1000f;
        }
      }
      if (ARG == "gravar") GravarTabela(sb);
      if (ARG == "gravar") {   // remonta com a tabela nova
        PipaVerse.PipaDecorativa.RecarregarAjustes();
        foreach (var pd in decs) { for (int k = pd.transform.childCount - 1; k >= 0; k--) Object.DestroyImmediate(pd.transform.GetChild(k).gameObject); pd.Montar(); }
      }
      // ---- medição
      int ruins = 0, semRab = 0, amarr = 0; var rel = new StringBuilder();
      foreach (var pd in pipas) {
        var t = pd.transform; float alt = pd.altura; var corpo = CorpoDe(pd);
        var R = corpo.TransformPoint(new Vector3(0f, 0.05f, 0.15f));   // na frente da vela (lado do cabresto, para o ambiente)
        int dentro = 0, nv = 0, rabViz = 0, velaViz = 0; float pior = 0f, piorAmarr = 0f; float rabMin = float.MaxValue; bool temRab = false; string onde = "";
        foreach (var (mf, w) in Pontos(corpo, 600)) {
          bool rab = EhRabiola(mf); temRab |= rab; nv++;
          if (rab) rabMin = Mathf.Min(rabMin, w.y);
          var dlt = w - R; float dist = dlt.magnitude;
          if (dist > 1e-4f && fm.Raycast(R, dlt / dist, out var hit, dist, ~0, QueryTriggerInteraction.Ignore)) {
            float prof = dist - hit.distance; float ly = corpo.InverseTransformPoint(w).y;
            // a ponta da vareta presa no fio de pendurar (teto da loja): amarração, até 8 mm
            if (!rab && ly > 0.55f && prof <= 0.008f) { piorAmarr = Mathf.Max(piorAmarr, prof); continue; }
            dentro++; if (prof > pior) { pior = prof; onde = (rab ? "rabiola" : mf.name) + "→" + hit.collider.name; }
          }
          foreach (var o in pipas) {
            if (o == pd) continue; var oc = CorpoDe(o);
            if (NaVela(oc, w)) { if (rab) rabViz++; else if (mf.name == "Vela") velaViz++; }
          }
        }
        float compr = temRab ? corpo.TransformPoint(new Vector3(0f, -0.45f, 0f)).y - rabMin : 0f;
        if (!temRab) semRab++; if (piorAmarr > 0f) amarr++;
        bool ok = dentro == 0 && rabViz == 0 && velaViz == 0; if (!ok) ruins++;
        float fr = corpo.localPosition.z * t.lossyScale.z;
        rel.AppendLine($"   {pd.name}: rabiola {(temRab ? $"{compr * 100f:F0} cm" : "NÃO CABE (sem)")}{(tabela.ContainsKey(pd.name) ? $" [tabela {tabela[pd.name] * 100f:F1} cm]" : "")}{(fr > 0.001f ? $" | foi {fr * 100f:F0} cm p/ frente" : "")} | malha×entorno {dentro}/{nv} (pior {pior * 1000f:F0} mm {onde}){(piorAmarr > 0 ? $" | amarração no fio {piorAmarr * 1000f:F0} mm" : "")} | rabiola×vela vizinha {rabViz} | vela×vela {velaViz}{(ok ? "" : "  <-- FALHA")}");
      }
      sb.AppendLine($"pipas de cenário montadas: {pipas.Count} (+{decs.Count - pipas.Count} tiras) | com falha: {ruins} | sem rabiola (não cabe): {semRab} | ponta presa no fio do teto (≤8 mm): {amarr}");
      sb.Append(rel);
      // ---- fotos
      var cam = Cam(pc, 50f); var luzes = Luzes(pc);
      var fotos = new List<(string, float, float)> { ("PipaRealista_Pipa_Oeste_3", 3.2f, 0.3f), ("PipaRealista_Painel_1_2", 1.7f, 0.1f), ("PipaRealista_Logo_fundo", 3.0f, 0.2f),
        ("PipaRealista_Placa_icone", 3.5f, 0.0f), ("PipaRealista_OF_pipa_parede_1", 1.6f, 0.1f), ("PipaRealista_Teto_0", 2.2f, -0.6f), ("PipaRealista_Expositor_1", 1.8f, 0.2f), ("PipaRealista_Pipa_Parede", 1.6f, 0.1f) };
      foreach (var (nome, dist, alto) in fotos) {
        var d = pipas.FirstOrDefault(x => x.name == nome); if (d == null) continue;
        var t = d.transform; var alvo = t.position - Vector3.up * 0.15f * d.altura; string pre = arq.Contains("quarto") ? "quarto_" : "cenario_";
        cam.transform.position = alvo + t.forward * dist + Vector3.up * alto + t.right * 0.25f * dist; cam.transform.LookAt(alvo); Apontar(luzes, cam);
        Foto(cam, pre + nome.Replace("PipaRealista_", ""), sb, ("papel", t.TransformPoint(new Vector3(0.12f * d.altura, 0.12f * d.altura, 0f))));
        cam.transform.position = alvo + t.right * dist * 0.6f + t.forward * 0.15f; cam.transform.LookAt(alvo); Apontar(luzes, cam);
        Foto(cam, pre + nome.Replace("PipaRealista_", "") + "_perfil", sb);
      }
      var p12 = pipas.FirstOrDefault(x => x.name == "PipaRealista_Painel_1_2");
      if (p12 != null) { var t = p12.transform; cam.transform.position = t.position + t.forward * 3.2f; cam.transform.LookAt(t.position); Apontar(luzes, cam); Foto(cam, "cenario_Painel_inteiro", sb); }
      var e1 = pipas.FirstOrDefault(x => x.name == "PipaRealista_Expositor_1");
      if (e1 != null) { var t = e1.transform; var a = t.position + Vector3.down * 0.25f; cam.transform.position = a + t.right * 1.3f + t.forward * 0.35f; cam.transform.LookAt(a); Apontar(luzes, cam); Foto(cam, "cenario_Expositor_de_lado", sb); }
    } finally { EditorSceneManager.ClosePreviewScene(pc); EditorSceneManager.ClosePreviewScene(pm); }
  }

  static void GravarTabela(StringBuilder sb) {
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var linhas = tabela.OrderBy(k => k.Key).Select(k => "    { \"nome\": \"" + k.Key + "\", \"rabiolaMax\": " + k.Value.ToString("0.000", ci) + " }");
    string json = "{\n  \"_sobre\": \"11/11/2026 (1D): rabiola parada máxima (m) das PipaDecorativa medida na malha do entorno por tools/ue/rs/p3v_fotos_1d.cs (gravar). Os colisores do jogo não cobrem os carretéis da vitrine.\",\n  \"itens\": [\n" + string.Join(",\n", linhas) + "\n  ]\n}\n";
    File.WriteAllText(RAIZ + "cenario_ajustes.json", json);
    File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), TABELA_ASSET), json);
    AssetDatabase.ImportAsset(TABELA_ASSET, ImportAssetOptions.ForceUpdate);
    sb.AppendLine($"tabela gravada: {TABELA_ASSET} ({tabela.Count} itens): " + string.Join(", ", tabela.Select(k => k.Key.Replace("PipaRealista_", "") + "=" + (k.Value * 100f).ToString("F1", ci) + " cm")));
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Directory.CreateDirectory(SAI); var sb = new StringBuilder();
    rt = new RenderTexture(1600, 1000, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; rt.Create();
    cinza = new Material(Shader.Find("Universal Render Pipeline/Lit")); cinza.SetColor("_BaseColor", new Color(0.6f, 0.6f, 0.6f));
    // ---------------- material (por que preto?)
    var sq = PipaVerse.PipaRealista.Seda(Color.white, "quadrada"); var s0 = PipaVerse.PipaRealista.Seda(Color.white);
    foreach (var m in new[] { sq, s0 })
      sb.AppendLine($"material {m.name}: shader={m.shader.name} _BaseMap={(m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "NENHUMA")} _BumpMap={(m.GetTexture("_BumpMap") ? m.GetTexture("_BumpMap").name : "-")} _BaseColor={m.GetColor("_BaseColor")} metal={m.GetFloat("_Metallic")} liso={m.GetFloat("_Smoothness")} cull={m.GetFloat("_Cull")}");
    sb.AppendLine($"cena aberta: {SceneManager.GetActiveScene().path} ambiente={RenderSettings.ambientMode} cor={RenderSettings.ambientLight}");
    // ---------------- 1) pipas na cena de prévia
    var ps = EditorSceneManager.NewPreviewScene();
    try {
      var cam = Cam(ps, 30f);
      // a) causa: a luz do p3v_fotos.cs antigo (2 sóis vindo de trás da pipa) x luz de frente, mesma pipa padrão branca
      var a = PipaVerse.Pipa.ConstruirMalha(Color.white); SceneManager.MoveGameObjectToScene(a, ps); a.transform.rotation = Quaternion.Euler(0, 180, 0);
      cam.transform.position = new Vector3(0f, 0.1f, 4.2f); cam.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
      var antigas = new List<GameObject>();
      foreach (var (rx, it) in new[] { (35f, 1.5f), (10f, 0.7f) }) {
        var luz = Novo(ps, "sol_antigo"); var l = luz.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = it; luz.transform.rotation = Quaternion.Euler(rx, rx > 20 ? -25f : 20f, 0f); antigas.Add(luz);
      }
      var papel = a.transform.TransformPoint(new Vector3(0.2f, 0.15f, 0f));
      sb.Append("A luz ANTIGA (por trás): "); Foto(cam, "0_causa_luz_antiga_por_tras", sb, ("papel", papel));
      foreach (var g in antigas) Object.DestroyImmediate(g);
      var luzes = Luzes(ps); Apontar(luzes, cam);
      sb.Append("A luz de FRENTE: "); Foto(cam, "0_causa_luz_de_frente", sb, ("papel", papel));
      Object.DestroyImmediate(a);
      // b) skins da loja (pelo caminho da loja: ConstruirMalha vitrine)
      var skins = PipaVerse.Demo.Catalogo.Itens.Where(i => i.tipo == "skin" && string.IsNullOrEmpty(i.modeloRef)).ToList();
      int col = 6; var pts = new List<(string, Vector3)>();
      for (int k = 0; k < skins.Count; k++) {
        var it = skins[k];
        var g = PipaVerse.Pipa.ConstruirMalha(it.cor, baixo: it.CorBaixo, material: it.material, vitrine: true);
        SceneManager.MoveGameObjectToScene(g, ps); g.name = "skin";
        g.transform.position = new Vector3((k % col - (col - 1) * 0.5f) * 1.6f, -(k / col) * 1.7f, 0f); g.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        pts.Add((it.id, g.transform.TransformPoint(new Vector3(-0.2f, 0.15f, 0f))));
      }
      int lin = (skins.Count + col - 1) / col;
      cam.transform.position = new Vector3(0f, -(lin - 1) * 0.85f + 0.1f, 15f + lin * 1.5f); Apontar(luzes, cam);
      sb.AppendLine($"skins tingidas da loja: {skins.Count} (cor do catálogo → cor medida na foto)");
      foreach (var it in skins) sb.AppendLine($"   {it.id}: cor {ColorUtility.ToHtmlStringRGB(it.cor)} baixo {ColorUtility.ToHtmlStringRGB(it.CorBaixo)} material {it.material}");
      Foto(cam, "1_loja_skins", sb, pts.ToArray());
      foreach (var r in ps.GetRootGameObjects()) if (r.name == "skin") Object.DestroyImmediate(r);
      // c) pipa padrão (branca) e uma vermelha, frente e costas, com a rabiola parada do modelo
      var p1 = PipaVerse.PipaRealista.Construir(Color.white, Color.white, true, null, 0.45f); p1.transform.localScale = Vector3.one * 1.3f;
      var p2 = PipaVerse.PipaRealista.Construir(new Color(0.95f, 0.3f, 0.25f), new Color(1f, 0.85f, 0.2f), true, null, 0.45f); p2.transform.localScale = Vector3.one * 1.3f;
      SceneManager.MoveGameObjectToScene(p1, ps); SceneManager.MoveGameObjectToScene(p2, ps);
      p1.transform.position = new Vector3(0.75f, 0f, 0f); p1.transform.rotation = Quaternion.Euler(0, 180, 0);
      p2.transform.position = new Vector3(-0.75f, 0f, 0f); p2.transform.rotation = Quaternion.Euler(0, 180, 0);
      cam.transform.position = new Vector3(0f, -0.35f, 6.4f); cam.transform.LookAt(new Vector3(0f, -0.35f, 0f)); Apontar(luzes, cam);
      Foto(cam, "2_padrao_costas_varetas_com_rabiola", sb, ("branca", p1.transform.TransformPoint(new Vector3(0.2f, 0.15f, 0f))), ("vermelha", p2.transform.TransformPoint(new Vector3(0.2f, 0.15f, 0f))), ("amarela_baixo", p2.transform.TransformPoint(new Vector3(0.15f, -0.25f, 0f))));
      sb.AppendLine("   peças da padrão: " + string.Join(",", p1.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.transform.parent.name == "LOD0").Select(r => r.name + "(" + r.sharedMaterial.name + ")").Distinct()));
      p1.transform.rotation = Quaternion.identity; p2.transform.rotation = Quaternion.identity;
      Foto(cam, "3_padrao_frente_cabresto_com_rabiola", sb, ("branca", p1.transform.TransformPoint(new Vector3(0.2f, 0.15f, 0f))));
      // perto: textura do papel e o triângulo aberto
      p1.transform.rotation = Quaternion.identity; p2.SetActive(false);
      cam.transform.position = p1.transform.TransformPoint(new Vector3(0f, 0.25f, 1.6f)); cam.transform.LookAt(p1.transform.TransformPoint(new Vector3(0f, 0.25f, 0f))); Apontar(luzes, cam);
      Foto(cam, "4_padrao_perto_papel_e_triangulo", sb);
      Object.DestroyImmediate(p1); Object.DestroyImmediate(p2);
      // d) rasgada
      var ra = PipaVerse.PipaRealista.Rasgada(); SceneManager.MoveGameObjectToScene(ra, ps); ra.transform.rotation = Quaternion.Euler(0, 180, 0);
      var bb = new Bounds(ra.transform.position, Vector3.zero); foreach (var r in ra.GetComponentsInChildren<Renderer>()) bb.Encapsulate(r.bounds);
      var cv = new Vector3(0f, (bb.max.y + bb.min.y) * 0.5f, 0f); float alto = bb.size.y;
      cam.transform.position = cv + new Vector3(0f, 0f, alto * 2.1f); cam.transform.LookAt(cv); Apontar(luzes, cam);
      Foto(cam, "5_rasgada_inteira_costas", sb);
      var topo = new Vector3(0f, bb.max.y - 0.3f, 0f);
      cam.transform.position = topo + new Vector3(0f, 0f, 0.8f); cam.transform.LookAt(topo); Apontar(luzes, cam);
      Foto(cam, "6_rasgada_perto_costas", sb);
      ra.transform.rotation = Quaternion.identity; Foto(cam, "7_rasgada_perto_frente", sb);
      Object.DestroyImmediate(ra);
    } finally { EditorSceneManager.ClosePreviewScene(ps); }
    foreach (var arq in new[] { "contexto_cenario.json", "contexto_quarto.json" }) Cenario(arq, sb);
    rt.Release(); Object.DestroyImmediate(cinza);
    return sb.ToString();
  }
}
