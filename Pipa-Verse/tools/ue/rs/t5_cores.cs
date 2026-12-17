// [20/10/2026 T5] Eduardo: "variar as cores das casas" da Laje Nova (não tinha sido feito: na Casa2 a variante trocava o
// Materiais.017, que tem 1 m² — invisível; as cores c1..c5 eram saturadas demais). Aqui:
//  - materiais compartilhados (poucos, SRP Batcher; sem MaterialPropertyBlock): 10 cores de tinta de fachada brasileira,
//    T5_Reboco_<cor> (reboco chapiscado), T5_Casa1_<cor> (reboco manchado da Casa1), T5_Casa3_<cor> (atlas da fachada).
//  - Casa1: Materiais.002 (reboco) = T5_Casa1_<cor>; tijolo (Materiais) fica aparente ou vira T5_Reboco_<cor>.
//  - Casa2: Materiais.006 (parede da fachada, conferido por raio em Play) = T5_Reboco_<cor>; .007 (cinta/laje) fica concreto; tijolo (Materiais.008) aparente ou rebocado; .017 volta ao original.
//  - Casa3: parede_fachada = T5_Casa3_<cor>.
//  - Vizinhas (centros a < 18 m) nunca com a mesma cor; ~35% das Casa1/Casa2 com tijolo aparente.
// Só CasasNovas/LajeNova e LajeNova_mais (Predio1 fora). @ARG@ = listar | aplicar
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const string PASTA = "Assets/PipaVerse/Cenario/CasasNovas/CoresLaje";
  const string FONTE = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T5/texturas/";
  static readonly string[] CORES = { "branco_gelo", "creme", "amarelo_palha", "ocre", "pessego", "terracota", "rosa_antigo", "verde_agua", "azul_colonial", "verde_oliva" };
  static readonly Color32[] RGB = { new Color32(234,230,219,255), new Color32(232,216,178,255), new Color32(226,200,132,255), new Color32(204,158,84,255), new Color32(228,172,134,255),
    new Color32(182,108,78,255), new Color32(205,150,146,255), new Color32(158,198,178,255), new Color32(148,178,198,255), new Color32(160,168,118,255) };

  static Texture2D Tex(string nome) {
    var dst = PASTA + "/" + nome + ".png";
    if (!System.IO.File.Exists(dst)) { System.IO.File.Copy(FONTE + nome + ".png", dst); AssetDatabase.ImportAsset(dst); }
    var ti = (TextureImporter)AssetImporter.GetAtPath(dst);
    if (ti.maxTextureSize != 1024 || ti.textureCompression != TextureImporterCompression.Compressed || ti.streamingMipmaps != true) {
      ti.maxTextureSize = 1024; ti.textureCompression = TextureImporterCompression.Compressed; ti.mipmapEnabled = true; ti.streamingMipmaps = true; ti.sRGBTexture = true; ti.SaveAndReimport(); }
    return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
  }
  static Material Mat(string nome, Material modelo, Texture2D tex, Color cor) {
    var p = PASTA + "/" + nome + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
    if (!m) { m = new Material(modelo); m.name = nome; AssetDatabase.CreateAsset(m, p); }
    m.SetTexture("baseColorTexture", tex); m.SetColor("baseColorFactor", cor); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
  }
  static Material Achar(string rel) => AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/CasasNovas/Comprimido/" + rel + ".mat");

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool aplicar = "@ARG@" == "aplicar";
    var raiz = GameObject.Find("ReeloCityBairros"); var cena = raiz.scene; var cn = raiz.transform.Find("CasasNovas");
    var casas = new List<Transform>();
    foreach (var g in new[] { "LajeNova", "LajeNova_mais" }) foreach (Transform t in cn.Find(g)) if (t.name.Contains("Vila_Casa")) casas.Add(t);
    // sorteio das cores sem repetir vizinhas
    Dictionary<Transform,int> cor = null; Dictionary<Transform,bool> tijolo = null; int[] uso = null; int iguais = 0, semente = 0;
    for (semente = 2010; semente < 2210; semente++) {
    var rng = new System.Random(semente); var ordem = casas.OrderBy(_ => rng.Next()).ToList();
    cor = new Dictionary<Transform, int>(); tijolo = new Dictionary<Transform, bool>();
    uso = new int[CORES.Length];
    foreach (var t in ordem) {
      var viz = cor.Where(kv => Vector2.Distance(new Vector2(kv.Key.position.x, kv.Key.position.z), new Vector2(t.position.x, t.position.z)) < 18f).Select(kv => kv.Value).ToHashSet();
      var livres = Enumerable.Range(0, CORES.Length).Where(i => !viz.Contains(i)).ToList();
      if (livres.Count == 0) livres = Enumerable.Range(0, CORES.Length).ToList();
      int min = livres.Min(i => uso[i]); var melhores = livres.Where(i => uso[i] <= min + 2).ToList();
      int c = melhores[rng.Next(melhores.Count)]; cor[t] = c; uso[c]++; tijolo[t] = rng.NextDouble() < 0.35;
    }
    // conferência: pares de vizinhas com a mesma cor
    iguais = 0; foreach (var a in casas) foreach (var b in casas) if (a != b && cor[a] == cor[b] && Vector2.Distance(new Vector2(a.position.x, a.position.z), new Vector2(b.position.x, b.position.z)) < 18f) iguais++;
      if (iguais == 0) break;
    }
    var sb = new StringBuilder($"{casas.Count} casas (semente {semente}); vizinhas(<18 m) com mesma cor: {iguais / 2} pares; uso por cor: " + string.Join(", ", CORES.Select((n, i) => n + "=" + uso[i])) + $"; tijolo aparente {tijolo.Count(k => k.Value)}");
    if (!aplicar) return sb.ToString();

    // (cena já salva pelo t5_desvirar logo antes, com a trava T5)
    if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/CasasNovas", "CoresLaje");
    var m002 = Achar("Vila_Casa1/Materiais_002_compr"); var m007 = Achar("Vila_Casa2/Materiais_007_compr"); var mFach = Achar("Vila_Casa3/parede_fachada_compr"); var m017 = Achar("Vila_Casa2/Materiais_017_compr");
    if (!m002 || !m007 || !mFach || !m017) return "ERRO: material original não achado";
    var t1 = Tex("T5_Reboco_Vila_Casa1"); var t2 = Tex("T5_Reboco_Vila_Casa2");
    var mReb = new Material[CORES.Length]; var mC1 = new Material[CORES.Length]; var mC3 = new Material[CORES.Length];
    for (int i = 0; i < CORES.Length; i++) {
      mReb[i] = Mat("T5_Reboco_" + CORES[i], m007, t2, RGB[i]);
      mC1[i] = Mat("T5_Casa1_" + CORES[i], m002, t1, RGB[i]);
      mC3[i] = Mat("T5_Casa3_" + CORES[i], mFach, Tex("T5_Vila_Casa3_fachada_" + CORES[i]), Color.white);
    }
    AssetDatabase.SaveAssets();
    var reg = new StringBuilder(); int trocas = 0;
    foreach (var t in casas) {
      int c = cor[t]; bool tj = tijolo[t];
      foreach (var r in t.GetComponentsInChildren<Renderer>(true)) {
        var ms = r.sharedMaterials; bool mud = false;
        for (int s = 0; s < ms.Length; s++) {
          var n = ms[s] ? ms[s].name : ""; Material novo = null;
          if (n == "Materiais_002_compr" || n.StartsWith("Vila_Casa1_v") || n.StartsWith("T5_Casa1_")) novo = mC1[c];
          else if (n == "Materiais_compr" && t.name.Contains("Vila_Casa1") || (n.StartsWith("T5_Reboco_") && t.name.Contains("Vila_Casa1"))) novo = tj ? Achar("Vila_Casa1/Materiais_compr") : mReb[c];
          else if (n == "Materiais_006_compr" || (n.StartsWith("T5_Reboco_") && t.name.Contains("Vila_Casa2") && r.name.Contains("Materiais.006"))) novo = mReb[c];
          else if (n.StartsWith("T5_Reboco_") && t.name.Contains("Vila_Casa2") && r.name.Contains("Materiais.007")) novo = m007;   // cinta da laje fica concreto
          else if (n == "Materiais_008_compr" || (n.StartsWith("T5_Reboco_") && r.name.Contains("Materiais.008"))) novo = tj ? Achar("Vila_Casa2/Materiais_008_compr") : mReb[c];
          else if (n.StartsWith("Vila_Casa2_v")) novo = m017;
          else if (n == "parede_fachada_compr" || n.StartsWith("Vila_Casa3_v") || n.StartsWith("T5_Casa3_")) novo = mC3[c];
          if (novo && novo != ms[s]) { ms[s] = novo; mud = true; trocas++; }
        }
        if (mud) { Undo.RecordObject(r, "cores"); r.sharedMaterials = ms; }
      }
      reg.Append($"\n{t.parent.name}/{t.name}\t{CORES[c]}\t{(t.name.Contains("Casa3") ? "-" : tj ? "tijolo aparente" : "rebocada")}\t{t.position.x:F1};{t.position.y:F1};{t.position.z:F1}");
    }
    EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T5/cores_aplicadas.txt", sb + reg.ToString());
    return sb + $" | trocas de slot {trocas}, salvo={salvo}, !u!115={u115}";
  }
}
