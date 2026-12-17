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
            // recolher a pipa girando a manivela, corpo parado (recolher_pipa_APROVADA, pipa_genies.blend, 05/10)
            ("genies_recolher_pipa.fbx", "recolher", true),
            // natação (natacao_genies.blend, 05/10): boiar parado e nado crawl com a cabeça fora d'água
            ("genies_boiar.fbx", "boiar", true),
            ("genies_nadar.fbx", "nadar", true),
        };

        // gari da praça: animações feitas no Blender para as muretas (Animacoes/Blender/varredor_genies.blend)
        const string DestinoVarrer = "Assets/PipaVerse/Resources/Varrer/";
        static readonly (string arquivo, string nome, bool loop)[] FontesVarrer =
        {
            ("genies_varrer_ida.fbx", "varrer_ida", true),
            ("genies_andar_vassoura.fbx", "andar_vassoura", true),
        };

        [MenuItem("Pipa Verse/Animações/Importar clipes Genies do Blender")]
        public static void Importar()
        {
            var log = new System.Text.StringBuilder();
            var todas = Fontes.Select(f => (f.arquivo, f.nome, f.loop, Destino)).Concat(FontesVarrer.Select(f => (f.arquivo, f.nome, f.loop, DestinoVarrer)));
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
        }
    }
}
