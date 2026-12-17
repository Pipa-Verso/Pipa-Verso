// t15 limpeza (02/12/2026, item 15): depois de apagar SM_Postes_PISTA_SkateReelo das 3 pistas, tira as sobras que apontavam para ele:
// (1) a entrada vazia (renderer nulo) no LODGroup de PF_pista_skate_*; (2) overrides gravados na instância do FBX para o objeto apagado.
// Não mexe em mais nada. Fonte e núcleo. MODO seco/aplicar. (cópia do t16_limpar.cs do item 16 trocando o alvo)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.IO;
public static class Script {
  const string MODO = "aplicar";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    var setup = EditorSceneManager.GetSceneManagerSetup(); var sb = new StringBuilder(); sb.AppendLine("MODO=" + MODO);
    foreach (var caminho in new[] { "Assets/PipaVerse/Cenas/ReeloCity.unity", "Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity" }) {
      var cena = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Single); sb.AppendLine(caminho);
      var pistas = cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name.StartsWith("PF_pista_skate_")).ToList();
      foreach (var p in pistas) {
        var lg = p.GetComponent<LODGroup>();
        if (lg) { var lods = lg.GetLODs(); int nulos = lods.Sum(l => l.renderers.Count(r => r == null));
          sb.AppendLine($"  {p.name} LODGroup nulos={nulos}");
          if (MODO == "aplicar" && nulos > 0) { for (int i = 0; i < lods.Length; i++) lods[i].renderers = lods[i].renderers.Where(r => r != null).ToArray(); lg.SetLODs(lods); EditorUtility.SetDirty(lg); } }
        var fbx = p.Find("SM_Pista_PISTA_SkateReelo"); if (!fbx || !PrefabUtility.IsOutermostPrefabInstanceRoot(fbx.gameObject)) { sb.AppendLine("  sem instância do FBX"); continue; }
        var mods = PrefabUtility.GetPropertyModifications(fbx.gameObject);
        bool DoPoste(PropertyModification m) { var o = m.target; var go = o is Component c ? c.gameObject : o as GameObject; return go && go.name == "SM_Postes_PISTA_SkateReelo"; }
        var sobras = mods.Where(DoPoste).ToList();
        foreach (var m in sobras) sb.AppendLine($"    sobra: {m.target.GetType().Name}.{m.propertyPath} = {(m.objectReference ? m.objectReference.name : m.value)}");
        if (MODO == "aplicar" && sobras.Count > 0) { PrefabUtility.SetPropertyModifications(fbx.gameObject, mods.Where(m => !DoPoste(m)).ToArray()); EditorUtility.SetDirty(fbx.gameObject); }
        sb.AppendLine($"  {p.name}: overrides={mods.Length} sobras do SM_Postes={sobras.Count} SM_Postes na cena={(fbx.Find("SM_Postes_PISTA_SkateReelo") != null)}");
      }
      if (MODO == "aplicar") { EditorSceneManager.MarkSceneDirty(cena); sb.AppendLine("  salvo=" + EditorSceneManager.SaveScene(cena)); }
    }
    if (MODO == "aplicar") {
      var marca = "Assets/PipaVerse/Gerado/Cidade/geracao.json"; var fi = new FileInfo(Path.GetFullPath("Assets/PipaVerse/Cenas/ReeloCity.unity"));
      var txt = File.ReadAllText(marca);
      txt = System.Text.RegularExpressions.Regex.Replace(txt, @"""fonteBytes"": \d+", "\"fonteBytes\": " + fi.Length);
      txt = System.Text.RegularExpressions.Regex.Replace(txt, @"""fonteData"": \d+", "\"fonteData\": " + fi.LastWriteTimeUtc.Ticks);
      File.WriteAllText(marca, txt); AssetDatabase.ImportAsset(marca);
      sb.AppendLine($"marca geracao.json: EmDia={PipaVerse.EditorTools.Cidade.GeradorCidade.EmDia(out var porque)} ({porque})");
    }
    try { if (setup != null && setup.Length > 0 && setup.Any(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(setup); } catch { }
    return sb.ToString();
  }
}
