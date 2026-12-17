// 11/11/2026 (tarefa 1, barbearia): regrava Resources/UI/ConfigInstrucaoLoja.asset com os padrões novos da classe
// (o asset foi criado hoje com os padrões e ninguém mexeu; backup em tools/tarefas_11-11/t1_loja/antes/barbearia/). Recusa em Play.
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "recusado: play/compilando";
  const string P = "Assets/PipaVerse/Resources/UI/ConfigInstrucaoLoja.asset";
  var a = AssetDatabase.LoadAssetAtPath<PipaVerse.UI.ConfigInstrucaoLoja>(P); if (a == null) return "sem asset";
  var n = ScriptableObject.CreateInstance<PipaVerse.UI.ConfigInstrucaoLoja>();
  EditorUtility.CopySerialized(n, a); Object.DestroyImmediate(n); a.name = "ConfigInstrucaoLoja";   // o CopySerialized zera o m_Name
  EditorUtility.SetDirty(a); AssetDatabase.SaveAssets();
  var ids = ""; foreach (var l in a.lojas) ids += l.id + " ";
  return "atualizado nome=" + a.name + " sobre_barb=" + a.De("barbearia").sobretitulo + " lojas=" + ids + "| barbearia=" + (a.De("barbearia") != null) + " rodape=" + a.rodapeTeclado;
} }
