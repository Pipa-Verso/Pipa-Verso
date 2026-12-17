using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 28/10/2026: as 49 pipas das referências do Eduardo, aprovadas no Blender (cenarios/pipa_realista/Pipas_Modelos_Referencia.blend,
    /// geradores em tools/historia/cap2/pipa/modelos_ref). Cada uma é um modelo pronto, com textura própria (não se tinge):
    /// Resources/PipasModelos/&lt;modelo&gt;.prefab (LOD0/1/2 + LODGroup, peças VelaRef, Varetas, Linha, Enfeite e Cauda) e o
    /// catálogo Resources/PipasModelos/catalogo.json (nome, preço pela complexidade, material, medidas, cores da rabiola em voo).
    /// Vendidas na Reelo Pipas como skin (<see cref="Demo.Catalogo.Item.modeloRef"/>) e distribuídas entre os empinadores (<see cref="ParaNpc"/>).
    /// </summary>
    public static class PipasModelos
    {
        // 05/11/2026 (agente H, RAM do menu depois do reinício): medido na build de 05/11 (memoria_menu_2), o menu leve depois de
        // voltar da cidade ainda tinha 871 MB alocados pela Unity (o 1º menu: 135) — 415 texturas (206 MB) e 1186 malhas (153 MB),
        // quase todas de pipas, carros e materiais guardados em dicionários estáticos (o UnloadUnusedAssets não solta o que um
        // estático segura). Ao sair da cidade este cache é zerado; na próxima carga ele se refaz sozinho (carga preguiçosa).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegistrarSoltar() => CargaCidade.AoSair("PipasModelos", () => { prefabs.Clear(); pedidos.Clear(); usos.Clear(); SoltarTingidas(); });   // 11/11: + velas tingidas   // prefabs de Resources: só soltar a referência

        // ------------------------------------------------------------ 07/11/2026 (agente QQ, b10): pipa de NPC sob demanda
        static readonly Dictionary<string, ResourceRequest> pedidos = new Dictionary<string, ResourceRequest>();
        static readonly Dictionary<string, int> usos = new Dictionary<string, int>();

        /// <summary>
        /// Prefab da pipa-modelo já na memória? Se não, pede a carga em segundo plano (Resources.LoadAsync, sem travar o quadro) e
        /// devolve false até ela chegar. A pipa de NPC (<see cref="Pipa.MalhaSobDemanda"/>) só monta o corpo quando isto dá true.
        /// </summary>
        public static bool Preparar(string modelo)
        {
            if (string.IsNullOrEmpty(modelo)) return false;
            if (prefabs.TryGetValue(modelo, out var pf) && pf != null) return true;
            if (!pedidos.TryGetValue(modelo, out var rq)) { pedidos[modelo] = Resources.LoadAsync<GameObject>("PipasModelos/" + modelo); return false; }
            if (!rq.isDone) return false;
            pedidos.Remove(modelo);
            pf = rq.asset as GameObject; prefabs[modelo] = pf; SemCopiaCpu(pf);
            return pf != null;
        }

        /// <summary>Uma pipa sob demanda montou o corpo deste modelo.</summary>
        public static void Usar(string modelo) { if (string.IsNullOrEmpty(modelo)) return; usos.TryGetValue(modelo, out int n); usos[modelo] = n + 1; }

        /// <summary>
        /// Uma pipa sob demanda desmontou o corpo. Sem nenhuma usando, o prefab sai do cache (o próximo UnloadUnusedAssets solta as
        /// malhas e texturas dele, se nenhuma vitrine ou outra pipa ainda usa).
        /// </summary>
        public static void Devolver(string modelo)
        {
            if (string.IsNullOrEmpty(modelo) || !usos.TryGetValue(modelo, out int n)) return;
            if (--n > 0) { usos[modelo] = n; return; }
            usos.Remove(modelo); prefabs.Remove(modelo);
            PipaVerse.Mundo.StreamingSetores.PedirLimpeza();
        }

        /// <summary>Uma pipa do catálogo (campos iguais aos do catalogo.json).</summary>
        [Serializable]
        public class Info
        {
            public string id, modelo, nome, material, tipoVela, descricao, corA, corB, referencia;
            public int preco;
            public float largura, altura;
            public bool cauda;
            /// <summary>
            /// 07/12/2026: 2 = lote 2 (as 237 pipas de "Desktop\Pipas para 3D", Pipas_Lote2.blend feito à mão no Blender): vela curva com a
            /// textura do desenho, exportada em glTF para Resources/PipasModelos/Lote2 (modelo = "Lote2/&lt;nome&gt;"). Origem no CENTRO da vela
            /// (as 49 de 28/10 têm na ponta de baixo), sem cauda própria (o jogo põe a rabiola de fitas) e fora dos NPCs.
            /// </summary>
            public int lote;
            /// <summary>Material da vela no jogo (chuva: plástico e nylon são impermeáveis).</summary>
            public MaterialPipa Material => material == "Plastico" ? MaterialPipa.Plastico : material == "Tecido" ? MaterialPipa.Tecido : MaterialPipa.Papel;
            public Color CorA => ColorUtility.TryParseHtmlString(corA, out var c) ? c : Color.white;
            public Color CorB => ColorUtility.TryParseHtmlString(corB, out var c) ? c : Color.white;
        }
        [Serializable] class Lista { public Info[] pipas; }

        static Info[] todas;
        static readonly Dictionary<string, Info> porModelo = new Dictionary<string, Info>();
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        /// <summary>Altura da pipa aprovada (entre as pontas) no modelo: o jogo põe essa altura em 1 m no "Corpo".</summary>
        const float ALTURA_CLASSICA = 0.608f;
        /// <summary>Maior medida da vela no "Corpo" (os deltas de 1,4–1,8 m ficam com no máximo 1,6 × a altura da clássica).</summary>
        const float MAIOR_CORPO = 1.6f;
        /// <summary>Lote 2: altura da imagem no Corpo e onde fica a borda de baixo dela (a rabiola sai em −0,45: a ponta do desenho, com a margem da imagem).</summary>
        const float ALTURA_LOTE2 = 1.1f, BAIXO_LOTE2 = -0.5f;

        /// <summary>As 49 pipas (vazio se o catálogo não carregou).</summary>
        public static Info[] Todas
        {
            get
            {
                if (todas != null) return todas;
                todas = new Info[0];
                var ta = Resources.Load<TextAsset>("PipasModelos/catalogo");
                if (ta == null) { Debug.LogError("[PipasModelos] falta Resources/PipasModelos/catalogo.json"); return todas; }
                try { todas = JsonUtility.FromJson<Lista>(ta.text).pipas ?? new Info[0]; }
                catch (Exception e) { Debug.LogError("[PipasModelos] catálogo inválido: " + e.Message); }
                foreach (var i in todas) porModelo[i.modelo] = i;
                return todas;
            }
        }

        public static Info De(string modelo) { if (Todas.Length == 0 || string.IsNullOrEmpty(modelo)) return null; porModelo.TryGetValue(modelo, out var i); return i; }

        /// <summary>Escala do modelo no "Corpo": a mesma da pipa aprovada (tamanho real relativo), limitada nas pipas grandes.</summary>
        public static float EscalaModelo(Info i)
        {
            float s = 1f / ALTURA_CLASSICA;
            if (i == null) return s;
            // 07/12/2026 (lote 2): a vela fica com 1,1 de altura no Corpo (a clássica tem 1) e no máximo 1,6 de largura (as de asa aberta)
            if (i.lote == 2) return Mathf.Min(ALTURA_LOTE2 / Mathf.Max(0.01f, i.altura), MAIOR_CORPO / Mathf.Max(0.01f, i.largura));
            float maior = Mathf.Max(i.largura, i.altura);
            return Mathf.Min(s, MAIOR_CORPO / Mathf.Max(0.01f, maior));
        }

        /// <summary>
        /// Monta a pipa-modelo no padrão de <see cref="PipaRealista.Construir"/>: "Corpo" com bico em +Y, frente em +Z, ponta de baixo da
        /// vela em −0,45 (quem chama escala o Corpo). A cauda do modelo (fitas, rabo, biruta, rabiola) vem sempre, com a física
        /// <see cref="CaudaFisica"/> (sem vento até alguém passar o vento: a pipa empinada passa o dela).
        /// </summary>
        public static GameObject Construir(string modelo, bool vitrine = false)
        {
            var info = De(modelo);
            if (!prefabs.TryGetValue(modelo, out var pf) || pf == null)
            {
                pf = Resources.Load<GameObject>("PipasModelos/" + modelo);
                prefabs[modelo] = pf;
                SemCopiaCpu(pf);
            }
            var g = new GameObject("Corpo") { layer = Tri.CamadaPipa };
            if (pf == null) { Debug.LogError("[PipasModelos] falta Resources/PipasModelos/" + modelo); return g; }
            var mod = UnityEngine.Object.Instantiate(pf, g.transform, false);
            mod.name = "Modelo";
            float s = EscalaModelo(info);
            mod.transform.localScale = Vector3.one * s;
            // 07/12/2026 lote 2: origem no centro da imagem; a borda de baixo dela fica em −0,5 (a rabiola sai em −0,45, na ponta do desenho).
            // Quadradas: centro em +0,05, como a clássica (vela de −0,45 a +0,55); as de asa aberta ficam com a linha acima do centro.
            mod.transform.localPosition = new Vector3(0f, info != null && info.lote == 2 ? BAIXO_LOTE2 + info.altura * s * 0.5f : -0.45f, 0f);
            foreach (var t in mod.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Tri.CamadaPipa;
            // 08/12/2026 (pipa do lote 2 escura no céu): a seda acende contra o sol, como no ícone (ver BrilhoSedaLote2)
            if (!vitrine && info != null && info.lote == 2) g.AddComponent<BrilhoSedaLote2>();
            // 28/10/2026 (Eduardo: "faça a física pra elas"): a cauda do modelo balança, cai e segue o vento
            if (mod.GetComponentInChildren<SkinnedMeshRenderer>(true) != null)
            {
                var cf = mod.AddComponent<CaudaFisica>();
                // 26/11/2026 (T05, Eduardo: "todas as rabiolas do jogo"): a cauda que é RABIOLA vira a de fitas, na cor das tiras do modelo
                if (CorRabiolaModelo(modelo, out var corRab)) cf.UsarFitas(corRab);
            }
            return g;
        }

        /// <summary>
        /// 26/11/2026 (T05): as 23 pipas-modelo cuja cauda é uma RABIOLA (linha + tiras de sacola; as outras têm fitas, rabo, biruta ou
        /// tubo, que ficam como estão) e a cor das tiras — tirado de tools/historia/cap2/pipa/modelos_ref/forma/&lt;modelo&gt;.json
        /// (caudas[].tipo == "rabiola", cor = cores[caudas[].cores[0]]), o mesmo que o montar.py usou no Blender.
        /// </summary>
        static readonly Dictionary<string, Color> RABIOLA_MODELO = new Dictionary<string, Color>
        {
            { "Andorinha", new Color(0.85f, 0.12f, 0.10f) }, { "Andorinha_arco_iris", new Color(0.15f, 0.62f, 0.86f) },
            { "Cobra", new Color(0.45f, 0.72f, 0.15f) }, { "Libelula", new Color(0.15f, 0.62f, 0.86f) },
            { "Passaro", new Color(0.95f, 0.45f, 0.10f) }, { "Patang", new Color(0.85f, 0.12f, 0.10f) },
            { "Peixe_delta", new Color(0.15f, 0.62f, 0.86f) }, { "Sereia", new Color(0.50f, 0.20f, 0.62f) },
            { "Plastico_amarelo", new Color(0.06f, 0.06f, 0.07f) }, { "Plastico_amarelo_preto", new Color(0.06f, 0.06f, 0.07f) },
            { "Plastico_azul", new Color(0.06f, 0.06f, 0.07f) }, { "Plastico_azul_escuro", new Color(0.06f, 0.06f, 0.07f) },
            { "Plastico_azul_laranja", new Color(0.06f, 0.06f, 0.07f) }, { "Plastico_laranja", new Color(0.06f, 0.06f, 0.07f) },
            { "Plastico_preto_laranja", new Color(0.06f, 0.06f, 0.07f) }, { "Plastico_rosa", new Color(0.06f, 0.06f, 0.07f) },
            { "Plastico_rosa_preto", new Color(0.06f, 0.06f, 0.07f) }, { "Plastico_verde_preto", new Color(0.06f, 0.06f, 0.07f) },
            { "Raia_chevron", new Color(0.97f, 0.80f, 0.12f) }, { "Raia_cruz_azul", new Color(0.15f, 0.62f, 0.86f) },
            { "Raia_estrela_laranja", new Color(0.95f, 0.45f, 0.10f) }, { "Raia_estrela_roxa", new Color(0.50f, 0.20f, 0.62f) },
            { "Raia_faixas_azul", new Color(0.15f, 0.62f, 0.86f) }, { "Raia_raios_rosa", new Color(0.95f, 0.35f, 0.70f) },
        };

        /// <summary>A cauda do modelo é uma rabiola? Em <paramref name="cor"/> a cor das tiras dela.</summary>
        public static bool CorRabiolaModelo(string modelo, out Color cor)
        {
            cor = Color.white;
            return !string.IsNullOrEmpty(modelo) && RABIOLA_MODELO.TryGetValue(modelo, out cor);
        }

        /// <summary>
        /// 07/11/2026 (agente QQ, b9; coordenador: "pipas, 84 MB legíveis"): as malhas das pipas-modelo vêm de .glb (o glTFast deixa
        /// toda malha legível) e ficavam com a cópia da CPU. Nenhum script lê vértice/triângulo delas: as 49 da loja e as dos NPCs só
        /// desenham, e a cauda (<see cref="CaudaFisica"/>) mexe nos OSSOS da pele (skinning na GPU, PlayerSettings.gpuSkinning). Na 1ª
        /// carga do prefab a cópia da CPU é solta (UploadMeshData(true): fica só na placa). A malha e o desenho não mudam. Só no
        /// player: no editor a malha é o próprio asset e as ferramentas leem.
        /// A pipa do jogador/rival (<see cref="PipaRealista"/>, que deforma e lê as malhas) não passa por aqui.
        /// </summary>
        static void SemCopiaCpu(GameObject pf)
        {
#if !UNITY_EDITOR
            if (pf == null) return;
            foreach (var mf in pf.GetComponentsInChildren<MeshFilter>(true)) { var m = mf.sharedMesh; if (m != null && m.isReadable) m.UploadMeshData(true); }
            foreach (var sk in pf.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { var m = sk.sharedMesh; if (m != null && m.isReadable) m.UploadMeshData(true); }
#endif
        }

        /// <summary>Fator para a pipa-modelo exposta ficar do tamanho da pipa de sempre (maior medida da vela = 1 no Corpo).</summary>
        public static float FatorVitrine(string modelo)
        {
            var i = De(modelo);
            if (i == null) return 1f;
            return 1f / Mathf.Max(1f, Mathf.Max(i.largura, i.altura) * EscalaModelo(i));
        }

        /// <summary>Física da cauda da pipa-modelo montada por <see cref="Construir"/> (nulo se ela não tem cauda).</summary>
        public static CaudaFisica Fisica(GameObject corpo) => corpo != null ? corpo.GetComponentInChildren<CaudaFisica>(true) : null;

        // ------------------------------------------------------------------ empinadores
        // 11/11/2026 (agente 1A). Eduardo: "remova as pipas simples de 2 varetas [...] as de 3 varetas [...] predominantes e as
        // personalizadas com outros formatos serão pouco usadas pelos NPCs" e depois: "as pipas que eu tava falando são as que têm uns
        // 70% dela de seda, aí o resto é aberto mostrando a vareta na vertical e a linha que sustenta a armação [...] essa da imagem
        // [a raia hexagonal] também sai fora [...] Coloca rabiola em todas. Sorteia tudo."
        // Tudo sai de Resources/PipasModelos/npc_distribuicao.json (dado, não número no código):
        //  - quadradas: a pipa quadrada brasileira (armação "pentagono" em tools/historia/cap2/pipa/modelos_ref/extrair.py: vertical
        //    passando acima da vela + 2 travessas, o triângulo de cima aberto com a linha) — as 6 Raia_* de seda e as 10 Plastico_*;
        //    recebem a fração fracao3Varetas dos NPCs (0,85);
        //  - tingiveis: as quadradas de uma cor só (vela lisa): saem numa cor sorteada da paleta (a textura lisa vira branca e a cor
        //    vai no _BaseColor; normal, brilho e malha do modelo aprovado ficam iguais);
        //  - excluirNpc: nenhum NPC recebe; o resto do catálogo são as personalizadas (o que sobra da fração);
        //  - sorteio: um saco de "bolsa" posições com a proporção exata, embaralhado a cada volta (semente fixa); modelo e cores
        //    sorteados sem repetir o vizinho; a pipa sem cauda no modelo ganha a rabiola com física (classe Rabiola) em cores sorteadas.
        /// <summary>Dados da distribuição das pipas dos NPCs (Resources/PipasModelos/npc_distribuicao.json).</summary>
        [Serializable]
        public class DistribuicaoNpc
        {
            /// <summary>Fração dos NPCs com a pipa quadrada de 3 varetas (0..1); o resto fica com as personalizadas.</summary>
            public float fracao3Varetas = 0.85f;
            /// <summary>Tamanho do saco do sorteio (a proporção é exata a cada "bolsa" pipas).</summary>
            public int bolsa = 20;
            /// <summary>As quadradas de 3 varetas (predominantes).</summary>
            public string[] quadradas = new string[0];
            /// <summary>Quadradas de vela lisa: saem na cor sorteada.</summary>
            public string[] tingiveis = new string[0];
            /// <summary>Pipas-modelo que nenhum NPC recebe.</summary>
            public string[] excluirNpc = new string[0];
            /// <summary>Cores da vela (hex) para as tingíveis: cores de seda/plástico de pipa.</summary>
            public string[] paletaVela = new string[0];
            /// <summary>Cores das tiras da rabiola (hex): sacola.</summary>
            public string[] paletaRabiola = new string[0];
            /// <summary>Quadrada tingível das 5 crianças da história (cores do roteiro).</summary>
            public string quadradaHistoria = "Plastico_azul";
            /// <summary>Quantas crianças seguidas não repetem o mesmo modelo (e a mesma cor de vela).</summary>
            public int semRepetir = 8;
            /// <summary>Semente do sorteio (fixa: a mesma cidade todo jogo).</summary>
            public int semente = 2810;
        }

        /// <summary>Uma pipa sorteada para um NPC.</summary>
        public struct EscolhaNpc
        {
            public string modelo;
            /// <summary>A vela sai na <see cref="cor"/> (quadrada tingível).</summary>
            public bool tingir;
            public Color cor, rabiolaA, rabiolaB;
        }

        static DistribuicaoNpc distribuicao;
        /// <summary>A distribuição carregada (padrão seguro se o arquivo faltar).</summary>
        public static DistribuicaoNpc Distribuicao
        {
            get
            {
                if (distribuicao != null) return distribuicao;
                var ta = Resources.Load<TextAsset>("PipasModelos/npc_distribuicao");
                if (ta != null)
                {
                    try { distribuicao = JsonUtility.FromJson<DistribuicaoNpc>(ta.text); }
                    catch (Exception e) { Debug.LogError("[PipasModelos] npc_distribuicao inválido: " + e.Message); }
                }
                else Debug.LogError("[PipasModelos] falta Resources/PipasModelos/npc_distribuicao.json");
                var d = distribuicao ?? new DistribuicaoNpc();
                d.quadradas = d.quadradas ?? new string[0]; d.tingiveis = d.tingiveis ?? new string[0]; d.excluirNpc = d.excluirNpc ?? new string[0];
                d.paletaVela = d.paletaVela ?? new string[0]; d.paletaRabiola = d.paletaRabiola ?? new string[0];
                d.fracao3Varetas = Mathf.Clamp01(d.fracao3Varetas); d.bolsa = Mathf.Max(1, d.bolsa);
                distribuicao = d;
                return d;
            }
        }

        /// <summary>A pipa-modelo é a quadrada de 3 varetas?</summary>
        public static bool EhQuadrada(string modelo) => !string.IsNullOrEmpty(modelo) && Array.IndexOf(Distribuicao.quadradas, modelo) >= 0;
        /// <summary>A quadrada tem vela lisa (pode sair em qualquer cor)?</summary>
        public static bool EhTingivel(string modelo) => !string.IsNullOrEmpty(modelo) && Array.IndexOf(Distribuicao.tingiveis, modelo) >= 0;
        /// <summary>A pipa-modelo está fora dos NPCs? (07/12/2026: o lote 2 inteiro fica só na loja; a cidade continua como estava.)</summary>
        public static bool ForaDosNpc(string modelo) => !string.IsNullOrEmpty(modelo) && (Array.IndexOf(Distribuicao.excluirNpc, modelo) >= 0 || (De(modelo)?.lote ?? 0) == 2);

        /// <summary>
        /// 07/12/2026: a vitrine acabou de fotografar o ícone de uma pipa do lote 2 (<paramref name="copia"/>, que ela vai destruir). Se
        /// nenhuma pipa sob demanda usa o modelo, o prefab sai do cache e a limpeza seguinte (Resources.UnloadUnusedAssets, via
        /// <see cref="PipaVerse.Mundo.StreamingSetores.PedirLimpeza"/>) solta a textura do desenho se ninguém mais a usa. Abrir a aba
        /// Pipas fotografa as 237 sem deixar 237 texturas presas no cache.
        /// 08/12/2026 (Eduardo, vídeo 08/12: "quando tento empinar as pipas novas elas ficam invisíveis"): antes a textura era solta na
        /// hora com Resources.UnloadAsset — e é o MESMO asset que a pipa do jogador, a da mão e a vitrine grande usam. Com a textura
        /// solta o material (alphaMode BLEND do glTF) desenhava alfa 0: a pipa comprada sumia no voo e na mão. Nada é solto à força:
        /// o UnloadUnusedAssets só tira o que nenhum objeto vivo referencia.
        /// </summary>
        public static void SoltarIcone(string modelo, GameObject copia)
        {
            var i = De(modelo);
            if (i == null || i.lote != 2 || usos.ContainsKey(modelo)) return;
            prefabs.Remove(modelo);
            PipaVerse.Mundo.StreamingSetores.PedirLimpeza();
        }
        /// <summary>O modelo já traz cauda (rabo, fitas, biruta, rabiola) com física própria?</summary>
        public static bool TemCauda(string modelo) { var i = De(modelo); return i != null && i.cauda; }

        static string[] monte3, monteP;
        static Color[] coresVela, coresRab;
        static System.Random sorteio;
        static readonly List<bool> saco = new List<bool>();
        static readonly List<string> recentes = new List<string>();
        static readonly List<int> coresRecentes = new List<int>();
        static int ultimaRab = -1;

        static Color[] Cores(string[] hex, Color[] padrao)
        {
            var l = new List<Color>();
            foreach (var h in hex) if (ColorUtility.TryParseHtmlString(h, out var c)) l.Add(c);
            return l.Count > 0 ? l.ToArray() : padrao;
        }

        static void PrepararSorteio()
        {
            var d = Distribuicao;
            var tres = new List<string>(); var pers = new List<string>();
            foreach (var i in Todas)
            {
                if (ForaDosNpc(i.modelo)) continue;
                if (EhQuadrada(i.modelo)) tres.Add(i.modelo); else pers.Add(i.modelo);
            }
            monte3 = tres.ToArray(); monteP = pers.ToArray();
            var basicas = new[] { new Color(0.85f, 0.12f, 0.1f), new Color(0.97f, 0.8f, 0.12f), new Color(0.15f, 0.45f, 0.86f), new Color(0.2f, 0.65f, 0.25f) };
            coresVela = Cores(d.paletaVela, basicas); coresRab = Cores(d.paletaRabiola, basicas);
            sorteio = new System.Random(d.semente);
            saco.Clear(); recentes.Clear(); coresRecentes.Clear(); ultimaRab = -1;
            if (monte3.Length == 0) Debug.LogError("[PipasModelos] nenhuma quadrada no catálogo (npc_distribuicao.quadradas)");
        }

        /// <summary>Recomeça o sorteio dos NPCs (medição no editor; o jogo não precisa).</summary>
        public static void ReiniciarNpc() { monte3 = monteP = null; sorteio = null; distribuicao = null; }

        /// <summary>Sorteia um índice de 0..n−1 fora dos <paramref name="evitar"/> (se todos estão neles, entre todos).</summary>
        static int SortearFora(int n, Func<int, bool> evitar)
        {
            var ok = new List<int>();
            for (int i = 0; i < n; i++) if (!evitar(i)) ok.Add(i);
            return ok.Count > 0 ? ok[sorteio.Next(ok.Count)] : sorteio.Next(n);
        }

        static void Lembrar<T>(List<T> l, T v, int max) { l.Add(v); while (l.Count > Mathf.Max(1, max)) l.RemoveAt(0); }

        /// <summary>Índice sorteado em 0..n−1, diferente de <paramref name="evitar"/> (quando há mais de um).</summary>
        static int Sortear(int n, int evitar)
        {
            if (n <= 1) return 0;
            bool tira = evitar >= 0 && evitar < n;
            int k = sorteio.Next(tira ? n - 1 : n);
            return tira && k >= evitar ? k + 1 : k;
        }

        /// <summary>
        /// Sorteia a pipa da próxima criança que empina: quadrada ou personalizada pelo saco (proporção exata a cada
        /// <see cref="DistribuicaoNpc.bolsa"/>), o modelo sem repetir os das <see cref="DistribuicaoNpc.semRepetir"/> anteriores, a cor da vela (quadrada lisa) e as duas
        /// cores da rabiola sem repetir as da anterior. Modelo nulo se o catálogo não carregou.
        /// </summary>
        public static EscolhaNpc SortearNpc()
        {
            var e = new EscolhaNpc { cor = Color.white, rabiolaA = Color.white, rabiolaB = Color.white };
            if (Todas.Length == 0) return e;
            if (monte3 == null || monteP == null || sorteio == null) PrepararSorteio();
            if (monte3.Length == 0 && monteP.Length == 0) return e;
            if (saco.Count == 0)
            {
                var d = Distribuicao;
                int n3 = Mathf.RoundToInt(d.bolsa * d.fracao3Varetas);
                for (int i = 0; i < d.bolsa; i++) saco.Add(i < n3);
                for (int i = saco.Count - 1; i > 0; i--) { int j = sorteio.Next(i + 1); (saco[i], saco[j]) = (saco[j], saco[i]); }
            }
            bool quadrada = saco[saco.Count - 1]; saco.RemoveAt(saco.Count - 1);
            if (monteP.Length == 0) quadrada = true;
            if (monte3.Length == 0) quadrada = false;
            var monte = quadrada ? monte3 : monteP;
            int sem = Distribuicao.semRepetir;
            e.modelo = monte[SortearFora(monte.Length, i => recentes.Contains(monte[i]))];
            Lembrar(recentes, e.modelo, sem);
            if (EhTingivel(e.modelo))
            {
                int c = SortearFora(coresVela.Length, i => coresRecentes.Contains(i));
                Lembrar(coresRecentes, c, Mathf.Min(sem, coresVela.Length - 1));
                e.tingir = true; e.cor = coresVela[c];
            }
            int a = Sortear(coresRab.Length, ultimaRab), b = Sortear(coresRab.Length, a); ultimaRab = a;
            e.rabiolaA = coresRab[a]; e.rabiolaB = coresRab[b];
            return e;
        }

        /// <summary>Só o modelo do sorteio (compatível com o antigo).</summary>
        public static string ParaNpc() => SortearNpc().modelo;

        /// <summary>
        /// Põe a pipa sorteada na pipa do NPC: a cor da vela (tingível) antes de montar, o modelo, e a rabiola com física nas cores
        /// sorteadas quando o modelo não traz cauda (o que traz fica com a dele: lei de 28/10, nada escondido). Quem cria um
        /// <see cref="Rival"/> depois mantém o tail (Rival usa <see cref="TemCauda"/>).
        /// </summary>
        public static void AplicarNpc(Pipa kite, EscolhaNpc e)
        {
            if (kite == null || string.IsNullOrEmpty(e.modelo)) return;
            kite.CorVelaRef = e.tingir ? e.cor : (Color?)null;
            kite.TrocarModeloRef(e.modelo);
            kite.tail = !TemCauda(e.modelo);
            kite.CoresRabiola(e.rabiolaA, e.rabiolaB);
        }

        // ------------------------------------------------------------------ vela tingida (quadradas lisas)
        static readonly Dictionary<string, Material> tingidas = new Dictionary<string, Material>();

        /// <summary>
        /// Troca o material da vela do modelo (o de nome "&lt;modelo&gt;_...") por uma cópia com textura branca e a cor pedida — só
        /// nas quadradas de vela lisa (<see cref="EhTingivel"/>). Material compartilhado por (material, cor), sem bloco de
        /// propriedades (que tiraria a pipa do GPU Resident Drawer). Chamado pela <see cref="Pipa"/> sempre que o corpo é montado.
        /// </summary>
        public static void TingirVela(GameObject corpo, string modelo, Color cor)
        {
            if (corpo == null || !EhTingivel(modelo)) return;
            string prefixo = modelo + "_";
            foreach (var r in corpo.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials; bool mudou = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.name.StartsWith(prefixo) || m.name.EndsWith("_tinta")) continue;
                    string chave = m.name + "#" + ColorUtility.ToHtmlStringRGB(cor);
                    if (!tingidas.TryGetValue(chave, out var t) || t == null)
                    {
                        t = new Material(m) { name = m.name + "_tinta" };
                        if (t.HasProperty("_BaseMap")) t.SetTexture("_BaseMap", Texture2D.whiteTexture);
                        if (t.HasProperty("_MainTex")) t.SetTexture("_MainTex", Texture2D.whiteTexture);
                        if (t.HasProperty("_BaseColor")) t.SetColor("_BaseColor", cor);
                        if (t.HasProperty("_Color")) t.SetColor("_Color", cor);
                        tingidas[chave] = t;
                    }
                    mats[i] = t; mudou = true;
                }
                if (mudou) r.sharedMaterials = mats;
            }
        }

        static void SoltarTingidas()
        {
            foreach (var m in tingidas.Values)
                if (m != null) { if (Application.isPlaying) UnityEngine.Object.Destroy(m); else UnityEngine.Object.DestroyImmediate(m); }
            tingidas.Clear();
        }

        /// <summary>As pipas-modelo como skins da Reelo Pipas (chamado pelo <see cref="Demo.Catalogo"/>).</summary>
        public static void AdicionarAoCatalogo(List<Demo.Catalogo.Item> itens)
        {
            itens.RemoveAll(i => !string.IsNullOrEmpty(i.modeloRef));
            foreach (var p in Todas)
                itens.Add(new Demo.Catalogo.Item
                {
                    id = p.id, nome = p.nome, tipo = "skin", preco = p.preco, cor = Color.white, material = p.Material, modeloRef = p.modelo,
                    descricao = p.descricao
                });
        }
    }

    /// <summary>
    /// 08/12/2026 (Eduardo: "arruma essas coisas que tu viu também" — a pipa do lote 2 no céu bem mais escura que o ícone da loja):
    /// a vela do lote 2 é uma folha só com o PBR do glTF; no voo ela fica de frente para o jogador, lá embaixo, e a face vista quase
    /// não pega sol (só a luz ambiente: no Play de 08/12 a "Charuto do Tubarão Ciano" saiu com 37 % da cor do desenho). Papel de
    /// seda de verdade acende contra o sol. Aqui a cor do desenho sobe (até 2,2×) quando a face vista não pega sol, e volta a 1× com
    /// o sol batendo de frente, à noite e perto da câmera (na mão, na loja). Vai no baseColorFactor de uma cópia do material desta
    /// pipa — sem palavra-chave de shader (o _EMISSIVE do glTF é shader_feature e não iria para a build, porque nenhum material do
    /// lote 2 o usa) e sem bloco de propriedades (que tira a pipa do GPU Resident Drawer).
    /// </summary>
    public class BrilhoSedaLote2 : MonoBehaviour
    {
        const float GANHO = 1.2f;          // 1 + 1,2 = 2,2× na face que não pega sol nenhum
        const float PERTO = 3f, LONGE = 8f; // distância da câmera: 1× até 3 m (na mão), cheio a partir de 8 m (no ar)
        static readonly int idCor = Shader.PropertyToID("baseColorFactor");
        Material[] copias; Vector4[] bases;
        float atual = 1f;

        void Start()
        {
            var lista = new List<Material>(); var bs = new List<Vector4>();
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials; bool mudou = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty(idCor)) continue;
                    var c = new Material(m) { name = m.name + "_brilho" };
                    mats[i] = c; mudou = true;
                    lista.Add(c); bs.Add(m.GetVector(idCor));
                }
                if (mudou) r.sharedMaterials = mats;
            }
            copias = lista.ToArray(); bases = bs.ToArray();
            if (copias.Length == 0) enabled = false;
        }

        void LateUpdate()
        {
            float alvo = 1f;
            var sol = RenderSettings.sun; var cam = Camera.main;
            if (sol != null && sol.isActiveAndEnabled && cam != null)
            {
                Vector3 p = transform.position, n = transform.forward;               // frente da vela (+Z do Corpo)
                Vector3 paraCam = cam.transform.position - p;
                if (Vector3.Dot(n, paraCam) < 0f) n = -n;                             // a face que a câmera está vendo
                float luz = Mathf.Max(0f, Vector3.Dot(n, -sol.transform.forward));    // quanto sol bate nela (0 = nenhum)
                float noAr = Mathf.InverseLerp(PERTO, LONGE, paraCam.magnitude);
                float dia = Mathf.Clamp01(sol.intensity);
                alvo = 1f + GANHO * (1f - luz) * noAr * dia;
            }
            if (Mathf.Abs(alvo - atual) < 0.005f) return;
            atual = Mathf.MoveTowards(atual, alvo, Time.deltaTime * 2f);
            for (int i = 0; i < copias.Length; i++)
            {
                if (copias[i] == null) continue;
                var b = bases[i];
                copias[i].SetVector(idCor, new Vector4(b.x * atual, b.y * atual, b.z * atual, b.w));
            }
        }

        void OnDestroy()
        {
            if (copias == null) return;
            foreach (var c in copias) if (c != null) Destroy(c);
        }
    }
}
