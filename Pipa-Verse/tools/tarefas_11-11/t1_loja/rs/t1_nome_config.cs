// 11/11/2026 (tarefa 1): o CopySerialized zerou o m_Name do asset; devolve o nome. Recusa em Play.
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "recusado";
  const string P = "Assets/PipaVerse/Resources/UI/ConfigInstrucaoLoja.asset";
  var a = AssetDatabase.LoadAssetAtPath<PipaVerse.UI.ConfigInstrucaoLoja>(P); a.name = "ConfigInstrucaoLoja"; EditorUtility.SetDirty(a); AssetDatabase.SaveAssets();
  var r = Resources.Load<PipaVerse.UI.ConfigInstrucaoLoja>("UI/ConfigInstrucaoLoja");
  return "nome=" + r.name + " barbearia=" + (r.De("barbearia") != null) + " lojas=" + r.lojas.Length; } }
