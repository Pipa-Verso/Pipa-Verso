// 18/11/2026 tarefa 3: grava no asset Resources/UI/ConfigInstrucaoLoja os padrões novos da classe (dica de canto, textos curtos).
// Fora do Play. Os campos "quando aparece" (18 s, 3 vezes, 0,4 s, H) já eram iguais aos padrões e continuam.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "recusado: play/compilando";
  const string P = "Assets/PipaVerse/Resources/UI/ConfigInstrucaoLoja.asset";
  var a = AssetDatabase.LoadAssetAtPath<PipaVerse.UI.ConfigInstrucaoLoja>(P); if (a == null) return "sem asset";
  string antes = $"antes larg={a.largura} topo={a.margemTopo} seg={a.segundosNaTela} vezes={a.vezesPorLoja} tecla={a.teclaAjuda} passos_pipas={a.De("pipas")?.passos.Length}";
  var d = ScriptableObject.CreateInstance<PipaVerse.UI.ConfigInstrucaoLoja>();
  d.segundosNaTela = a.segundosNaTela; d.vezesPorLoja = a.vezesPorLoja; d.atrasoAoEntrar = a.atrasoAoEntrar; d.teclaAjuda = a.teclaAjuda;
  string nome = a.name; EditorUtility.CopySerialized(d, a); a.name = nome; Object.DestroyImmediate(d);
  EditorUtility.SetDirty(a); AssetDatabase.SaveAssetIfDirty(a);
  return antes + $" | depois larg={a.largura} topo={a.margemTopo} esq={a.margemEsquerda} fade={a.segundosFade} fontes={a.fonteTitulo}/{a.fontePasso}/{a.fonteRodape} sobre='{a.sobretitulo}' lojas={a.lojas.Length} passos_pipas={a.De("pipas").passos.Length}";
} }
