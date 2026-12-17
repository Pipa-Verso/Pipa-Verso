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
        static void RegistrarSoltar() => CargaCidade.AoSair("PipasModelos", () => { prefabs.Clear(); pedidos.Clear(); usos.Clear(); });   // prefabs de Resources: só soltar a referência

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
            mod.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            foreach (var t in mod.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Tri.CamadaPipa;
            // 28/10/2026 (Eduardo: "faça a física pra elas"): a cauda do modelo balança, cai e segue o vento
            if (mod.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) mod.AddComponent<CaudaFisica>();
            return g;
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
        // 11/11/2026 (agente 1A, Eduardo: "remova as pipas simples de 2 varetas [...] as pipas que mais são usadas na vida real são as
        // de 3 varetas [...] vamos deixar elas predominantes e as personalizadas com outros formatos serão pouco usadas pelos NPCs"):
        // a distribuição sai de Resources/PipasModelos/npc_distribuicao.json (dado, não número no código):
        //  - tresVaretas: as pipas-modelo de 3 varetas de bambu (armação "pentagono" em tools/historia/cap2/pipa/modelos_ref/extrair.py:
        //    vertical + 2 travessas — as 6 Raia_* de seda e as 10 Plastico_*); recebem a fração fracao3Varetas dos NPCs (0,85);
        //  - excluirNpc: as de 2 varetas (vertical + 1 travessa, armação "losango") — nenhum NPC recebe;
        //  - o resto (delta, arco, pássaro, borboleta, patang...) são as personalizadas: a fração que sobra (0,15), espalhada por igual;
        //  - pipaRealistaNpc: a pipa realista tingível de 3 varetas (PipaRealista "raia_fina": hexágono, vertical + 2 diagonais) para
        //    quem precisa de cor própria (as 5 crianças da história, cores do roteiro) ou se o catálogo não carregar.
        /// <summary>Dados da distribuição das pipas dos NPCs (Resources/PipasModelos/npc_distribuicao.json).</summary>
        [Serializable]
        public class DistribuicaoNpc
        {
            /// <summary>Fração dos NPCs com pipa de 3 varetas (0..1); o resto fica com as personalizadas.</summary>
            public float fracao3Varetas = 0.85f;
            /// <summary>Pipas-modelo de 3 varetas (as predominantes).</summary>
            public string[] tresVaretas = new string[0];
            /// <summary>Pipas-modelo que nenhum NPC recebe (as de 2 varetas).</summary>
            public string[] excluirNpc = new string[0];
            /// <summary>Modelo da pipa realista tingível de 3 varetas ("&lt;formato&gt;_&lt;vareta&gt;").</summary>
            public string pipaRealistaNpc = "raia_fina";
            /// <summary>Semente do embaralhamento dos montes (fixa: a mesma cidade todo jogo).</summary>
            public int semente = 2810;
        }

        static DistribuicaoNpc distribuicao;
        /// <summary>A distribuição carregada (padrão seguro se o arquivo faltar: 85 % de 3 varetas, pipa realista "raia_fina").</summary>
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
                if (distribuicao == null) distribuicao = new DistribuicaoNpc();
                if (distribuicao.tresVaretas == null) distribuicao.tresVaretas = new string[0];
                if (distribuicao.excluirNpc == null) distribuicao.excluirNpc = new string[0];
                if (string.IsNullOrEmpty(distribuicao.pipaRealistaNpc)) distribuicao.pipaRealistaNpc = "raia_fina";
                distribuicao.fracao3Varetas = Mathf.Clamp01(distribuicao.fracao3Varetas);
                return distribuicao;
            }
        }

        /// <summary>Pipa realista tingível de 3 varetas para NPC com cor própria (modelo de <see cref="Pipa.TrocarModelo"/>).</summary>
        public static string PipaRealistaNpc => Distribuicao.pipaRealistaNpc;

        /// <summary>A pipa-modelo é de 3 varetas (lista tresVaretas da distribuição)?</summary>
        public static bool EhTresVaretas(string modelo) => !string.IsNullOrEmpty(modelo) && Array.IndexOf(Distribuicao.tresVaretas, modelo) >= 0;

        /// <summary>A pipa-modelo está fora dos NPCs (2 varetas)?</summary>
        public static bool ForaDosNpc(string modelo) => !string.IsNullOrEmpty(modelo) && Array.IndexOf(Distribuicao.excluirNpc, modelo) >= 0;

        static string[] monte3, monteP;
        static long dadas, dadas3, dadasP;

        static string[] Embaralhar(List<string> l, System.Random r)
        {
            var a = l.ToArray();
            for (int i = a.Length - 1; i > 0; i--) { int j = r.Next(i + 1); (a[i], a[j]) = (a[j], a[i]); }
            return a;
        }

        static void MontarMontes()
        {
            var d = Distribuicao;
            var tres = new List<string>(); var pers = new List<string>();
            foreach (var i in Todas)
            {
                if (ForaDosNpc(i.modelo)) continue;
                if (EhTresVaretas(i.modelo)) tres.Add(i.modelo); else pers.Add(i.modelo);
            }
            var r = new System.Random(d.semente);
            monte3 = Embaralhar(tres, r);
            monteP = Embaralhar(pers, r);
            if (monte3.Length == 0) Debug.LogError("[PipasModelos] nenhuma pipa de 3 varetas no catálogo (npc_distribuicao.tresVaretas)");
        }

        /// <summary>Recomeça a sequência dos NPCs (medição no editor; o jogo não precisa).</summary>
        public static void ReiniciarNpc() { monte3 = monteP = null; dadas = dadas3 = dadasP = 0; distribuicao = null; }

        /// <summary>
        /// Modelo da pipa da próxima criança que empina. A n-ésima criança fica com uma personalizada só quando a conta
        /// floor((n+1)·(1 − fracao3Varetas)) sobe (Bresenham): em qualquer trecho da sequência a fração bate (erro &lt; 1 pipa), e as
        /// personalizadas ficam espalhadas (com 0,85: a 7ª, a 14ª, a 20ª...). Cada grupo tem o seu monte embaralhado (semente fixa) e
        /// dado em sequência: as 16 de 3 varetas giram antes de repetir, as personalizadas idem. Nunca dá uma de excluirNpc.
        /// Nulo se o catálogo não carregou (quem chama usa <see cref="PipaRealistaNpc"/>).
        /// </summary>
        public static string ParaNpc()
        {
            if (Todas.Length == 0) return null;
            if (monte3 == null || monteP == null) MontarMontes();
            if (monte3.Length == 0 && monteP.Length == 0) return null;
            double q = Math.Round(1.0 - Distribuicao.fracao3Varetas, 4);   // 0,85 em float = 0,8500000238: sem arredondar, 120 davam 17 e não 18
            long n = dadas++;
            bool personalizada = Math.Floor((n + 1) * q + 1e-6) > Math.Floor(n * q + 1e-6);
            if (monteP.Length == 0) personalizada = false;
            if (monte3.Length == 0) personalizada = true;
            return personalizada ? monteP[dadasP++ % monteP.Length] : monte3[dadas3++ % monte3.Length];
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
}
