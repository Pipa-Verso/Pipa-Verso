// 30/10/2026 T32 — travessias APROVADAS (tornozelo): reimporta os FBX novos (mesmo .meta) e copia o clipe para os .anim
// existentes com CopySerialized (mesmo GUID). Fora do Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: abortado";
    const string G = "Assets/PipaVerse/Animacoes/Genies/", R = "Assets/PipaVerse/Resources/AnimacoesJogadorGenies/";
    var sb = new StringBuilder();
    foreach (var n in new[] { "045", "085", "135", "200" })
    {
      var fbx = G + "genies_travessia_" + n + ".fbx"; var dst = R + "travessia_" + n + ".anim";
      AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
      var fonte = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
      var alvo = AssetDatabase.LoadAssetAtPath<AnimationClip>(dst);
      if (fonte == null || alvo == null) { sb.Append($"{n}: falta fonte/alvo | "); continue; }
      string guid0 = AssetDatabase.AssetPathToGUID(dst), nome = alvo.name;
      EditorUtility.CopySerialized(fonte, alvo); alvo.name = nome; EditorUtility.SetDirty(alvo);
      sb.Append($"{n}: dur {alvo.length:F3}s humano={alvo.humanMotion} guid igual={AssetDatabase.AssetPathToGUID(dst) == guid0} | ");
    }
    AssetDatabase.SaveAssets();
    return sb.ToString();
  }
}
