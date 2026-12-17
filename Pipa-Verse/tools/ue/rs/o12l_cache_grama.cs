// O12L (16/11): apaga do cache dos setores (Gerado/PisosCelula e MalhasSetor) os pedaços do gramado (Chao_grama_cidade_subestacao),
// que foi aplainado sob o beira-mar; a geração refaz os pedaços a partir da malha atual.
using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var g = AssetDatabase.AssetPathToGUID("Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Chao_grama_cidade_subestacao.asset"); int n = 0;
  foreach (var d in new[] { "Assets/PipaVerse/Gerado/PisosCelula", "Assets/PipaVerse/Gerado/MalhasSetor" })
    foreach (var f in System.IO.Directory.GetFiles(d, g + "_*.asset")) if (AssetDatabase.DeleteAsset(f.Replace(System.IO.Path.DirectorySeparatorChar, '/'))) n++;
  AssetDatabase.SaveAssets(); return $"pedaços apagados {n}"; } }
