using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// 01/12/2026 (Eduardo, vídeo do andar: braços abertos "de avião", quase sem balanço, passo curto e rápido — "procura no unity
    /// assets essa animação base e use o que temos no unity pra esse andar"): copia o Walk_Loop da Quaternius (Quaternius_UAL.fbx,
    /// Humanoid; no .meta o avatar está em pose T de verdade: braços a 0,5° da horizontal) para
    /// Resources/AnimacoesJogadorGenies/andar_natural.anim — o andar do jogador (Jogador.ANDAR_NOVO) e dos NPCs
    /// (Personagem.ANDAR_NOVO_NPC). Braço solto junto ao corpo, balanço de verdade, 90 passos/min a 1×.
    ///
    /// Roda sozinho quando o editor carrega (e ao voltar do Play) se o .anim ainda não existe; nunca sobrescreve sozinho
    /// (o menu refaz à força). Enquanto o .anim não existe, o jogo segue com o andar_jogador, como antes.
    /// No lugar: giro, altura e XZ da raiz assados na pose com base no original (os mesmos do .meta da Quaternius); loop como no FBX.
    /// </summary>
    [InitializeOnLoad]
    public static class ExtrairAndarQuaternius
    {
        const string Fbx = "Assets/PipaVerse/Animacoes/Quaternius/Quaternius_UAL.fbx";
        const string Pasta = "Assets/PipaVerse/Resources/AnimacoesJogadorGenies";
        /// <summary>Take do FBX (sem o "Rig|") → nome do clipe em Resources.</summary>
        static readonly (string take, string nome)[] Clipes = { ("Walk_Loop", "andar_natural") };

        static ExtrairAndarQuaternius()
        {
            EditorApplication.delayCall += Tentar;
            EditorApplication.playModeStateChanged += e => { if (e == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Tentar; };
        }

        static string Caminho(string nome) => Pasta + "/" + nome + ".anim";

        static void Tentar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (Clipes.All(c => File.Exists(Caminho(c.nome)))) return;
            if (!File.Exists(Fbx)) return;
            Extrair(false);
        }

        [MenuItem("Pipa Verse/Animações/Extrair andar Quaternius (andar_natural)")]
        static void Menu() => Extrair(true);

        /// <summary>Copia os clipes que faltam (ou todos, com <paramref name="sobrescrever"/>) do FBX da Quaternius.</summary>
        public static void Extrair(bool sobrescrever)
        {
            var tudo = AssetDatabase.LoadAllAssetsAtPath(Fbx);
            var avatar = tudo.OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
            {
                Debug.LogWarning("ANDAR_QUATERNIUS: " + Fbx + " sem avatar Humanoid válido; nada extraído (o jogo segue com o andar_jogador)");
                return;
            }
            var fontes = tudo.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            Directory.CreateDirectory(Pasta);
            var log = new StringBuilder();
            bool mudou = false;
            foreach (var (take, nome) in Clipes)
            {
                var caminho = Caminho(nome);
                var existente = AssetDatabase.LoadAssetAtPath<AnimationClip>(caminho);
                if (existente != null && !sobrescrever) continue;
                var fonte = fontes.FirstOrDefault(c => c.name.Substring(c.name.LastIndexOf('|') + 1) == take);
                if (fonte == null || !fonte.humanMotion) { log.AppendLine($"{nome}: take {take} ausente ou não Humanoid no FBX"); continue; }
                var clipe = Object.Instantiate(fonte);
                clipe.name = nome;
                var cfg = AnimationUtility.GetAnimationClipSettings(fonte);   // loop do FBX (Loop Time ligado)
                cfg.loopTime = true;
                cfg.loopBlendOrientation = true; cfg.loopBlendPositionY = true; cfg.loopBlendPositionXZ = true;   // assado na pose (no lugar)
                cfg.keepOriginalOrientation = true; cfg.keepOriginalPositionY = true; cfg.keepOriginalPositionXZ = true;
                cfg.heightFromFeet = false; cfg.mirror = false;
                AnimationUtility.SetAnimationClipSettings(clipe, cfg);
                if (existente != null)
                {
                    EditorUtility.CopySerialized(clipe, existente);
                    existente.name = nome;
                    EditorUtility.SetDirty(existente);
                    Object.DestroyImmediate(clipe);
                }
                else AssetDatabase.CreateAsset(clipe, caminho);
                mudou = true;
                log.AppendLine($"{nome} ← {fonte.name}: humano={fonte.humanMotion} dur={fonte.length:F3}s loop={cfg.loopTime}");
            }
            if (mudou) AssetDatabase.SaveAssets();
            if (log.Length > 0) Debug.Log("ANDAR_QUATERNIUS\n" + log);
        }
    }
}
