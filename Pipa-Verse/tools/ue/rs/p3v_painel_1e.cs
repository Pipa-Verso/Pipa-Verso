// 11/11/2026 (agente 1E): painel de pipas da loja Reelo Pipas — prova em MODO DE EDIÇÃO (sem Play, sem abrir a ReeloCity).
// Remonta o entorno (tools/pipas_3varetas/1D/contexto_cenario.json, exportado do YAML) numa cena de prévia, monta as 50
// PipaDecorativa com PipaDecorativa.Montar() (o mesmo do Awake) e mede, para cada pipa: rabiola inteira ou encurtada/sem,
// malha da pipa × malha do entorno (painel, parede, teto, chão, prateleira), rabiola × silhueta de outra pipa (vista de frente,
// "cobrir"), pipa × pipa, e a folga entre as costas da pipa e o painel (presa x flutuando). Fotos do painel inteiro e de perto.
// ARG: "antes" = como está; "simular|x" = painel em quincôncio (fileiras alternadas meio passo) com as costas a x; "depois|arquivo"
// = contexto reexportado depois de gravar. Nada é salvo: as cenas de prévia são fechadas no fim.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string ARG = "@ARG@";
  const string CTX = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1D/";
  const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1E/fotos";
  // painel (malha SM_Interior_Estrutura_ReeloPipas_painel, submesh 7): frente em x = 29,77; y 0,95..2,65; z 51,71..54,45
  const float PAINEL_X = 29.77f, PAINEL_Z0 = 51.71f, PAINEL_Z1 = 54.45f, PAINEL_Y0 = 0.95f, PAINEL_Y1 = 2.65f;
  // ---- o layout novo (o MESMO do p3v_painel_1e_aplicar.cs): 5 colunas a 0,50 m, fileiras alternadas ±1/4 de passo (quincôncio)
  const float CENTRO_Z = 53.08f, PASSO = 0.50f;
  static readonly float[] LINHA_Y = { 1.30f, 1.82f, 2.34f };
  public static Vector3 Layout(int lin, int col, float x) {
    float desl = (lin % 2 == 1 ? 1f : -1f) * PASSO * 0.25f;
    return new Vector3(x, LINHA_Y[lin], CENTRO_Z + (col - 2) * PASSO + desl);
  }

  static RenderTexture rt;
  static readonly Dictionary<string, Object[]> cache = new Dictionary<string, Object[]>();
  static Material cinza;

  static void Foto(Camera cam, string nome, StringBuilder sb) {
    cam.targetTexture = rt; cam.Render();
    var prev = RenderTexture.active; RenderTexture.active = rt;
    var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
    RenderTexture.active = prev; File.WriteAllBytes($"{SAI}/{nome}.png", t.EncodeToPNG()); Object.DestroyImmediate(t);
    sb.AppendLine($"foto: {SAI}/{nome}.png");
  }
  static Light[] Luzes(Scene s) {
    float[] it = { 0.8f, 0.3f, 0.3f, 0.2f };
    Color[] c = { new Color(1f, 0.96f, 0.9f), new Color(0.85f, 0.9f, 1f), Color.white, new Color(0.8f, 0.85f, 0.95f) };
    var l = new Light[4];
    for (int k = 0; k < 4; k++) { var go = new GameObject("luz" + k); SceneManager.MoveGameObjectToScene(go, s); l[k] = go.AddComponent<Light>(); l[k].type = LightType.Directional; l[k].intensity = it[k]; l[k].color = c[k]; l[k].shadows = LightShadows.None; }
    return l;
  }
  static void Apontar(Light[] l, Camera cam) {
    var f = cam.transform.forward; var r = cam.transform.right; var u = Vector3.up;
    l[0].transform.rotation = Quaternion.LookRotation(f - u * 0.7f + r * 0.45f); l[1].transform.rotation = Quaternion.LookRotation(f - u * 0.2f - r * 0.6f);
    l[2].transform.rotation = Quaternion.LookRotation(-f - u * 0.5f); l[3].transform.rotation = Quaternion.LookRotation(f + u * 0.6f);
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
  static Transform CorpoDe(PipaVerse.PipaDecorativa d) => d.transform.Find("Corpo");
  static bool EhRabiola(MeshFilter mf) => mf.name == "Rabiola" || (mf.name == "Linha" && mf.sharedMesh.bounds.min.y < -0.5f);
  static IEnumerable<(MeshFilter, Vector3)> Pontos(Transform corpo, int max) {
    foreach (var mf in corpo.GetComponentsInChildren<MeshFilter>(true)) {
      if (mf.sharedMesh == null || mf.transform.parent == null || mf.transform.parent.name != "LOD0") continue;
      var vs = mf.sharedMesh.vertices; var M = mf.transform.localToWorldMatrix; int passo = Mathf.Max(1, vs.Length / max);
      for (int i = 0; i < vs.Length; i += passo) yield return (mf, M.MultiplyPoint3x4(vs[i]));
    }
  }
  /// silhueta da pipa vista de frente (sem a rabiola e sem as linhas do cabresto/rabiola): caixa no plano do painel (y, z)
  static Rect Silhueta(Transform corpo) {
    float y0 = float.MaxValue, y1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
    foreach (var (mf, w) in Pontos(corpo, 4000)) { if (mf.name == "Rabiola" || mf.name == "Linha") continue; y0 = Mathf.Min(y0, w.y); y1 = Mathf.Max(y1, w.y); z0 = Mathf.Min(z0, w.z); z1 = Mathf.Max(z1, w.z); }
    return Rect.MinMaxRect(z0, y0, z1, y1);
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Directory.CreateDirectory(SAI); var sb = new StringBuilder(); var ci = System.Globalization.CultureInfo.InvariantCulture;
    var partes = ARG.Split('|'); string modo = partes[0];
    string arq = modo == "depois" && partes.Length > 1 ? partes[1] : CTX + "contexto_cenario.json";
    float xNovo = modo == "simular" && partes.Length > 1 ? float.Parse(partes[1], ci) : float.NaN;
    rt = new RenderTexture(1600, 1000, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; rt.Create();
    cinza = new Material(Shader.Find("Universal Render Pipeline/Lit")); cinza.SetColor("_BaseColor", new Color(0.6f, 0.6f, 0.6f));
    PipaVerse.PipaDecorativa.RecarregarAjustes();
    var ctx = JObject.Parse(File.ReadAllText(arq));
    var pc = EditorSceneManager.NewPreviewScene(); var pm = EditorSceneManager.NewPreviewScene();
    try {
      sb.AppendLine($"===== modo {ARG} | contexto {arq}");
      int nm = 0, nf = 0;
      foreach (var m in ctx["malhas"]) {
        var mesh = Ref<Mesh>(m["mesh"]); if (mesh == null) { nf++; continue; }
        var g = Novo(pc, (string)m["nome"]); Pos(g.transform, m["m"]);
        g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterials = m["mats"].Select(x => Ref<Material>(x) ?? cinza).ToArray(); nm++;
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
      var painel = pipas.Where(x => x.name.StartsWith("PipaRealista_Painel_")).OrderBy(x => x.name).ToList(); var noPainel = new HashSet<PipaVerse.PipaDecorativa>(painel);
      if (!float.IsNaN(xNovo)) {
        foreach (var pd in painel) {
          var nmz = pd.name.Substring("PipaRealista_Painel_".Length).Split('_'); int lin = int.Parse(nmz[0]), col = int.Parse(nmz[1]);
          pd.transform.position = Layout(lin, col, xNovo);
        }
        sb.AppendLine($"simulado: painel em quincôncio, passo {PASSO} m, fileiras ±{PASSO * 0.25f} m, centro x {xNovo}");
      }
      foreach (var pd in painel) sb.AppendLine($"   pos {pd.name}: {pd.transform.position.x.ToString("F3", ci)}; {pd.transform.position.y.ToString("F3", ci)}; {pd.transform.position.z.ToString("F3", ci)}");
      foreach (var pd in decs) pd.Montar();
      var fm = pm.GetPhysicsScene();
      var sil = pipas.ToDictionary(p => p, p => Silhueta(CorpoDe(p)));
      // ---- medição
      int ruins = 0, semRab = 0, curtas = 0, ruinsPainel = 0, comRabPainel = 0; var rel = new StringBuilder();
      float folgaMin = float.MaxValue, folgaMax = 0f, rabMeia = 0f;
      foreach (var pd in pipas) {
        var t = pd.transform; var corpo = CorpoDe(pd); bool ehPainel = noPainel.Contains(pd);
        var R = corpo.TransformPoint(new Vector3(0f, 0.05f, 0.15f));
        int dentro = 0, nv = 0, cobre = 0, velaViz = 0; float pior = 0f, piorAmarr = 0f; float rabMin = float.MaxValue; bool temRab = false; string onde = "", quem = "";
        float costas = float.MinValue;   // x de mundo mais "para trás" (para o painel) da pipa sem rabiola/linhas
        foreach (var (mf, w) in Pontos(corpo, 1500)) {
          bool rab = EhRabiola(mf); temRab |= rab; nv++;
          if (rab) { rabMin = Mathf.Min(rabMin, w.y); if (ehPainel) rabMeia = Mathf.Max(rabMeia, Mathf.Abs(w.z - t.position.z)); }
          else if (mf.name != "Linha") costas = Mathf.Max(costas, w.x);
          var dlt = w - R; float dist = dlt.magnitude;
          if (dist > 1e-4f && fm.Raycast(R, dlt / dist, out var hit, dist, ~0, QueryTriggerInteraction.Ignore)) {
            float prof = dist - hit.distance; float ly = corpo.InverseTransformPoint(w).y;
            if (!rab && ly > 0.55f && prof <= 0.008f) { piorAmarr = Mathf.Max(piorAmarr, prof); continue; }
            dentro++; if (prof > pior) { pior = prof; onde = (rab ? "rabiola" : mf.name) + "→" + hit.collider.name; }
          }
          foreach (var o in pipas) {
            if (o == pd) continue;
            // "cobrir": vista de frente (painel: ao longo de x), o ponto cai dentro da silhueta da outra (as do painel: no mesmo plano)
            var s = sil[o]; bool mesmaParede = ehPainel && noPainel.Contains(o);
            if (mesmaParede && rab && s.Contains(new Vector2(w.z, w.y))) { cobre++; quem = o.name.Replace("PipaRealista_", ""); }
            var l = CorpoDe(o).InverseTransformPoint(w);
            if (!rab && mf.name == "Vela" && Mathf.Abs(l.z) < 0.02f && Mathf.Abs(l.x) < 0.42f && l.y > -0.45f && l.y < 0.48f) velaViz++;
            if (rab && !mesmaParede && Mathf.Abs(l.z) < 0.02f && Mathf.Abs(l.x) < 0.42f && l.y > -0.45f && l.y < 0.48f) { cobre++; quem = o.name.Replace("PipaRealista_", ""); }
          }
        }
        float compr = temRab ? corpo.TransformPoint(new Vector3(0f, -0.45f, 0f)).y - rabMin : 0f;
        // rabiola inteira = as peças com a escala pedida (o AjustarRabiola encolhe as que não cabem)
        float esc = pd.comRabiola ? pd.escalaRabiola : 0.3f; bool inteira = temRab;
        foreach (var mf in corpo.GetComponentsInChildren<MeshFilter>(true)) if (mf.name == "Rabiola" && Mathf.Abs(mf.transform.localScale.x - esc) > 1e-4f) inteira = false;
        if (!temRab) semRab++; else if (!inteira) curtas++;
        bool ok = dentro == 0 && cobre == 0 && velaViz == 0 && (inteira || !ehPainel); if (!ok) ruins++;   // fora do painel a rabiola curta é a do 1D (carretéis)
        float folga = PAINEL_X - costas;
        if (ehPainel) { if (!ok) ruinsPainel++; if (inteira) comRabPainel++; folgaMin = Mathf.Min(folgaMin, folga); folgaMax = Mathf.Max(folgaMax, folga); }
        var sp = sil[pd];
        if (ehPainel || !ok)
          rel.AppendLine($"   {pd.name}: rabiola {(temRab ? $"{compr * 100f:F1} cm {(inteira ? "INTEIRA" : "ENCURTADA")}" : "SEM (não coube)")} | malha×entorno {dentro}/{nv} (pior {pior * 1000f:F0} mm {onde}) | rabiola cobre outra pipa {cobre}{(cobre > 0 ? " (" + quem + ")" : "")} | vela×vela {velaViz}" +
            (ehPainel ? $" | costas→painel {folga * 1000f:F0} mm | silhueta z {sp.xMin:F3}..{sp.xMax:F3} y {sp.yMin:F3}..{sp.yMax:F3}" : "") + (ok ? "" : "  <-- FALHA"));
      }
      // pipa × pipa e dentro do painel (silhueta)
      int sobre = 0, foraPainel = 0;
      for (int i = 0; i < painel.Count; i++) {
        var a = sil[painel[i]]; if (a.xMin < PAINEL_Z0 || a.xMax > PAINEL_Z1 || a.yMin < PAINEL_Y0 || a.yMax > PAINEL_Y1) { foraPainel++; sb.AppendLine($"   fora do painel: {painel[i].name}"); }
        for (int j = i + 1; j < painel.Count; j++) if (a.Overlaps(sil[painel[j]])) { sobre++; sb.AppendLine($"   silhuetas se sobrepõem: {painel[i].name} × {painel[j].name}"); }
      }
      sb.AppendLine($"PAINEL: {painel.Count} pipas | com rabiola INTEIRA: {comRabPainel} de {painel.Count} | com falha: {ruinsPainel} | silhuetas sobrepostas: {sobre} | silhueta fora do painel: {foraPainel} | costas→painel {folgaMin * 1000f:F0}..{folgaMax * 1000f:F0} mm | meia largura da rabiola {rabMeia * 1000f:F0} mm");
      sb.AppendLine($"TODAS as pipas de cenário deste contexto: {pipas.Count} | com falha: {ruins} | sem rabiola: {semRab} | encurtadas: {curtas}");
      sb.Append(rel);
      // ---- fotos (mesmas câmeras no antes / simulado / depois)
      var cam = Novo(pc, "cam").AddComponent<Camera>(); cam.scene = pc; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.74f, 0.88f);
      cam.fieldOfView = 50f; cam.nearClipPlane = 0.02f; cam.farClipPlane = 200f; cam.targetTexture = rt; var luzes = Luzes(pc);
      void Tirar(string n, Vector3 de, Vector3 para, float fov) { cam.fieldOfView = fov; cam.transform.position = de; cam.transform.LookAt(para); Apontar(luzes, cam); Foto(cam, modo + "_" + n, sb); }
      var c = new Vector3(29.715f, 1.70f, 53.08f);
      Tirar("painel_inteiro", c + new Vector3(-3.4f, 0.05f, 0f), c, 50f);
      Tirar("perto_cima", new Vector3(28.45f, 2.15f, 52.85f), new Vector3(29.715f, 2.0f, 53.0f), 50f);
      Tirar("perto_baixo", new Vector3(28.5f, 1.35f, 53.25f), new Vector3(29.715f, 1.2f, 53.1f), 50f);
      Tirar("perfil", new Vector3(29.25f, 1.75f, 54.95f), new Vector3(29.74f, 1.65f, 52.6f), 55f);
    } finally { EditorSceneManager.ClosePreviewScene(pc); EditorSceneManager.ClosePreviewScene(pm); rt.Release(); Object.DestroyImmediate(cinza); }
    return sb.ToString();
  }
}
