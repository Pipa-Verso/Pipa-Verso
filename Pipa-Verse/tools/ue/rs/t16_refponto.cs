// t16 (02/12/2026): devolve o m_LocalReferencePoint do LODGroup das 3 PF_pista_skate_* ao valor de antes (y=3.160667),
// que o SetLODs da limpeza recalculou. Fonte e núcleo.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.IO;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO";
  var sb = new StringBuilder();
  foreach (var caminho in new[] { "Assets/PipaVerse/Cenas/ReeloCity.unity", "Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity" }) {
    var cena = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Single);
    foreach (var t in cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name.StartsWith("PF_pista_skate_"))) {
      var lg = t.GetComponent<LODGroup>(); if (!lg) continue; var s = lg.size; lg.localReferencePoint = new Vector3(0f, 3.160667f, 0f); lg.size = s; EditorUtility.SetDirty(lg);
      sb.AppendLine($"{caminho} {t.name} ref={lg.localReferencePoint.y:F6} size={lg.size:F6} nulos={lg.GetLODs().Sum(l => l.renderers.Count(r => r == null))}"); }
    EditorSceneManager.MarkSceneDirty(cena); sb.AppendLine("salvo=" + EditorSceneManager.SaveScene(cena));
  }
  var marca = "Assets/PipaVerse/Gerado/Cidade/geracao.json"; var fi = new FileInfo(Path.GetFullPath("Assets/PipaVerse/Cenas/ReeloCity.unity"));
  var txt = File.ReadAllText(marca);
  txt = System.Text.RegularExpressions.Regex.Replace(txt, @"""fonteBytes"": \d+", "\"fonteBytes\": " + fi.Length);
  txt = System.Text.RegularExpressions.Regex.Replace(txt, @"""fonteData"": \d+", "\"fonteData\": " + fi.LastWriteTimeUtc.Ticks);
  File.WriteAllText(marca, txt); AssetDatabase.ImportAsset(marca);
  sb.AppendLine($"marca EmDia={PipaVerse.EditorTools.Cidade.GeradorCidade.EmDia(out var porque)} ({porque})");
  return sb.ToString(); } }
