using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>Extrai clipes Humanoid para o player; nenhuma instância ou rig Meshy participa.</summary>
    public static class PrepararAnimacoesGenies
    {
        const string Q = "Assets/PipaVerse/Animacoes/Quaternius/Quaternius_UAL.fbx";
        const string Pasta = "Assets/PipaVerse/Resources/AnimacoesJogadorGenies";

        [MenuItem("Pipa Verse/Animações/Preparar player Genies independente")]
        public static void Gerar()
        {
            Directory.CreateDirectory(Pasta);
            AssetDatabase.Refresh();
            Copiar(Q, "Idle_Loop", "idle", true);
            Copiar(Q, "Idle_Loop", "idle_peso", true);
            Copiar(Q, "Walk_Loop", "andar", true);
            Copiar(Q, "Sprint_Loop", "correr", true);
            Copiar(Q, "Jump_Loop", "pular", true);
            Copiar(Q, "Jump_Loop", "pular_correndo", true);
            Copiar(Q, "Sitting_Enter", "sentar", false);
            Copiar(Q, "Sitting_Idle_Loop", "sentado", true);
            Copiar(Q, "Sitting_Exit", "levantar", false);
            Copiar(Q, "Idle_Torch_Loop", "segurar_alto", true);
            // Os braços da pipa recebem alvos no rig Genies depois desta base de repouso.
            // ("recolher" vem do Blender: ImportarClipesGenies, recolher_pipa_APROVADA)
            foreach (var nome in new[] { "pipa_parado", "puxar_linha" })
                Copiar(Q, "Idle_Loop", nome, true);
            Copiar("Assets/PipaVerse/Animacoes/Genies/genies_pegar_chao_genies.fbx", null, "pegar_chao", false);
            // 29/10/2026 (T33): o build chama este Gerar; ele NAO mexe mais no Jogador da cena (antes limpava
            // Personagem.clipes e apagava filhos com Animator, PesNoChao e SemPenetracao, e salvava a cena).
            AssetDatabase.SaveAssets();
            Debug.Log("GENIES_CLIPES_DIRETOS_OK 14 clipes humanoides sem rig intermediario");
        }

        static void Copiar(string origem, string take, string nome, bool loop)
        {
            var fonte = AssetDatabase.LoadAllAssetsAtPath(origem).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__") &&
                    (take == null || c.name.Substring(c.name.LastIndexOf('|') + 1) == take));
            if (fonte == null || !fonte.humanMotion)
                throw new InvalidOperationException("Clipe Humanoid ausente: " + origem + " / " + take);
            var clipe = UnityEngine.Object.Instantiate(fonte);
            clipe.name = nome;
            var cfg = AnimationUtility.GetAnimationClipSettings(clipe);
            cfg.loopTime = loop;
            cfg.loopBlend = loop;
            cfg.keepOriginalOrientation = true;
            cfg.keepOriginalPositionXZ = true;
            cfg.loopBlendOrientation = true;
            cfg.loopBlendPositionXZ = true;
            cfg.loopBlendPositionY = true;
            AnimationUtility.SetAnimationClipSettings(clipe, cfg);
            var caminho = Pasta + "/" + nome + ".anim";
            var existente = AssetDatabase.LoadAssetAtPath<AnimationClip>(caminho);
            // 29/10/2026 (T33): só CRIA o clipe que falta. Nunca sobrescreve: o build (BuildWindows.Gerar chama este Gerar)
            // de 21/10 trocou o pular_correndo_APROVADA e o andar_natural do Blender (ImportarClipesGenies) pelos
            // Quaternius Jump_Loop/Walk_Loop, e o pulo correndo virou o pulo andando.
            if (existente == null) AssetDatabase.CreateAsset(clipe, caminho);
            else UnityEngine.Object.DestroyImmediate(clipe);
        }
    }
}
