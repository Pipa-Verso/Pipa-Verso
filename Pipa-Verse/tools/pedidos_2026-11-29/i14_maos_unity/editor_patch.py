# -*- coding: utf-8 -*-
"""ITEM 14 — edições mínimas nos dois importadores de animação do editor (mesma leitura/gravação do aplicar_i14.py)."""
import aplicar_i14 as A

LF = A.LF


def importar(t):
    N = "ImportarClipesGenies.cs"
    t = A.trocar(t, '''            // recolher a pipa girando a manivela, corpo parado (recolher_pipa_APROVADA, pipa_genies.blend, 05/10)
            ("genies_recolher_pipa.fbx", "recolher", true),
''', '', N)
    t = A.trocar(t, '''            AssetDatabase.SaveAssets();
            Debug.Log("CLIPES_GENIES\\n" + log);
        }''', '''            AssetDatabase.SaveAssets();
            Debug.Log("CLIPES_GENIES\\n" + log);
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
                var dst = Destino + nome + ".anim";
                AssetDatabase.DeleteAsset(dst); AssetDatabase.CreateAsset(clip, dst);
                log.AppendLine($"{nome} <- i14_{take}: humano={clip.humanMotion} dur={clip.length:F2}s");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("CLIPES_MAOS_PIPA_I14\\n" + log);
            return log.ToString();
        }''', N)
    return t


def preparar(t):
    N = "PrepararAnimacoesGenies.cs"
    t = A.trocar(t, '''            // Os braços da pipa recebem alvos no rig Genies depois desta base de repouso.
            // ("recolher" vem do Blender: ImportarClipesGenies, recolher_pipa_APROVADA)
            foreach (var nome in new[] { "pipa_parado", "puxar_linha" })
                Copiar(Q, "Idle_Loop", nome, true);
''', '''            // 02/12/2026 (item 14): "pipa_parado", "puxar_linha" e "recolher" vêm das animações das mãos da pipa aprovadas
            // (ImportarClipesGenies.ImportarMaosPipa, genies_maos_pipa_i14.fbx) — não mais do Idle_Loop
''', N)
    return t


if __name__ == "__main__":
    import sys, os
    saida = sys.argv[1]; os.makedirs(saida, exist_ok=True)
    A.SCR = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Editor/"
    for nome, f in (("ImportarClipesGenies.cs", importar), ("PrepararAnimacoesGenies.cs", preparar)):
        A.gravar(os.path.join(saida, nome), nome, f(A.ler(nome))); print("OK", nome)
