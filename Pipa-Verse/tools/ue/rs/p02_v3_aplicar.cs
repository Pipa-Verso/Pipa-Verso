// 25/11/2026 (P02_V3) — FORA do Play. Reversível: cópia dos .mat em tools/pedidos_2026-11-23/p02_pista_concreto/copia_v3/ e ARG "reverter".
// ARG = "aplicar T S" (t da tinta 0..1 entre NEU e AZ; S = lisura do concreto da pista) | "reverter".
// Causa (provada fora do Unity, ver RELATORIO): o concreto de referência da cidade (Rua_Calcada = Concrete026) tem lisura média 0,475
// (Concrete026_MetalSuave.png, canal A) e reflete o ambiente; a pista tinha lisura 0,12 (quase fosca) e por isso seguia só a luz laranja do sol;
// a tinta azul do albedo compensava ao sol mas aparecia nas faces que só recebem luz ambiente (laterais na sombra = azul-escuro).
//  1) Concreto_skate: tinta t e lisura S (mesma resposta de reflexo da calçada).
//  2) Concreto_skate_obst (novo): cópia do Concreto_skate com a textura na escala do piso (1/6: junta a cada 3 m). Os obstáculos
//     (Skate_ledge_*, Skate_funbox, Skate_mureta, Skate_corrimao_*) têm UV de 1/m e repetiam a junta a cada 0,5 m.
//     Troca só as vagas que eram Concreto_skate nessas peças, em ReeloCity + Perto_13_1 + Medio_6_0.
//  3) Laje Nova: MAT_Pista_{Piso,ConcretoLiso,ConcretoLateral}_Laje (cópias) com tinta própria (fator LAJE) e a mesma lisura S, só na
//     instância da pista da Laje (a mais perto de (-80; 225)) em ReeloCity. Centro e Vila continuam com os originais.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  const string M = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/";
  const string R = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Materials/";
  const string CIDADE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string PERTO = "Assets/PipaVerse/Gerado/Cidade/Setores/Perto_13_1.unity";
  const string MEDIO = "Assets/PipaVerse/Gerado/Cidade/Setores/Medio_6_0.unity";
  const string COPIA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p02_pista_concreto/copia_v3/";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p02_pista_concreto/medidas/v3_aplicar.txt";
  static readonly Color NEU = new Color(0.877f, 0.896f, 0.926f), AZ = new Color(0.80f, 1.00f, 1.35f);
  // Laje: R−B 34 contra 44 da calçada perto com t=0,5; na praça Δt=0,1 mudou R−B ~5 → t_laje = 0,3 (fator relativo ao original)
  const float T_LAJE = 0.3f;
  static readonly string[] OBST = { "Skate_ledge", "Skate_funbox", "Skate_mureta", "Skate_corrimao" };
  static readonly string[] REELO = { "MAT_Pista_Piso", "MAT_Pista_ConcretoLiso", "MAT_Pista_ConcretoLateral" };
  static readonly float[] REELO_BASE = { 0.87f, 0.895f, 0.88f };
  static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static void L(string s) { log.AppendLine(s); }
  static string Abs(string p) => "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/" + p;

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: só fora do Play";
    var a = ARG.Split(' '); log.Clear(); L("P02_V3 aplicar " + ARG + " " + System.DateTime.Now);
    if (a[0] == "reverter") return Reverter();
    float t = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), s = float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture);
    // cópia de segurança (uma vez só: a primeira é a de antes do V3)
    System.IO.Directory.CreateDirectory(COPIA);
    foreach (var p in new[] { M + "Concreto_skate.mat" }.Concat(REELO.Select(n => R + n + ".mat")))
      { var d = COPIA + System.IO.Path.GetFileName(p); if (!System.IO.File.Exists(d)) System.IO.File.Copy(Abs(p), d); }
    // 1) concreto da praça
    var c = Color.Lerp(NEU, AZ, t); var cs = AssetDatabase.LoadAssetAtPath<Material>(M + "Concreto_skate.mat");
    Cor(cs, c, s); L($"Concreto_skate: cor {c} lisura {s}");
    // 2) obstáculos com a escala do piso
    string po = M + "Concreto_skate_obst.mat"; var ob = AssetDatabase.LoadAssetAtPath<Material>(po);
    if (ob == null) { AssetDatabase.CopyAsset(M + "Concreto_skate.mat", po); ob = AssetDatabase.LoadAssetAtPath<Material>(po); }
    ob.CopyPropertiesFromMaterial(cs); var esc = new Vector2(1f / 6f, 1f / 6f);
    ob.SetTextureScale("_BaseMap", esc); ob.SetTextureScale("_MainTex", esc); EditorUtility.SetDirty(ob);
    L($"Concreto_skate_obst: escala da textura {esc} (junta a cada 3 m como o piso)");
    foreach (var sp in new[] { CIDADE, PERTO, MEDIO }) {
      var sc = Abrir(sp, out bool abriu); int n = 0;
      foreach (var tr in Todos(sc)) {
        if (!OBST.Any(o => tr.name.StartsWith(o))) continue; var mr = tr.GetComponent<MeshRenderer>(); if (mr == null) continue;
        var ms = mr.sharedMaterials; bool mudou = false;
        for (int k = 0; k < ms.Length; k++) if (ms[k] == cs) { ms[k] = ob; mudou = true; n++; }
        if (mudou) { mr.sharedMaterials = ms; EditorUtility.SetDirty(mr); }
      }
      if (n > 0) { EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); }
      L($"{sp}: {n} vagas Concreto_skate -> Concreto_skate_obst"); Fechar(sc, abriu);
    }
    // 3) Laje Nova com material próprio
    var cl = Color.Lerp(NEU, AZ, T_LAJE); var fl = new Color(cl.r / NEU.r, cl.g / NEU.g, cl.b / NEU.b);
    var troca = new Dictionary<Material, Material>();
    for (int k = 0; k < REELO.Length; k++) {
      string o = R + REELO[k] + ".mat", d = R + REELO[k] + "_Laje.mat";
      if (AssetDatabase.LoadAssetAtPath<Material>(d) == null) AssetDatabase.CopyAsset(o, d);
      var mo = AssetDatabase.LoadAssetAtPath<Material>(o); var md = AssetDatabase.LoadAssetAtPath<Material>(d);
      md.CopyPropertiesFromMaterial(mo); float b = REELO_BASE[k];
      Cor(md, new Color(b * fl.r, b * fl.g, b * fl.b), s); troca[mo] = md; L($"{REELO[k]}_Laje: cor {md.GetColor("_BaseColor")} lisura {s}");
    }
    { var sc = Abrir(CIDADE, out bool abriu);
      // agrupa por raiz de prefab: a instância cujo centro fica mais perto de (-80; 225)
      var grupos = new Dictionary<GameObject, List<MeshRenderer>>();
      foreach (var tr in Todos(sc)) { var mr = tr.GetComponent<MeshRenderer>(); if (mr == null || !mr.sharedMaterials.Any(m => m != null && troca.ContainsKey(m))) continue;
        var raiz = PrefabUtility.GetOutermostPrefabInstanceRoot(tr.gameObject) ?? tr.root.gameObject;
        if (!grupos.TryGetValue(raiz, out var lst)) grupos[raiz] = lst = new List<MeshRenderer>(); lst.Add(mr); }
      var alvo = new Vector3(-80f, 0f, 225f); GameObject laje = null; float md0 = 1e9f;
      foreach (var g in grupos) { var cen = g.Value.Aggregate(Vector3.zero, (acc, r) => acc + r.bounds.center) / g.Value.Count; float d = Vector2.Distance(new Vector2(cen.x, cen.z), new Vector2(alvo.x, alvo.z));
        L($"   instância {g.Key.name} centro {cen} ({g.Value.Count} peças) a {d:F0} m da Laje"); if (d < md0) { md0 = d; laje = g.Key; } }
      int n = 0;
      if (laje != null && md0 < 80f) foreach (var mr in grupos[laje]) { var ms = mr.sharedMaterials; for (int k = 0; k < ms.Length; k++) if (ms[k] != null && troca.ContainsKey(ms[k])) { ms[k] = troca[ms[k]]; n++; } mr.sharedMaterials = ms; EditorUtility.SetDirty(mr); }
      L($"Laje: instância {(laje ? laje.name : "NENHUMA")} a {md0:F0} m, {n} vagas trocadas para *_Laje");
      if (n > 0) { EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); } Fechar(sc, abriu); }
    AssetDatabase.SaveAssets();
    System.IO.File.WriteAllText(LOG, log.ToString());
    return log.ToString().Replace("\n", " | ");
  }
  static void Cor(Material m, Color c, float s) { var x = new Color(c.r, c.g, c.b, 1f); m.SetColor("_BaseColor", x); m.SetColor("_Color", x); m.SetFloat("_Smoothness", s); m.SetFloat("_Glossiness", s); EditorUtility.SetDirty(m); }
  static string Reverter() {
    // materiais voltam da cópia; as vagas trocadas voltam ao original
    foreach (var f in System.IO.Directory.GetFiles(COPIA, "*.mat")) { var n = System.IO.Path.GetFileName(f); string p = n.StartsWith("MAT_") ? R + n : M + n; System.IO.File.Copy(f, Abs(p), true); L("restaurado " + p); }
    AssetDatabase.Refresh();
    var cs = AssetDatabase.LoadAssetAtPath<Material>(M + "Concreto_skate.mat"); var ob = AssetDatabase.LoadAssetAtPath<Material>(M + "Concreto_skate_obst.mat");
    var volta = new Dictionary<Material, Material>(); if (ob) volta[ob] = cs;
    foreach (var n in REELO) { var d = AssetDatabase.LoadAssetAtPath<Material>(R + n + "_Laje.mat"); if (d) volta[d] = AssetDatabase.LoadAssetAtPath<Material>(R + n + ".mat"); }
    foreach (var sp in new[] { CIDADE, PERTO, MEDIO }) { var sc = Abrir(sp, out bool abriu); int k0 = 0;
      foreach (var tr in Todos(sc)) { var mr = tr.GetComponent<MeshRenderer>(); if (mr == null) continue; var ms = mr.sharedMaterials; bool mu = false;
        for (int k = 0; k < ms.Length; k++) if (ms[k] != null && volta.ContainsKey(ms[k])) { ms[k] = volta[ms[k]]; mu = true; k0++; } if (mu) { mr.sharedMaterials = ms; EditorUtility.SetDirty(mr); } }
      if (k0 > 0) { EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); } L($"{sp}: {k0} vagas devolvidas"); Fechar(sc, abriu); }
    AssetDatabase.SaveAssets(); System.IO.File.WriteAllText(LOG, log.ToString()); return log.ToString().Replace("\n", " | ");
  }
  static Scene Abrir(string path, out bool abriu) {
    abriu = false;
    for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.path == path) return s; }
    abriu = true; return EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
  }
  static void Fechar(Scene s, bool abriu) { if (abriu) EditorSceneManager.CloseScene(s, true); }
  static IEnumerable<Transform> Todos(Scene s) { foreach (var r in s.GetRootGameObjects()) foreach (var t in r.GetComponentsInChildren<Transform>(true)) yield return t; }
}
