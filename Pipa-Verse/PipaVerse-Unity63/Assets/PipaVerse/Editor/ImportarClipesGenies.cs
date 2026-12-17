using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Importa como Humanoid (avatar do próprio esqueleto Genies) as animações feitas no Blender e gera os clipes
    /// do jogador em Resources/AnimacoesJogadorGenies. Todo o deslocamento do corpo fica "Bake Into Pose" com base
    /// no original: o corpo percorre exatamente a trajetória do Blender em relação à raiz, e o jogo move a raiz
    /// (motion warping) para encaixar na geometria real.
    /// </summary>
    public static class ImportarClipesGenies
    {
        const string G = "Assets/PipaVerse/Animacoes/Genies/";
        const string Destino = "Assets/PipaVerse/Resources/AnimacoesJogadorGenies/";
        static readonly (string arquivo, string nome, bool loop)[] Fontes =
        {
            ("genies_travessia_045.fbx", "travessia_045", false),
            ("genies_travessia_085.fbx", "travessia_085", false),
            ("genies_travessia_135.fbx", "travessia_135", false),
            ("genies_travessia_200.fbx", "travessia_200", false),
            ("genies_cadeira_sentar.fbx", "cadeira_sentar", false),
            ("genies_cadeira_sentado.fbx", "cadeira_sentado", true),
            ("genies_cadeira_levantar.fbx", "cadeira_levantar", false),
            ("genies_cmu_subir_escada.fbx", "subir_escada", true),
            ("genies_cmu_descer_escada.fbx", "descer_escada", true),
            // caminhada com os braços junto ao corpo (ação andar_natural do varredor_genies.blend); substitui o andar da captura
            ("genies_andar_natural.fbx", "andar", true),
            // pulo correndo feito no Blender (pular_correndo_APROVADA, 05/10); substitui o Jump_Loop
            ("genies_pular_correndo.fbx", "pular_correndo", false),
            // reações dos moradores aos golpes (reacao_*_APROVADA, golpes_genies.blend, 05/10)
            ("genies_reacao_cambalear.fbx", "reacao_cambalear", false),
            ("genies_reacao_cair.fbx", "reacao_cair", false),
            ("genies_reacao_levantar.fbx", "reacao_levantar", false),
            // natação (natacao_genies.blend, 05/10): boiar parado e nado crawl com a cabeça fora d'água
            ("genies_boiar.fbx", "boiar", true),
            ("genies_nadar.fbx", "nadar", true),
            // 12/11/2026: morador fugindo com a pipa na mão, no alto (morador_correr_pipa, perseguicao_APROVADA_2026-11-12.blend)
            ("genies_morador_correr_pipa.fbx", "morador_correr_pipa", true),
        };

        [MenuItem("Pipa Verse/Animações/Importar clipes Genies do Blender")]
        public static void Importar()
        {
            var log = new System.Text.StringBuilder();
            var todas = Fontes.Select(f => (f.arquivo, f.nome, f.loop, Destino));
            foreach (var (arq, nome, loop, destino) in todas)
            {
                var caminho = G + arq;
                var mi = AssetImporter.GetAtPath(caminho) as ModelImporter;
                if (mi == null) { log.AppendLine("sem " + caminho); continue; }
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = true;
                mi.resampleCurves = true;
                mi.animationCompression = ModelImporterAnimationCompression.Off;   // sem perda: contatos exatos
                var hd = mi.humanDescription;
                hd.upperArmTwist = 0.5f; hd.lowerArmTwist = 0.5f; hd.upperLegTwist = 0.5f; hd.lowerLegTwist = 0.5f;
                hd.armStretch = 0f; hd.legStretch = 0f;                             // nada de esticar osso
                mi.humanDescription = hd;
                var clips = mi.defaultClipAnimations;
                foreach (var c in clips)
                {
                    c.loopTime = loop; c.loopPose = loop;
                    c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true;
                    c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true;
                    c.heightFromFeet = false;
                }
                mi.clipAnimations = clips;
                mi.SaveAndReimport();
                var av = AssetDatabase.LoadAllAssetsAtPath(caminho).OfType<Avatar>().FirstOrDefault();
                var fonte = AssetDatabase.LoadAllAssetsAtPath(caminho).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
                if (fonte == null) { log.AppendLine("sem clipe " + arq); continue; }
                Directory.CreateDirectory(destino);
                var clip = Object.Instantiate(fonte); clip.name = nome;
                var dst = destino + nome + ".anim";
                AssetDatabase.DeleteAsset(dst); AssetDatabase.CreateAsset(clip, dst);
                log.AppendLine($"{nome}: avatar={(av != null && av.isValid && av.isHuman)} humano={clip.humanMotion} dur={clip.length:F2}s loop={loop}");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("CLIPES_GENIES\n" + log);
            ImportarMaosPipa();
        }

        // ---- 02/12/2026 (lote 29/11, item 14 — Eduardo: "Aprovado, pode levar ao unity"): as 8 animações das mãos da pipa
        // (Animacoes/Blender/APROVAR_maos_pipa_item14_2026-12-01.blend, faixas NLA item14_corpo) num FBX só, um take por animação.
        // Substituem o recolher de manivela (genies_recolher_pipa.fbx, APAGADO) e o Idle_Loop que fazia de pipa_parado/puxar_linha.
        // No jogo, perto, quem aparece é a pose aplicada direto nos ossos (Resources/pose_i14_*.json, PoseCalculadaGenies); estes
        // clipes Humanoid são a base do Animator por baixo dela (e o que se vê longe, sem a pose calculada).
        const string MaosPipaFbx = G + "genies_maos_pipa_i14.fbx";
        static readonly string[] TakesMaosPipa = { "pinca", "recolher", "puxada", "girar", "pegar_fio", "lancamento", "chegada", "emenda" };
        static readonly string[] LacoMaosPipa = { "pinca", "recolher", "puxada", "girar" };
        /// <summary>Clipes base do Animator (Resources/AnimacoesJogadorGenies) que cada take vira.</summary>
        static readonly (string take, string nome)[] BaseMaosPipa = { ("pinca", "pipa_parado"), ("puxada", "puxar_linha"), ("recolher", "recolher") };

        [MenuItem("Pipa Verse/Animações/Importar mãos da pipa (item 14)")]
        public static string ImportarMaosPipa()
        {
            var log = new System.Text.StringBuilder();
            var mi = AssetImporter.GetAtPath(MaosPipaFbx) as ModelImporter;
            if (mi == null) { Debug.LogError("sem " + MaosPipaFbx); return "sem " + MaosPipaFbx; }
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importCameras = false; mi.importLights = false;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true;
            mi.resampleCurves = true;
            mi.animationCompression = ModelImporterAnimationCompression.Off;   // sem perda: contatos exatos
            var hd = mi.humanDescription;
            if (hd.human == null || hd.human.Length == 0)
            {
                // FBX novo: o mesmo mapa Humanoid dos outros clipes Genies (mesmo esqueleto), com o nome da raiz deste arquivo
                var refMi = AssetImporter.GetAtPath(G + "genies_cadeira_sentar.fbx") as ModelImporter;
                if (refMi != null)
                {
                    hd = refMi.humanDescription; var sk = hd.skeleton;
                    for (int i = 0; i < sk.Length; i++) if (sk[i].name.EndsWith("(Clone)")) sk[i].name = "genies_maos_pipa_i14(Clone)";
                    hd.skeleton = sk;
                }
            }
            hd.upperArmTwist = 0.5f; hd.lowerArmTwist = 0.5f; hd.upperLegTwist = 0.5f; hd.lowerLegTwist = 0.5f;
            hd.armStretch = 0f; hd.legStretch = 0f;                             // nada de esticar osso
            mi.humanDescription = hd;
            mi.SaveAndReimport();
            var clips = new System.Collections.Generic.List<ModelImporterClipAnimation>();
            foreach (var take in TakesMaosPipa)
            {
                var c = mi.defaultClipAnimations.FirstOrDefault(x => x.takeName == take || x.takeName.EndsWith("|" + take));
                if (c == null) { log.AppendLine("sem take " + take); continue; }
                bool loop = LacoMaosPipa.Contains(take);
                c.name = "i14_" + take; c.loopTime = loop; c.loopPose = loop;
                c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true;
                c.heightFromFeet = false;
                clips.Add(c);
            }
            mi.clipAnimations = clips.ToArray();
            mi.SaveAndReimport();
            var av = AssetDatabase.LoadAllAssetsAtPath(MaosPipaFbx).OfType<Avatar>().FirstOrDefault();
            var todos = AssetDatabase.LoadAllAssetsAtPath(MaosPipaFbx).OfType<AnimationClip>().Where(x => !x.name.StartsWith("__preview__")).ToArray();
            log.AppendLine($"avatar={(av != null && av.isValid && av.isHuman)} clipes: " + string.Join(", ", todos.Select(x => $"{x.name} {x.length:F2}s humano={x.humanMotion}")));
            foreach (var (take, nome) in BaseMaosPipa)
            {
                var fonte = todos.FirstOrDefault(x => x.name == "i14_" + take);
                if (fonte == null || !fonte.humanMotion) { log.AppendLine("sem clipe humano i14_" + take); continue; }
                var clip = Object.Instantiate(fonte); clip.name = nome;
                // 07/12/2026 (NPCs que empinam piscando/flutuando): no FBX das mãos a raiz do Blender está fora da origem (RootT do
                // clipe = (-5,05; 7,35; -59,27) em unidades humanoides). Com "Bake Into Pose" + "Original" o corpo do NPC/jogador era
                // desenhado ~59 m × humanScale atrás e ~6,4 m × hs acima da raiz sempre que esta base aparecia (longe, fora da tela,
                // entrada/saída da pose calculada). Na base do Animator a posição do esqueleto do Blender não vale: XZ e Y sem bake (vira
                // movimento de raiz, descartado — applyRootMotion = false), XZ pelo centro de massa e Y pelos pés. Os takes i14_* do
                // FBX e as poses pose_i14_*.json (perto e 1ª pessoa) ficam como foram aprovados.
                var cfg = AnimationUtility.GetAnimationClipSettings(clip);
                cfg.loopBlendPositionXZ = false; cfg.loopBlendPositionY = false;
                cfg.keepOriginalPositionXZ = false; cfg.keepOriginalPositionY = false; cfg.heightFromFeet = true;
                AnimationUtility.SetAnimationClipSettings(clip, cfg);
                var dst = Destino + nome + ".anim";
                AssetDatabase.DeleteAsset(dst); AssetDatabase.CreateAsset(clip, dst);
                log.AppendLine($"{nome} <- i14_{take}: humano={clip.humanMotion} dur={clip.length:F2}s (raiz sem bake, XZ centro de massa, Y pés)");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("CLIPES_MAOS_PIPA_I14\n" + log);
            return log.ToString();
        }
    }
}
