// agente C2 (setores-2) 04/11/2026: TESTE EM PLAY NA CÓPIA — gera a v6 e divide em cenas de setor SALVANDO a ReeloCity e registrando
// os Addressables (a cena e o AddressableAssetsData originais estão em tools/agentes_2026-11-04/setores-2/backup_copia e voltam depois).
using UnityEditor; using UnityEngine;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: fora do Play";
    var a = PipaVerse.Web.WebSetores.GerarV6(true);
    var b = PipaVerse.Web.WebSetoresCenas.Dividir(true);
    var aa = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
    int i = aa.DataBuilders.FindIndex(x => x is UnityEditor.AddressableAssets.Build.DataBuilders.BuildScriptFastMode);
    if (i >= 0) aa.ActivePlayModeDataBuilderIndex = i;
    return a.Split('|')[0] + " || " + b + " || modo Play Addressables " + i;
  }
}
