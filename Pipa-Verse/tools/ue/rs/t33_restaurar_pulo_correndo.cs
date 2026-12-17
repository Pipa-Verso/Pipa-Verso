// T33 29/10/2026: regenera pular_correndo.anim e andar.anim (Resources/AnimacoesJogadorGenies) a partir dos FBX do Blender
// que o ImportarClipesGenies usa (pular_correndo_APROVADA 05/10; andar_natural 30/09). O build de 21/10 (BuildWindows ->
// PrepararAnimacoesGenies) tinha trocado os dois pelos Quaternius Jump_Loop/Walk_Loop. Mantém o GUID (CopySerialized).
using System.Linq; using UnityEditor; using UnityEngine;
public static class Script {
  static string Um(string fbx, string nome) {
    string dst = "Assets/PipaVerse/Resources/AnimacoesJogadorGenies/" + nome + ".anim";
    var mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
    if (mi == null) return nome + ": sem fbx";
    var fonte = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
    if (fonte == null || !fonte.humanMotion) return nome + ": sem clipe humanoide no fbx";
    var alvo = AssetDatabase.LoadAssetAtPath<AnimationClip>(dst);
    if (alvo == null) return nome + ": sem destino";
    string antes = $"antes dur={alvo.length:F3}s";
    var copia = Object.Instantiate(fonte);
    EditorUtility.CopySerialized(copia, alvo);
    alvo.name = nome;
    Object.DestroyImmediate(copia);
    EditorUtility.SetDirty(alvo);
    return $"{nome}: {antes} | fbx {System.IO.Path.GetFileName(fbx)} tipo={mi.animationType} | depois dur={alvo.length:F3}s fps={alvo.frameRate} humano={alvo.humanMotion} loop={alvo.isLooping} guid={AssetDatabase.AssetPathToGUID(dst)}";
  }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO play/compilando";
    var r = Um("Assets/PipaVerse/Animacoes/Genies/genies_pular_correndo.fbx", "pular_correndo") + "\n"
          + Um("Assets/PipaVerse/Animacoes/Genies/genies_andar_natural.fbx", "andar");
    AssetDatabase.SaveAssets();
    return r;
  }
}
