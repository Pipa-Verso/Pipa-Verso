// [08/10/2026] Eduardo #3 ("aqui tem que ter árvores e não vasos de planta"): canteiros de terra da praça cívica da Arena
// (Entrada_Canteiro_meio_*, Praca_Canteiro_*) estavam com vasos (PlantaGLB instanciados). Saem os vasos de cima de canteiro e
// cada canteiro ganha árvores realistas (malha LajeNova_v2_LN_Vegetacao, folha recortada) a cada ~6 m no eixo maior, 5–6,5 m de
// altura, com colisor no tronco. Raiz: ReeloCityBairros/Arvores_canteiros (recriada). Repetível.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  Physics.SyncTransforms(); var s = "";
  bool Canteiro(Collider c) { if (!c) return false; var n = c.name.ToLower(); var r = c.GetComponent<Renderer>(); var mats = r ? string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name.ToLower())) : "";
    return (n.Contains("canteiro") || n.Contains("jardineira") || mats.Contains("terra") || mats.Contains("solo")) && !n.Contains("preenchimento"); }
  var canteiros = new HashSet<Collider>(); int tirados = 0;
  foreach (var ab in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsSortMode.None)) {
    string cam = AssetDatabase.GetAssetPath(ab.Dados); var b = ab.Dados.bytes; int p = 0; int tir = 0;
    var saida = new MemoryStream(); var w = new BinaryWriter(saida);
    for (int q = 0; q < ab.Pecas.Length && p < b.Length; q++) {
      int n = System.BitConverter.ToInt32(b, p); p += 4; var fica = new List<byte[]>(); bool vaso = ab.Pecas[q].Perto != null && ab.Pecas[q].Perto.name.StartsWith("PlantaGLB");
      for (int i = 0; i < n; i++) {
        var bloco = new byte[64]; System.Array.Copy(b, p, bloco, 0, 64);
        var pos = new Vector3(System.BitConverter.ToSingle(b, p + 12), System.BitConverter.ToSingle(b, p + 28), System.BitConverter.ToSingle(b, p + 44)); p += 64;
        bool sai = false;
        if (vaso && Physics.Raycast(pos + Vector3.up * 0.4f, Vector3.down, out var h, 1.2f, ~0, QueryTriggerInteraction.Ignore) && Canteiro(h.collider)) { sai = true; canteiros.Add(h.collider); }
        if (sai) tir++; else fica.Add(bloco); }
      w.Write(fica.Count); foreach (var f in fica) w.Write(f); }
    if (p < b.Length) w.Write(b, p, b.Length - p);
    if (tir > 0) { var full = Path.GetFullPath(cam); if (!File.Exists(full + ".bak_canteiros")) File.Copy(full, full + ".bak_canteiros"); File.WriteAllBytes(full, saida.ToArray()); AssetDatabase.ImportAsset(cam); ab.Carregar(); }
    tirados += tir; }
  s += $"vasos tirados de canteiro {tirados} ({canteiros.Count} canteiros); ";
  // árvores
  var modelo = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).First(m => m.sharedMesh && m.sharedMesh.name == "LajeNova_v2_LN_Vegetacao");
  var mr = modelo.GetComponent<MeshRenderer>(); var mb = modelo.sharedMesh.bounds;
  var raizCidade = GameObject.Find("ReeloCityBairros").transform; var velho = raizCidade.Find("Arvores_canteiros"); if (velho) Object.DestroyImmediate(velho.gameObject);
  var raiz = new GameObject("Arvores_canteiros").transform; raiz.SetParent(raizCidade, false);
  var rnd = new System.Random(808); int na = 0;
  foreach (var c in canteiros) {
    var bb = c.bounds; bool emX = bb.size.x >= bb.size.z; float comp = emX ? bb.size.x : bb.size.z; int k = Mathf.Max(1, Mathf.RoundToInt(comp / 6f));
    for (int i = 0; i < k; i++) {
      float t = (i + 0.5f) / k; var xz = emX ? new Vector3(Mathf.Lerp(bb.min.x, bb.max.x, t), 0, bb.center.z) : new Vector3(bb.center.x, 0, Mathf.Lerp(bb.min.z, bb.max.z, t));
      if (!c.Raycast(new Ray(xz + Vector3.up * 50, Vector3.down), out var h, 100f)) continue;
      float alt = 5f + (float)rnd.NextDouble() * 1.5f; float esc = alt / mb.size.y;
      var g = new GameObject("Arvore_canteiro_" + na++); g.transform.SetParent(raiz, false);
      g.transform.position = h.point - Vector3.up * (mb.min.y * esc) - Vector3.up * 0.05f; g.transform.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0); g.transform.localScale = Vector3.one * esc;
      g.AddComponent<MeshFilter>().sharedMesh = modelo.sharedMesh; g.AddComponent<MeshRenderer>().sharedMaterials = mr.sharedMaterials;
      var cap = g.AddComponent<CapsuleCollider>(); cap.radius = 0.25f / esc; cap.height = 3f / esc; cap.center = new Vector3(mb.center.x, mb.min.y + 1.5f / esc, mb.center.z);
      GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic); } }
  s += $"árvores plantadas {na}";
  var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); return s; } }
