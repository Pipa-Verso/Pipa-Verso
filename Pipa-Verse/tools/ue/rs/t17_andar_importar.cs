// t17 rodada6 (13/11/2026) — importa o andar NOVO do jogador (2,6 m/s, andar_2m6 do genies_andar_2m6_APROVAR_2026-11-13.blend):
// Assets/PipaVerse/Animacoes/Genies/genies_andar_jogador.fbx → Resources/AnimacoesJogadorGenies/andar_jogador.anim, com OS MESMOS
// ajustes do Editor/ImportarClipesGenies.cs (Humanoid do próprio esqueleto Genies, sem compressão, twist 0,5, sem esticar, tudo
// "Bake Into Pose", loop). O andar.anim antigo NÃO muda: é o dos moradores (AndarGenies, MultidaoGenies, Personagem.Classificar).
// Rodar com: bash rs.sh t17_andar_importar.cs 300   (fora do Play, com a trava do Unity) — o aplicar.sh faz isso.
using UnityEngine; using UnityEditor; using System.Linq; using System.IO;
public static class Script {
  const string FBX = "Assets/PipaVerse/Animacoes/Genies/genies_andar_jogador.fbx";
  const string ANIM = "Assets/PipaVerse/Resources/AnimacoesJogadorGenies/andar_jogador.anim";
  const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada6_andar/unity_importar.txt";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "Play/compilando: nada feito";
    string r;
    try {
      AssetDatabase.ImportAsset(FBX, ImportAssetOptions.ForceSynchronousImport);
      var mi = AssetImporter.GetAtPath(FBX) as ModelImporter; if (mi == null) return "ERRO sem " + FBX;
      mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
      mi.importAnimation = true; mi.resampleCurves = true; mi.animationCompression = ModelImporterAnimationCompression.Off;
      var hd = mi.humanDescription; hd.upperArmTwist = 0.5f; hd.lowerArmTwist = 0.5f; hd.upperLegTwist = 0.5f; hd.lowerLegTwist = 0.5f;
      hd.armStretch = 0f; hd.legStretch = 0f; mi.humanDescription = hd;
      var clips = mi.defaultClipAnimations;
      foreach (var c in clips) {
        c.loopTime = true; c.loopPose = true;
        c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true;
        c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true; c.heightFromFeet = false;
      }
      mi.clipAnimations = clips; mi.SaveAndReimport();
      var av = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<Avatar>().FirstOrDefault();
      var fonte = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
      if (fonte == null) return "ERRO sem clipe no FBX";
      var clip = Object.Instantiate(fonte); clip.name = "andar_jogador";
      AssetDatabase.DeleteAsset(ANIM); AssetDatabase.CreateAsset(clip, ANIM); AssetDatabase.SaveAssets();
      r = $"IMPORTADO {ANIM}: avatar humano={(av != null && av.isValid && av.isHuman)} humanMotion={clip.humanMotion} dur={clip.length:F4}s loop={clip.isLooping} averageSpeed={clip.averageSpeed.magnitude:F3}";
    } catch (System.Exception e) { r = "ERRO " + e; }
    File.WriteAllText(LOG, r); return r;
  }
}
