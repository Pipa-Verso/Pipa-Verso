using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Converte clipes Humanoid (Quaternius, Kevin Iglesias, VanillaLoop, em
    /// Assets/PipaVerse/Animacoes/) em clipes GENÉRICOS de cada modelo nosso (glTFast,
    /// esqueleto Mixamo), no mesmo formato dos clipes que o Personagem já toca. Para cada
    /// quadro: amostra o clipe no esqueleto da biblioteca, lê a pose humana
    /// (HumanPoseHandler), aplica no nosso esqueleto (avatar de EsqueletoHumano.Construir)
    /// e grava as mesmas curvas que o clipe "idle" do modelo usa. Em clipes que repetem,
    /// o deslocamento acumulado do quadril (movimento de raiz da escada, por exemplo) é
    /// retirado — o jogo é quem move o personagem.
    /// Saída: Assets/PipaVerse/Animacoes/Assadas/&lt;modelo&gt;/&lt;nome&gt;.anim — só entra no
    /// build o que for referenciado. Um nome que o modelo já tem no glTF não é substituído
    /// (ver ImportadorMoradores / MontarTudo.ModelosJogaveis).
    /// </summary>
    public static class AssarAnimacoesHumanoides
    {
        const string Saida = "Assets/PipaVerse/Animacoes/Assadas";
        const float FPS = 30f;
        const string Q = "Assets/PipaVerse/Animacoes/Quaternius/Quaternius_UAL.fbx";
        const string KI = "Assets/PipaVerse/Animacoes/AssetStore/Kevin Iglesias/Human Animations/Animations/";
        const string G = "Assets/PipaVerse/Animacoes/Genies/";
        const string VL = "Assets/PipaVerse/Animacoes/AssetStore/VanillaLoopStudio/FreeSampleAnimationSet/Art/Animations/";

        /// <summary>Um clipe a converter: arquivo, nome do clipe dentro dele (sem o prefixo "Rig|"; null = o primeiro), nome no jogo.</summary>
        public struct Fonte
        {
            public string arquivo, clipe, nome;
            public bool loop;
            public Fonte(string arquivo, string clipe, string nome, bool loop) { this.arquivo = arquivo; this.clipe = clipe; this.nome = nome; this.loop = loop; }
        }

        static readonly HashSet<string> Mulheres = new HashSet<string>
        {
            "dona_da_venda", "dona_lucia", "tia_marcia", "menina_1", "menina_2", "menina_3",
            "jogador_menina_1", "jogador_menina_2", "jogador_menina_3",
        };

        /// <summary>Clipes de cada modelo: Kevin Iglesias (espera), VanillaLoop (escada, pegar do chão), Quaternius (conversa, sentado, dança).</summary>
        static List<Fonte> FontesPara(string modelo, bool npc)
        {
            bool f = Mulheres.Contains(modelo);
            var l = new List<Fonte>
            {
                // espera alternativa (Kevin Iglesias), no gênero do modelo
                new Fonte(KI + (f ? "Female/Idles/HumanF@Idle02.fbx" : "Male/Idles/HumanM@Idle02.fbx"), null, "espera_b", true),
                // subir escada (VanillaLoop); só entra onde o modelo ainda não tem "escada"
                new Fonte(VL + "StairsSet/Mannequin/RootMotion/Walk/A_Stairs_WalkFwd_Up_Loop.fbx", null, "escada", true),
                // pegar do chão (VanillaLoop): a pipa caída
                // pegar do chão: captura CMU 26_09 ajustada no Blender (mão direita no objeto, a 25 cm à frente e 15 cm
                // ao lado dos pés, aos 2,03 s; tronco debruça como no PDF) — Missao para o NPC nesse ponto exato
                new Fonte(G + "genies_pegar_chao_genies.fbx", null, "pegar_chao", false),
            };
            if (!npc)
            {
                // cenas das lojas: cadeira do barbeiro e pipa erguida na mão
                l.Add(new Fonte(Q, "Sitting_Enter", "sentar", false));
                l.Add(new Fonte(Q, "Sitting_Idle_Loop", "sentado", true));
                l.Add(new Fonte(Q, "Sitting_Exit", "levantar", false));
                l.Add(new Fonte(Q, "Idle_Torch_Loop", "segurar_alto", true));
                // escadas: captura CMU (83_27 subir, 113_19 descer) ajustada no Blender aos degraus reais
                // (18,75 x 27 cm), ciclo de 2 degraus; a fase é comandada pela posição no lance (Jogador)
                l.Add(new Fonte(G + "genies_cmu_subir_escada.fbx", null, "escada_genies", true));
                l.Add(new Fonte(G + "genies_cmu_descer_escada.fbx", null, "descer_genies", true));
            }
            if (npc)
            {
                l.Add(new Fonte(Q, "Idle_Talking_Loop", "conversar", true));
                l.Add(new Fonte(Q, "Sitting_Talking_Loop", "sentado_conversando", true));
                l.Add(new Fonte(Q, "Dance_Loop", "dancar", true));
            }
            return l;
        }

        [MenuItem("Pipa Verse/Animações/Assar clipes humanoides (todos)")]
        public static string AssarTodos()
        {
            var r = new System.Text.StringBuilder();
            foreach (var pasta in new[] { "Npcs", "Jogaveis" })
                foreach (var d in Directory.GetDirectories($"Assets/PipaVerse/Personagens/{pasta}"))
                {
                    var n = Path.GetFileName(d);
                    var p = $"Assets/PipaVerse/Personagens/{pasta}/{n}/{n}.gltf";
                    if (File.Exists(p)) r.Append(Assar(p, FontesPara(n, pasta == "Npcs")));
                }
            AssetDatabase.SaveAssets();
            Debug.Log(r.ToString());
            return r.ToString();
        }

        /// <summary>Clipes assados de um modelo (vazio se não houver), para somar aos clipes do glTF.</summary>
        public static List<AnimationClip> ClipesAssados(string modelo)
        {
            var r = new List<AnimationClip>();
            var pasta = $"{Saida}/{modelo}";
            if (!AssetDatabase.IsValidFolder(pasta)) return r;
            foreach (var g in AssetDatabase.FindAssets("t:AnimationClip", new[] { pasta }))
            {
                var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(g));
                if (c != null) r.Add(c);
            }
            return r;
        }

        /// <summary>
        /// Animações assadas que um morador usa, pelo tipo (pedestre/parado) e pela espera
        /// dele — espelha Morador.Alternativa e a escada de quem anda.
        /// </summary>
        public static HashSet<string> UsadasPorMorador(string kind, string espera)
        {
            var r = new HashSet<string>();
            if (kind == null) return r;
            bool parado = kind == "parado";
            // (escada: as rotas dos pedestres são planas; quem sobe degraus — crianças, Digo, jogador — já tem "escada" no glTF)
            switch (espera)
            {
                case "espera_forte":
                case "espera_elegante": r.Add("conversar"); break;
                case "sentado": r.Add("sentado_conversando"); break;
                case "espera_adolescente": r.Add(parado ? "dancar" : "espera_b"); break;
                case "espera":
                case "espera_idoso":
                case "olhar": r.Add("espera_b"); break;
            }
            return r;
        }

        /// <summary>Soma os clipes assados a uma lista (modelos jogáveis: pegar do chão e as poses das lojas), sem repetir nome que já exista.</summary>
        public static AnimationClip[] Somar(AnimationClip[] clipes, string modelo)
        {
            var l = new List<AnimationClip>(clipes);
            var nomes = new HashSet<string>();
            foreach (var c in clipes) if (c != null) nomes.Add(c.name);
            var doJogador = new HashSet<string> { "pegar_chao", "sentar", "sentado", "levantar", "segurar_alto", "escada_genies", "descer_genies" };
            foreach (var c in ClipesAssados(modelo)) if (doJogador.Contains(c.name) && nomes.Add(c.name)) l.Add(c);
            return l.ToArray();
        }

        /// <summary>Assa as fontes para um modelo. Devolve uma linha de resumo.</summary>
        public static string Assar(string modelo, List<Fonte> fontes)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelo);
            var nomeModelo = Path.GetFileNameWithoutExtension(modelo);
            if (prefab == null) return $"{nomeModelo}: não carregou\n";
            // clipe de referência: define quais curvas (caminhos/propriedades) gravar
            AnimationClip refClip = null;
            var existentes = new HashSet<string>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(modelo))
                if (o is AnimationClip c) { existentes.Add(c.name); if (refClip == null || c.name == "idle") refClip = c; }
            if (refClip == null) return $"{nomeModelo}: sem clipe de referência\n";
            var ligacoes = AnimationUtility.GetCurveBindings(refClip);

            var alvo = (GameObject)Object.Instantiate(prefab);
            alvo.hideFlags = HideFlags.HideAndDontSave;
            alvo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            int feitos = 0; var falhas = new List<string>();
            try
            {
                var avatarAlvo = PipaVerse.Avatares.EsqueletoHumano.Construir(alvo.transform);
                if (avatarAlvo == null || !avatarAlvo.isHuman) return $"{nomeModelo}: avatar inválido\n";
                var hpAlvo = new HumanPoseHandler(avatarAlvo, alvo.transform);
                var pasta = $"{Saida}/{nomeModelo}";
                Directory.CreateDirectory(pasta);
                foreach (var f in fontes)
                {
                    if (existentes.Contains(f.nome)) continue; // o modelo já tem essa animação
                    var novo = Converter(f, alvo, hpAlvo, ligacoes);
                    if (novo == null) { falhas.Add(f.nome); continue; }
                    novo.name = f.nome;
                    var caminho = $"{pasta}/{f.nome}.anim";
                    // sobrescreve o conteúdo mantendo o mesmo arquivo (GUID): as cenas que já usam o clipe continuam ligadas
                    var velho = AssetDatabase.LoadAssetAtPath<AnimationClip>(caminho);
                    if (velho != null) { EditorUtility.CopySerialized(novo, velho); velho.name = f.nome; EditorUtility.SetDirty(velho); }
                    else AssetDatabase.CreateAsset(novo, caminho);
                    feitos++;
                }
                hpAlvo.Dispose();
            }
            finally { Object.DestroyImmediate(alvo); }
            return $"{nomeModelo}: {feitos} clipes" + (falhas.Count > 0 ? " (falhou: " + string.Join(",", falhas) + ")" : "") + "\n";
        }

        static AnimationClip Converter(Fonte f, GameObject alvo, HumanPoseHandler hpAlvo, EditorCurveBinding[] ligacoes)
        {
            // fonte: o modelo da biblioteca com o avatar humanoide dele
            var fonteAsset = AssetDatabase.LoadAssetAtPath<GameObject>(f.arquivo);
            if (fonteAsset == null) return null;
            UnityEngine.Avatar avatar = null;
            AnimationClip clip = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(f.arquivo))
            {
                if (o is UnityEngine.Avatar av) avatar = av;
                if (o is AnimationClip c && !c.name.StartsWith("__preview__"))
                {
                    var curto = c.name.Substring(c.name.LastIndexOf('|') + 1);
                    if (clip == null && (f.clipe == null || curto == f.clipe)) clip = c;
                }
            }
            if (avatar == null && AssetImporter.GetAtPath(f.arquivo) is ModelImporter mi) avatar = mi.sourceAvatar;
            if (clip == null || avatar == null || !avatar.isHuman) return null;

            var fonte = (GameObject)Object.Instantiate(fonteAsset);
            fonte.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var anim = fonte.GetComponent<Animator>();
                if (anim == null) anim = fonte.AddComponent<Animator>();
                anim.avatar = avatar;
                anim.applyRootMotion = false;
                var hpFonte = new HumanPoseHandler(avatar, fonte.transform);

                int quadros = Mathf.Max(2, Mathf.RoundToInt(clip.length * FPS) + 1);
                var curvas = new AnimationCurve[ligacoes.Length];
                var alvos = new Transform[ligacoes.Length];
                for (int i = 0; i < ligacoes.Length; i++)
                {
                    curvas[i] = new AnimationCurve();
                    alvos[i] = string.IsNullOrEmpty(ligacoes[i].path) ? alvo.transform : alvo.transform.Find(ligacoes[i].path);
                }
                var pose = new HumanPose();
                for (int q = 0; q < quadros; q++)
                {
                    float t = Mathf.Min(clip.length, q / FPS);
                    fonte.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    clip.SampleAnimation(fonte, t);
                    hpFonte.GetHumanPose(ref pose);
                    hpAlvo.SetHumanPose(ref pose);
                    for (int i = 0; i < ligacoes.Length; i++)
                    {
                        var tr = alvos[i];
                        if (tr == null) continue;
                        curvas[i].AddKey(new Keyframe(t, Ler(tr, ligacoes[i].propertyName)));
                    }
                }
                hpFonte.Dispose();

                var novo = new AnimationClip { frameRate = FPS };
                for (int i = 0; i < ligacoes.Length; i++)
                {
                    if (alvos[i] == null) continue;
                    var c = curvas[i];
                    // clipe que repete: tira a deriva do quadril (a subida da escada acumulada)
                    if (f.loop && alvos[i].name == "Hips" && ligacoes[i].propertyName.StartsWith("m_LocalPosition")) c = TirarDeriva(c);
                    AnimationUtility.SetEditorCurve(novo, ligacoes[i], Enxugar(c, ligacoes[i].propertyName.Contains("Rotation") ? 2e-4f : 5e-5f));
                }
                novo.EnsureQuaternionContinuity();
                var cfg = AnimationUtility.GetAnimationClipSettings(novo);
                cfg.loopTime = f.loop;
                AnimationUtility.SetAnimationClipSettings(novo, cfg);
                return novo;
            }
            finally { Object.DestroyImmediate(fonte); }
        }

        /// <summary>Subtrai a reta entre o primeiro e o último valor (o ciclo fecha no mesmo lugar).</summary>
        static AnimationCurve TirarDeriva(AnimationCurve c)
        {
            var k = c.keys;
            if (k.Length < 2) return c;
            float t0 = k[0].time, t1 = k[k.Length - 1].time, v0 = k[0].value, v1 = k[k.Length - 1].value;
            for (int i = 0; i < k.Length; i++)
            {
                float u = t1 > t0 ? (k[i].time - t0) / (t1 - t0) : 0f;
                k[i].value -= (v1 - v0) * u;
            }
            return new AnimationCurve(k);
        }

        /// <summary>
        /// Tira chaves redundantes: curva constante vira duas chaves; nas outras, remove a
        /// chave que a interpolação linear entre as vizinhas já reproduz (erro &lt; tolerância).
        /// </summary>
        static AnimationCurve Enxugar(AnimationCurve c, float tol)
        {
            var k = c.keys;
            if (k.Length <= 2) return c;
            float min = float.MaxValue, max = float.MinValue;
            foreach (var x in k) { min = Mathf.Min(min, x.value); max = Mathf.Max(max, x.value); }
            if (max - min < tol)
                return new AnimationCurve(new Keyframe(k[0].time, k[0].value), new Keyframe(k[k.Length - 1].time, k[0].value));
            var fica = new List<Keyframe> { k[0] };
            int ancora = 0;
            for (int i = 1; i < k.Length - 1; i++)
            {
                bool ok = true;
                var a = k[ancora]; var b = k[i + 1];
                for (int j = ancora + 1; j <= i && ok; j++)
                {
                    float u = (k[j].time - a.time) / (b.time - a.time);
                    if (Mathf.Abs(Mathf.Lerp(a.value, b.value, u) - k[j].value) > tol) ok = false;
                }
                if (!ok) { fica.Add(k[i]); ancora = i; }
            }
            fica.Add(k[k.Length - 1]);
            var r = new AnimationCurve(fica.ToArray());
            for (int i = 0; i < r.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(r, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(r, i, AnimationUtility.TangentMode.Linear);
            }
            return r;
        }

        static float Ler(Transform t, string prop)
        {
            switch (prop)
            {
                case "m_LocalPosition.x": return t.localPosition.x;
                case "m_LocalPosition.y": return t.localPosition.y;
                case "m_LocalPosition.z": return t.localPosition.z;
                case "m_LocalRotation.x": return t.localRotation.x;
                case "m_LocalRotation.y": return t.localRotation.y;
                case "m_LocalRotation.z": return t.localRotation.z;
                case "m_LocalRotation.w": return t.localRotation.w;
                case "m_LocalScale.x": return t.localScale.x;
                case "m_LocalScale.y": return t.localScale.y;
                case "m_LocalScale.z": return t.localScale.z;
            }
            return 0f;
        }
    }
}
