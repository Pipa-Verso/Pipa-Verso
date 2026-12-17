// 11/11/2026 (tarefa 1): cria Resources/UI/ConfigInstrucaoLoja.asset com os padrões (só se não existir). Recusa em Play.
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "recusado: play/compilando";
  const string P = "Assets/PipaVerse/Resources/UI/ConfigInstrucaoLoja.asset";
  if (AssetDatabase.LoadAssetAtPath<PipaVerse.UI.ConfigInstrucaoLoja>(P) != null) return "já existe " + P;
  if (!AssetDatabase.IsValidFolder("Assets/PipaVerse/Resources/UI")) AssetDatabase.CreateFolder("Assets/PipaVerse/Resources", "UI");
  var c = ScriptableObject.CreateInstance<PipaVerse.UI.ConfigInstrucaoLoja>();
  AssetDatabase.CreateAsset(c, P); AssetDatabase.SaveAssets();
  var l = AssetDatabase.LoadAssetAtPath<PipaVerse.UI.ConfigInstrucaoLoja>(P);
  return "criado " + P + " lojas=" + l.lojas.Length + " seg=" + l.segundosNaTela + " vezes=" + l.vezesPorLoja;
} }
