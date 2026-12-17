// t16 (02/12/2026, Eduardo: "Esses grafites pode remover"; foto item16_grafite.png = macaco MAT_Pix_5 circulado + tag preto MAT_Pix_3).
// APAGA o objeto SM_Pix_PISTA_SkateReelo (as pixações que sobraram depois do T24 de 23/11: MAT_Pix_9, MAT_Pix_5, MAT_Pix_3, malha
// SM_Pix_PISTA_SkateReelo_sem7) de dentro das instâncias do FBX SM_Pista_PISTA_SkateReelo das 3 pistas (Laje, Vila, Centro).
// LEI tirar = apagar: o GameObject sai da cena (remoção do objeto da instância do prefab do modelo), nada é escondido nem trocado.
// Não mexe em concreto, metal, postes, colisores, materiais nem no FBX. Faz na FONTE (Cenas/ReeloCity.unity) e no NÚCLEO gerado
// (Gerado/Cidade/ReeloCity.unity, onde a pista fica no Play por setores) e acerta geracao.json só se os setores estavam em dia antes.
// MODO: "seco" = só lista; "aplicar" = apaga e grava.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.IO; using System.Collections.Generic;
public static class Script {
  const string MODO = "@ARG@";
  const string NOME = "SM_Pix_PISTA_SkateReelo";
  static string Cam(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }
  static List<Transform> Alvos(UnityEngine.SceneManagement.Scene c) =>
    c.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name == NOME).ToList();
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) { var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); if (s.isDirty) return "ERRO: cena " + s.path + " com mudança sem salvar"; }
    var setup = EditorSceneManager.GetSceneManagerSetup();
    var sb = new StringBuilder(); sb.AppendLine("MODO=" + MODO);
    bool emDiaAntes = PipaVerse.EditorTools.Cidade.GeradorCidade.EmDia(out var porqueAntes);
    sb.AppendLine("setores antes: EmDia=" + emDiaAntes + " (" + porqueAntes + ")");
    foreach (var caminho in new[] { "Assets/PipaVerse/Cenas/ReeloCity.unity", "Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity" }) {
      var cena = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Single);
      var alvos = Alvos(cena);
      sb.AppendLine($"{caminho}: {alvos.Count} objeto(s) {NOME}");
      // outros renderers com material de pixação (para não deixar nenhum grafite para trás na pista)
      foreach (var r in cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)))
        if (r.name != NOME && r.sharedMaterials.Any(m => m && m.name.StartsWith("MAT_Pix"))) sb.AppendLine("  OUTRO com MAT_Pix: " + Cam(r.transform));
      int apagados = 0;
      foreach (var t in alvos) {
        var r = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null;
        sb.AppendLine($"  {Cam(t)} filhos={t.childCount} comps={string.Join(",", t.GetComponents<Component>().Select(c => c.GetType().Name))} instancia={PrefabUtility.IsPartOfPrefabInstance(t.gameObject)} malha={(m ? m.name : "-")} mats={(r ? string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "null")) : "-")} centro={(r ? r.bounds.center.ToString("F2") : "-")}");
        if (MODO != "aplicar") continue;
        var go = t.gameObject;
        try { Undo.DestroyObjectImmediate(go); } catch (System.Exception e) { sb.AppendLine("    Undo.DestroyObjectImmediate falhou: " + e.Message); }
        if (go != null) { try { Selection.objects = new Object[] { go }; Unsupported.DeleteGameObjectSelection(); } catch (System.Exception e) { sb.AppendLine("    DeleteGameObjectSelection falhou: " + e.Message); } }
        if (go == null) apagados++; else sb.AppendLine("    ERRO: continua na cena");
      }
      if (MODO != "aplicar") continue;
      int resta = Alvos(cena).Count;
      sb.AppendLine($"  apagados={apagados} restam={resta}");
      if (resta != 0) { sb.AppendLine("  NÃO SALVO (restou objeto) -> recarregando sem salvar"); EditorSceneManager.OpenScene(caminho, OpenSceneMode.Single); return sb.ToString(); }
      EditorSceneManager.MarkSceneDirty(cena);
      sb.AppendLine("  salvo=" + EditorSceneManager.SaveScene(cena));
    }
    if (MODO == "aplicar" && !emDiaAntes) sb.AppendLine("marca NÃO mexida: setores já desatualizados antes (outra mudança na fonte)");
    if (MODO == "aplicar" && emDiaAntes) {
      var marca = "Assets/PipaVerse/Gerado/Cidade/geracao.json"; var fi = new FileInfo(Path.GetFullPath("Assets/PipaVerse/Cenas/ReeloCity.unity"));
      var txt = File.ReadAllText(marca);
      txt = System.Text.RegularExpressions.Regex.Replace(txt, @"""fonteBytes"": \d+", "\"fonteBytes\": " + fi.Length);
      txt = System.Text.RegularExpressions.Regex.Replace(txt, @"""fonteData"": \d+", "\"fonteData\": " + fi.LastWriteTimeUtc.Ticks);
      File.WriteAllText(marca, txt); AssetDatabase.ImportAsset(marca);
      sb.AppendLine($"marca geracao.json: EmDia={PipaVerse.EditorTools.Cidade.GeradorCidade.EmDia(out var porque)} ({porque})");
    }
    try { if (setup != null && setup.Length > 0 && setup.Any(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(setup); } catch (System.Exception e) { sb.AppendLine("cenas de antes não voltaram: " + e.Message); }
    return sb.ToString();
  }
}
