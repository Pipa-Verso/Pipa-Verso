using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Bibliotecas de animação Humanoid (Quaternius UAL, Kevin Iglesias, VanillaLoop) em
    /// Assets/PipaVerse/Animacoes/: importa como Humanoid, com conversão de eixo assada e
    /// loop nos clipes cujo nome termina em _Loop (como pede o guia da Quaternius).
    /// </summary>
    public class ImportarAnimacoesHumanoides : AssetPostprocessor
    {
        // só a Quaternius: os pacotes da Asset Store já vêm configurados como Humanoid
        const string Pasta = "Assets/PipaVerse/Animacoes/Quaternius/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Pasta)) return;
            var imp = (ModelImporter)assetImporter;
            imp.bakeAxisConversion = true;
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Pasta)) return;
            var imp = (ModelImporter)assetImporter;
            var clipes = imp.clipAnimations;
            if (clipes == null || clipes.Length == 0) clipes = imp.defaultClipAnimations;
            foreach (var c in clipes)
            {
                bool loop = c.name.EndsWith("_Loop") || c.name.ToLower().Contains("loop") || c.name.ToLower().Contains("idle") || c.name.ToLower().Contains("walk") || c.name.ToLower().Contains("run");
                c.loopTime = loop;
                c.loopPose = false;
                // animação no lugar: raiz presa (o jogo move o personagem)
                c.lockRootRotation = true;
                c.keepOriginalOrientation = true;
                c.lockRootHeightY = true;
                c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = true;
                c.keepOriginalPositionXZ = true;
            }
            imp.clipAnimations = clipes;
        }
    }
}
