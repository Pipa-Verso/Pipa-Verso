// 29/11/2026 (i04) — desfaz o i04_aplicar.cs: volta ao ícone padrão do Unity (antes do i04 o ProjectSettings.asset tinha
// m_BuildTargetIcons: [] — nenhum ícone em nenhuma plataforma). Rodar ANTES do `aplicar.py --desfazer` (que apaga a textura):
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i04_icone/i04_desfazer.cs" 120
using UnityEngine; using UnityEditor; using UnityEditor.Build; using System.IO;
public static class Script {
  const string GUID = "083c5a1e6fcf41e7ad798ceb33cca296";
  public static string Run() {
    PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new Texture2D[1], IconKind.Any);
    var tam = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any);
    PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new Texture2D[tam.Length], IconKind.Any);
    AssetDatabase.SaveAssets();
    string ps = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), "ProjectSettings/ProjectSettings.asset"));
    int noDisco = ps.Split(new[] { GUID }, System.StringSplitOptions.None).Length - 1;
    return "OK i04 desfeito: Default Icon e " + tam.Length + " vagas do Standalone vazias; guid no ProjectSettings.asset: " + noDisco + " (esperado 0)";
  }
}
