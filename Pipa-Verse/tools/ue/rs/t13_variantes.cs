// T13 20/10 — cores do reboco das casas de favela da Laje Nova (CasasNovas/LajeNova_Favela). Rodar DEPOIS do otimiza_glb:
// cada casa (nome termina em _<hex>) troca os materiais CF_Reboco_* (menos o cru) por uma cópia com a cor (baseColorFactor
// × textura de reboco comprimida). Atômico: salva a cena. Só com play=False.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var raiz = GameObject.Find("ReeloCityBairros")?.transform.Find("CasasNovas/LajeNova_Favela"); if (!raiz) return "ERRO: sem LajeNova_Favela";
  const string D = "Assets/PipaVerse/Cenario/CasasFavelaLN/Materiais"; if (!AssetDatabase.IsValidFolder(D)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/CasasFavelaLN", "Materiais");
  var cache = new Dictionary<string, Material>(); int trocas = 0, casas = 0; var props = new HashSet<string>();
  foreach (Transform casa in raiz) {
    var hex = casa.name.Substring(casa.name.LastIndexOf('_') + 1); if (!ColorUtility.TryParseHtmlString("#" + hex, out var cor)) continue; casas++;
    foreach (var r in casa.GetComponentsInChildren<MeshRenderer>(true)) {
      var ms = r.sharedMaterials; bool mud = false;
      for (int i = 0; i < ms.Length; i++) {
        var m = ms[i]; if (!m || !m.name.StartsWith("CF_Reboco_") || m.name.Contains("cru")) continue;
        string baseN = m.name.Replace("_compr", "").Split('_').Take(3).Aggregate((a, b) => a + "_" + b);
        string k = baseN + "_" + hex;
        if (!cache.TryGetValue(k, out var nm)) {
          string cam = D + "/" + k + ".mat"; nm = AssetDatabase.LoadAssetAtPath<Material>(cam);
          if (!nm) { nm = new Material(m) { name = k }; foreach (var p in new[] { "baseColorFactor", "_BaseColor", "_Color" }) if (nm.HasProperty(p)) { nm.SetColor(p, cor); props.Add(p); } AssetDatabase.CreateAsset(nm, cam); }
          cache[k] = nm; }
        ms[i] = nm; mud = true; trocas++; }
      if (mud) r.sharedMaterials = ms; } }
  AssetDatabase.SaveAssets();
  var cena = raiz.gameObject.scene; EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
  return $"casas {casas}, trocas {trocas}, materiais {cache.Count}, props [{string.Join(",", props)}], salvo={salvo}";
} }
