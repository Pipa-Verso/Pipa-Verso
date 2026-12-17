// 29/11/2026 (i04) — ícone do jogo (pedido do Eduardo: "Esse vai ser o novo ícone do jogo para substituir o padrão do Unity quando
// compilarmos"). Roda no editor do PROJETO ORIGINAL, depois do `aplicar.py --aplicar` (que põe a textura em Assets):
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i04_icone/i04_aplicar.cs" 120
// O que faz: PlayerSettings.SetIcons com Assets/PipaVerse/UI/Icone/pipaverso_icon.png
//   - NamedBuildTarget.Unknown  = "Default Icon" do Player Settings (1 vaga)
//   - NamedBuildTarget.Standalone = todas as vagas do Windows/Mac/Linux (GetIconSizes: 1024..16) — o Unity monta o .ico do .exe
//     a partir delas (janela e barra de tarefas usam o mesmo ícone do .exe)
// e grava as ProjectSettings (AssetDatabase.SaveAssets). Devolve o que ficou e se o guid já está no ProjectSettings.asset do disco.
// Não mexe em cena, prefab, nem em outra configuração.
using UnityEngine; using UnityEditor; using UnityEditor.Build; using System.IO; using System.Linq;
public static class Script {
  const string ICONE = "Assets/PipaVerse/UI/Icone/pipaverso_icon.png";
  const string GUID = "083c5a1e6fcf41e7ad798ceb33cca296";
  public static string Run() {
    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ICONE);
    if (tex == null) {
      AssetDatabase.ImportAsset(ICONE, ImportAssetOptions.ForceUpdate);
      tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ICONE);
    }
    if (tex == null) return "ERRO: textura " + ICONE + " não encontrada (rodou o aplicar.py --aplicar com o Unity fechado?)";
    if (AssetDatabase.AssetPathToGUID(ICONE) != GUID) return "ERRO: guid da textura " + AssetDatabase.AssetPathToGUID(ICONE) + " diferente do esperado " + GUID;
    PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
    var tam = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any);
    PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(tex, tam.Length).ToArray(), IconKind.Any);
    AssetDatabase.SaveAssets();
    var d = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
    var s = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Any);
    string ps = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), "ProjectSettings/ProjectSettings.asset"));
    int noDisco = ps.Split(new[] { GUID }, System.StringSplitOptions.None).Length - 1;
    return "OK i04: textura " + tex.width + "x" + tex.height + " (" + ICONE + ")"
      + "\n  Default Icon: " + string.Join(",", d.Select(t => t ? t.name : "nulo"))
      + "\n  Standalone " + tam.Length + " vagas [" + string.Join(",", tam) + "]: " + s.Count(t => t == tex) + " com o ícone"
      + "\n  ProjectSettings.asset no disco cita o guid " + noDisco + " vez(es) (esperado " + (1 + tam.Length) + ")"
      + (noDisco == 1 + tam.Length ? "" : "  <- AINDA NÃO GRAVADO: Arquivo > Save Project e rode de novo");
  }
}
