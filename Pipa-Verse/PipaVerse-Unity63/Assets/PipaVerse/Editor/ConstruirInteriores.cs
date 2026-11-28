using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Salas por dentro das três lojas (Reelo Pipas, Reelo Wear, Barbearia da Quebrada),
    /// na identidade visual do jogo (a imagem de referência da Reelo City): paredes de
    /// reboco em cores fortes e quentes com base de pedra, portas e venezianas verdes,
    /// toldos listrados com mãos-francesas, vasos de terracota com plantas, grafite
    /// colorido, bandeirinhas e luz dourada.
    /// As salas ficam fora do mapa (abaixo do chão) e não mexem em nada da cidade: o
    /// jogador entra pela porta da fachada (Jogo.EntrarInterior). Pontos de uso são filhos
    /// vazios: "entrada", "porta", "balcao", "vendedor", "parede_fundo", "prateleira_esq",
    /// "prateleira_dir". A decoração que depende do catálogo (pipas, carretéis, bonés,
    /// mochilas) é montada no jogo (Jogo.DecorarInteriores). Os móveis procedurais são
    /// provisórios até chegarem os modelos da lista (Elementos Cenario/Interiores).
    /// </summary>
    public static class ConstruirInteriores
    {
        const string PastaMat = "Assets/PipaVerse/Materiais/Interiores";
        const string PastaTex = "Assets/PipaVerse/Texturas";
        const string PastaGerada = "Assets/PipaVerse/Texturas/interiores";
        public const float Altura = 3.2f;
        /// <summary>Canto das salas: bem abaixo do chão da cidade.</summary>
        public static readonly Vector3 Origem = new Vector3(0f, -80f, 0f);

        // paleta da referência
        static readonly Color Amarelo = Hex("F6BF26"), Laranja = Hex("F0642F"), Coral = Hex("EE5A45"), Turquesa = Hex("22B3A6"),
            Azul = Hex("2E86DE"), AzulCeu = Hex("58B7F2"), Verde = Hex("1E7A57"), VerdeFolha = Hex("4DAA3A"), Rosa = Hex("F06C9B"),
            Branco = Hex("F4EFE6"), Terracota = Hex("C8663A");

        public struct Sala
        {
            public string id;
            public Vector3 centro;
            public float largura, fundo;
            public Color parede, destaque;
        }

        public static Sala[] Salas =>
            new[]
            {
                new Sala { id = "pipas", centro = Origem + new Vector3(0f, 0f, 0f), largura = 7f, fundo = 9f, parede = Amarelo, destaque = Turquesa },
                new Sala { id = "roupas", centro = Origem + new Vector3(40f, 0f, 0f), largura = 8f, fundo = 10f, parede = Coral, destaque = Azul },
                new Sala { id = "barbearia", centro = Origem + new Vector3(80f, 0f, 0f), largura = 6f, fundo = 8f, parede = Turquesa, destaque = Amarelo },
            };

        // materiais compartilhados (preenchidos em Construir)
        static Material mMadeira, mMadeiraClara, mTeto, mRodape, mTampo, mMetal, mEscuro, mLuz, mRua, mEspelho, mCourino, mCromado,
            mPedra, mPedraClara, mVerde, mCeu, mCortina, mBarra;
        static readonly List<Material> mBandeira = new List<Material>();

        [MenuItem("Pipa Verse/Construir interiores das lojas")]
        public static void Construir()
        {
            var antigo = GameObject.Find("Interiores");
            if (antigo != null) Object.DestroyImmediate(antigo);
            var raiz = new GameObject("Interiores");
            if (!AssetDatabase.IsValidFolder(PastaMat)) AssetDatabase.CreateFolder("Assets/PipaVerse/Materiais", "Interiores");
            if (!AssetDatabase.IsValidFolder(PastaGerada)) AssetDatabase.CreateFolder(PastaTex, "interiores");

            mMadeira = Triplanar("int_madeira", "madeira", Hex("8A5A36"), 1.2f, 0.7f);
            mMadeiraClara = Triplanar("int_madeira_clara", "madeira", Hex("D8B07A"), 1.2f, 0.7f);
            mPedra = Triplanar("int_pedra", "pedra", Hex("E6DCCB"), 1.6f, 1.0f);
            mTeto = Liso("int_teto", Hex("F6EFE2"), 0.1f);
            mRodape = Liso("int_rodape", Hex("3A2E26"), 0.3f);
            mTampo = Liso("int_tampo", Hex("EDE3D0"), 0.55f);
            mPedraClara = Liso("int_pedra_clara", Hex("E9E0CF"), 0.25f);
            mMetal = Liso("int_metal", Hex("5A5F66"), 0.6f, 0.8f);
            mEscuro = Liso("int_escuro", Hex("15151A"), 0.8f);
            mVerde = Liso("int_verde", Verde, 0.45f);
            mBarra = Liso("int_barra", Hex("C9CCD1"), 0.85f, 1f);
            mLuz = Emissivo("int_luz_tubo", Hex("FFF1D6"), 3.5f);
            mRua = Emissivo("int_luz_rua", Hex("FFE9B8"), 1.8f);
            mCeu = Emissivo("int_ceu_janela", AzulCeu, 1.3f);
            mEspelho = Liso("int_espelho", Hex("C4CCD4"), 0.97f, 1f);
            mCourino = Liso("int_courino", Hex("B3261E"), 0.55f);
            mCromado = Liso("int_cromado", Hex("D2D4D8"), 0.9f, 1f);
            mCortina = Liso("int_cortina", Verde, 0.2f);
            mBandeira.Clear();
            foreach (var (n, c) in new[] { ("vermelha", Coral), ("amarela", Amarelo), ("azul", Azul), ("verde", VerdeFolha), ("laranja", Laranja), ("rosa", Rosa), ("turquesa", Turquesa) })
                mBandeira.Add(Liso($"int_bandeira_{n}", c, 0.3f, 0f, true));

            foreach (var s in Salas)
            {
                var sala = new GameObject($"Interior_{s.id}");
                sala.transform.SetParent(raiz.transform, false);
                sala.transform.position = s.centro;
                Casca(sala, s);
                if (s.id == "pipas") LojaPipas(sala, s);
                else if (s.id == "roupas") LojaRoupas(sala, s);
                else Barbearia(sala, s);
            }
            EditorUtility.SetDirty(raiz);
            Debug.Log("Interiores construídos");
        }

        // ================================================================ casca comum
        static void Casca(GameObject sala, Sala s)
        {
            float w = s.largura, d = s.fundo, h = Altura;
            const float e = 0.2f;
            // porcelanato polido 80×80 (a textura cobre 2×2 peças) e paredes brancas lisas, acetinadas
            var piso = Triplanar("int_piso_porcelanato", "porcelanato", Color.white, 1.6f, 0.8f, 1f);
            var parede = Triplanar("int_parede_branca", "reboco_pintado", Hex("F3F1EC"), 2.5f, 0.1f, 0.75f);
            var destaque = parede;

            Caixa(sala, "piso", new Vector3(0, -0.1f, 0), new Vector3(w + 2 * e, 0.2f, d + 2 * e), piso);
            Caixa(sala, "teto", new Vector3(0, h + 0.1f, 0), new Vector3(w + 2 * e, 0.2f, d + 2 * e), mTeto);
            Caixa(sala, "parede_fundo_m", new Vector3(0, h / 2, d / 2 + e / 2), new Vector3(w, h, e), destaque);
            Caixa(sala, "parede_esq", new Vector3(-w / 2 - e / 2, h / 2, 0), new Vector3(e, h, d), parede);
            Caixa(sala, "parede_dir", new Vector3(w / 2 + e / 2, h / 2, 0), new Vector3(e, h, d), parede);
            const float porta = 1.5f, altPorta = 2.4f;
            float lado = (w - porta) / 2f;
            Caixa(sala, "frente_esq", new Vector3(-w / 2 + lado / 2, h / 2, -d / 2 - e / 2), new Vector3(lado, h, e), parede);
            Caixa(sala, "frente_dir", new Vector3(w / 2 - lado / 2, h / 2, -d / 2 - e / 2), new Vector3(lado, h, e), parede);
            Caixa(sala, "frente_cima", new Vector3(0, (altPorta + h) / 2, -d / 2 - e / 2), new Vector3(porta, h - altPorta, e), parede);
            // luz do dia pela porta, batente verde e a porta de madeira verde aberta
            Caixa(sala, "rua", new Vector3(0, altPorta / 2, -d / 2 - e - 0.6f), new Vector3(porta + 0.6f, altPorta + 0.4f, 0.05f), mRua, false);
            Caixa(sala, "rua_chao", new Vector3(0, -0.05f, -d / 2 - e - 0.3f), new Vector3(porta + 0.6f, 0.1f, 0.8f), mRua, false);
            Caixa(sala, "porta_bloqueio", new Vector3(0, altPorta / 2, -d / 2 - e / 2 - 0.1f), new Vector3(porta, altPorta, 0.1f), null);
            Caixa(sala, "batente_esq", new Vector3(-porta / 2 - 0.06f, altPorta / 2, -d / 2 - 0.02f), new Vector3(0.12f, altPorta, 0.1f), mVerde, false);
            Caixa(sala, "batente_dir", new Vector3(porta / 2 + 0.06f, altPorta / 2, -d / 2 - 0.02f), new Vector3(0.12f, altPorta, 0.1f), mVerde, false);
            Caixa(sala, "batente_cima", new Vector3(0, altPorta + 0.06f, -d / 2 - 0.02f), new Vector3(porta + 0.24f, 0.12f, 0.1f), mVerde, false);
            var folha = Caixa(sala, "porta_folha", new Vector3(-porta / 2 + 0.02f, altPorta / 2 - 0.02f, -d / 2 + 0.33f), new Vector3(0.05f, altPorta - 0.06f, 0.7f), mVerde, false);
            folha.transform.localRotation = Quaternion.Euler(0, -12f, 0);

            // rodapé de porcelanato (10 cm)
            const float hr = 0.1f, er = 0.012f;
            var rodape = Liso("int_rodape_porcelanato", Hex("E4E0D9"), 0.8f);
            Caixa(sala, "rodape_fundo", new Vector3(0, hr / 2, d / 2 - er / 2), new Vector3(w, hr, er), rodape, false);
            Caixa(sala, "rodape_esq", new Vector3(-w / 2 + er / 2, hr / 2, 0), new Vector3(er, hr, d), rodape, false);
            Caixa(sala, "rodape_dir", new Vector3(w / 2 - er / 2, hr / 2, 0), new Vector3(er, hr, d), rodape, false);
            Caixa(sala, "rodape_frente_e", new Vector3(-w / 2 + lado / 2, hr / 2, -d / 2 + er / 2), new Vector3(lado, hr, er), rodape, false);
            Caixa(sala, "rodape_frente_d", new Vector3(w / 2 - lado / 2, hr / 2, -d / 2 + er / 2), new Vector3(lado, hr, er), rodape, false);


            // janela com venezianas verdes abertas e céu atrás (parede direita, na frente)
            Janela(sala, new Vector3(w / 2 - 0.005f, 1.75f, -d / 2 + 1.6f), 90f);

            // luminárias de tubo em grade 2×2, luz branca quente: parede branca fica branca, não cinza
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * w * 0.24f;
                float z = (i < 2 ? -1f : 1f) * d * 0.22f;
                Caixa(sala, $"luminaria_{i}", new Vector3(x, h - 0.03f, z), new Vector3(1.3f, 0.06f, 0.22f), mMetal, false);
                Caixa(sala, $"tubo_{i}", new Vector3(x, h - 0.07f, z), new Vector3(1.2f, 0.04f, 0.14f), mLuz, false);
                var lgo = new GameObject($"luz_{i}");
                lgo.transform.SetParent(sala.transform, false);
                lgo.transform.localPosition = new Vector3(x, h - 0.4f, z);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = Mathf.Max(w, d) * 0.85f;
                l.intensity = 3.6f;
                l.color = Hex("FFF1E0");
                l.shadows = LightShadows.None;
            }

            // vasos na entrada
            Vaso(sala, "vaso_palmeirinha", new Vector3(-w / 2 + 0.45f, 0, -d / 2 + 0.5f), 1.25f);
            Vaso(sala, "vaso_folhagem", new Vector3(w / 2 - 0.45f, 0, -d / 2 + 0.5f), 0.9f);

            // reflexo da própria sala (espelho, piso) em vez do céu de fora
            var sonda = new GameObject("reflexo").AddComponent<ReflectionProbe>();
            sonda.transform.SetParent(sala.transform, false);
            sonda.transform.localPosition = new Vector3(0, h * 0.55f, 0);
            sonda.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            sonda.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            sonda.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            sonda.size = new Vector3(w + 0.4f, h + 0.4f, d + 0.4f);
            sonda.boxProjection = true;
            sonda.resolution = 128;
            sonda.importance = 10;

            Ponto(sala, "entrada", new Vector3(0, 0.05f, -d / 2 + 1.3f), 0f);
            Ponto(sala, "porta", new Vector3(0, 0f, -d / 2 + 0.5f), 180f);
            Ponto(sala, "parede_fundo", new Vector3(0, 0f, d / 2 - 0.08f), 180f);
            Ponto(sala, "prateleira_esq", new Vector3(-w / 2 + 0.2f, 0f, 0.5f), 90f);
            Ponto(sala, "prateleira_dir", new Vector3(w / 2 - 0.2f, 0f, 0.5f), -90f);
        }

        // ================================================================ lojas
        static void LojaPipas(GameObject sala, Sala s)
        {
            float w = s.largura, d = s.fundo, h = Altura;
            float zb = d / 2 - 2.2f;
            Prateleiras(sala, w, Turquesa);
            Toldo(sala, new Vector3(w / 2 - 0.02f, 2.55f, -d / 2 + 1.6f), 1.5f, "listras_azul", Azul, 90f);
            Mural(sala, "grafite_06", new Vector3(-w / 2 + 0.03f, 1.95f, -d / 2 + 1.2f), -90f, 1.5f);
            // balcão com caixa registradora, colas e tesouras (os carretéis vêm no jogo, na ponta esquerda)
            var balcao = Movel(sala, "balcao_caixa", new Vector3(0, 0, zb), 180f, 1.0f);
            float topo = Topo(sala, balcao);
            Movel(sala, "caixa_registradora", new Vector3(0.72f, topo, zb), 180f, 0.28f);
            Movel(sala, "tesoura_pequena", new Vector3(0.28f, topo, zb - 0.12f), 160f, 0.14f);
            Movel(sala, "tubo_cola", new Vector3(0.08f, topo, zb - 0.16f), 200f, 0.11f);
            Movel(sala, "cola_bastao", new Vector3(-0.05f, topo, zb - 0.1f), 180f, 0.13f);
            Movel(sala, "tesoura_grande", new Vector3(0.12f, topo, zb + 0.12f), 120f, 0.25f, false);
            // painel perfurado atrás do balcão (as pipas ficam penduradas nele)
            Movel(sala, "painel_perfurado", new Vector3(0, 1.1f, d / 2 - 0.06f), 180f, 1.45f);
            // cestos: o redondo com o feixe de varetas, o quadrado ao lado do balcão
            Movel(sala, "cesto_redondo", new Vector3(w / 2 - 0.6f, 0, -d / 2 + 1.1f), 0f, 0.55f);
            Movel(sala, "varetas_bambu", new Vector3(w / 2 - 0.6f, 0.08f, -d / 2 + 1.1f), 0f, 1.05f);
            // prateleira da direita, em cima: cones de linha, rolos de seda e o rádio
            float px = w / 2 - 0.2f;
            Movel(sala, "cones_linha", new Vector3(px, 1.92f, 1.3f), -90f, 0.45f, false);
            Movel(sala, "papel_seda", new Vector3(px, 1.92f, 0.3f), -90f, 0.5f, false);
            Movel(sala, "radio_3", new Vector3(px, 1.92f, -0.6f), -90f, 0.18f);
            Movel(sala, "relogio_3", new Vector3(w / 2 - 0.03f, 2.45f, -1.3f), -90f, 0.38f);
            // lousa de preços na parede da frente, ao lado da porta
            Movel(sala, "quadro_negro", new Vector3(-2.2f, 1.1f, -d / 2 + 0.04f), 0f, 1.3f, false);
            Movel(sala, "banco_madeira_1", new Vector3(-1.4f, 0, zb - 1.1f), 30f, 0.7f);
            // canto do fundo: engradados com o filtro de barro; do outro lado, caixas de plástico
            var eng = Movel(sala, "engradado_madeira", new Vector3(-w / 2 + 0.45f, 0, d / 2 - 0.4f), 0f, 0.42f);
            Movel(sala, "filtro_barro", new Vector3(-w / 2 + 0.45f, Topo(sala, eng), d / 2 - 0.4f), 180f, 0.5f);
            var ep = Movel(sala, "engradado_plastico", new Vector3(w / 2 - 0.5f, 0, d / 2 - 0.4f), 0f, 0.36f);
            Movel(sala, "engradado_plastico", new Vector3(w / 2 - 0.5f, Topo(sala, ep), d / 2 - 0.4f), 10f, 0.36f);
            Teto(sala, d, zb);
            Cartaz(sala, "poster_pipas", new Vector3(2.2f, 1.1f, -d / 2 + 0.03f), 180f, 1.25f);
            Vaso(sala, "vaso_arbusto", new Vector3(-w / 2 + 0.45f, 0, d / 2 - 1.2f), 0.95f);
            Ponto(sala, "balcao", new Vector3(0, 0f, zb - 1.0f), 0f);
            Ponto(sala, "vendedor", new Vector3(0, 0f, zb + 0.8f), 180f);
            Ponto(sala, "letreiro", new Vector3(0, 2.95f, d / 2 - 0.06f), 180f);
            Ponto(sala, "cena", new Vector3(0, 0f, zb - 1.3f), 180f);
        }

        static void LojaRoupas(GameObject sala, Sala s)
        {
            float w = s.largura, d = s.fundo, h = Altura;
            float zb = d / 2 - 2.2f;
            Prateleiras(sala, w, Branco);
            // balcão: caixa registradora e pilha de roupas (boné e mochila de destaque vêm no jogo)
            var balcao = Movel(sala, "balcao_caixa", new Vector3(0, 0, zb), 180f, 1.0f);
            float topo = Topo(sala, balcao);
            Movel(sala, "caixa_registradora", new Vector3(0.72f, topo, zb), 180f, 0.28f);
            Movel(sala, "pilhas_roupas", new Vector3(-0.3f, topo, zb), 180f, 0.28f);
            // araras com as roupas Genies de verão (versões estáticas com cabide, geradas no Blender)
            Arara(sala, new Vector3(-1.5f, 0, -1.6f), new[] {
                "roupa_dress_1_es", "roupa_shirt_1_es", "roupa_dress_2_ad" });
            Arara(sala, new Vector3(1.5f, 0, -1.6f), new[] {
                "roupa_dress_2_es", "roupa_dress_3_es", "roupa_dress_1_ad" });
            // vitrine da entrada: manequim
            Movel(sala, "manequim", new Vector3(-w / 2 + 0.9f, 0, -d / 2 + 1.0f), 150f, 1.72f);
            // fundo: estante com roupas, espelho de pé, provador de cortina
            // canto do fundo: engradados com o rádio em cima
            var eng = Movel(sala, "engradado_madeira", new Vector3(-2.5f, 0, d / 2 - 0.35f), 0f, 0.42f);
            var eng2 = Movel(sala, "engradado_madeira", new Vector3(-2.5f, Topo(sala, eng), d / 2 - 0.35f), 8f, 0.42f);
            Movel(sala, "radio_2", new Vector3(-2.5f, Topo(sala, eng2), d / 2 - 0.35f), 170f, 0.22f);
            Movel(sala, "espelho_pe", new Vector3(-w / 2 + 0.45f, 0, d / 2 - 0.65f), 90f, 1.7f);
            Provador(sala, w, d);
            // parede esquerda: expositor de chinelos e cabideiro
            Movel(sala, "expositor_chinelos", new Vector3(-w / 2 + 0.05f, 0.5f, -d / 2 + 2.4f), 90f, 1.25f);
            Movel(sala, "cabideiro_parede", new Vector3(-w / 2 + 0.05f, 1.95f, 3.0f), 90f, 1.4f, false);
            // peças de frente penduradas no cabideiro da parede
            string[] naParede = { "roupa_shorts_1_es", "roupa_shirt_3_ad", "roupa_skirt_1_es", "roupa_skirt_1_ad" };
            for (int i = 0; i < naParede.Length; i++)
                Roupa(sala, naParede[i], new Vector3(-w / 2 + 0.16f, 2.02f, 3.0f + (i - 1.5f) * 0.44f), 90f);
            Movel(sala, "relogio_2", new Vector3(2.3f, 2.35f, d / 2 - 0.04f), 180f, 0.4f);
            Mural(sala, "grafite_04", new Vector3(2.4f, 1.9f, -d / 2 + 0.03f), 180f, 1.4f);
            Cartaz(sala, "poster_roupas", new Vector3(-2.4f, 1.0f, -d / 2 + 0.03f), 180f, 1.3f);
            Teto(sala, d, zb);
            Vaso(sala, "vaso_palmeirinha", new Vector3(w / 2 - 0.5f, 0, -d / 2 + 2.2f), 1.2f);
            Ponto(sala, "balcao", new Vector3(0, 0f, zb - 1.0f), 0f);
            Ponto(sala, "vendedor", new Vector3(0, 0f, zb + 0.8f), 180f);
            Ponto(sala, "letreiro", new Vector3(0, 2.95f, d / 2 - 0.06f), 180f);
        }

        static void Barbearia(GameObject sala, Sala s)
        {
            float w = s.largura, d = s.fundo, h = Altura;
            // bancada com espelho na parede direita; cadeira de barbeiro virada para ela
            var bancada = Movel(sala, "balcao_barbeiro_espelho", new Vector3(w / 2 - 0.3f, 0, 0.8f), -90f, 2.1f);
            var c = new Vector3(w / 2 - 1.3f, 0f, 0.8f);
            // cadeira virada para o salão, de costas para o espelho: o rosto fica de frente para a câmera
            var cadeira = Movel(sala, "cadeira_barbeiro", c, -90f, 1.1f);
            Ponto(sala, "cena", c, -90f);
            Ponto(sala, "balcao", new Vector3(c.x - 0.75f, 0f, c.z), -90f);
            // colisão com a forma real da cadeira, só para consultas (camada SoCamera: não
            // empurra ninguém): a cena mede nela a altura do assento para o corpo assentar
            if (cadeira != null)
            {
                foreach (var mf in cadeira.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null) continue;
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mf.gameObject.layer = Tri.CamadaSoCamera;
                }
                var bc = Limites(cadeira.GetComponentsInChildren<Renderer>());
                Ponto(sala, "assento", sala.transform.InverseTransformPoint(new Vector3(bc.center.x, bc.min.y, bc.center.z)), -90f);
            }
            // kit do barbeiro e frascos em cima da bancada
            float tb = 0.9f;
            float xb = w / 2 - 0.3f;
            Movel(sala, "frascos", new Vector3(xb, tb, 1.55f), -90f, 0.38f, false);
            Movel(sala, "maquina_cortar", new Vector3(xb, tb, 0.35f), -80f, 0.2f);
            Movel(sala, "tesoura_barbeiro", new Vector3(xb + 0.05f, tb, 0.55f), -60f, 0.14f);
            Movel(sala, "pente", new Vector3(xb, tb, 0.72f), -90f, 0.18f, false);
            Movel(sala, "navalha", new Vector3(xb + 0.06f, tb, 0.85f), -70f, 0.16f);
            Movel(sala, "borrifador", new Vector3(xb - 0.02f, tb, 1.05f), -90f, 0.21f);
            // lavatório no canto do fundo, poste de barbeiro na parede
            Movel(sala, "cadeira_lavar", new Vector3(w / 2 - 0.75f, 0, d / 2 - 0.85f), -90f, 1.05f);
            Movel(sala, "poste_barbeiro", new Vector3(w / 2 - 0.13f, 1.1f, 2.25f), -90f, 0.85f);
            // espera: longarina na parede esquerda, TV acima, filtro de barro e quadro de avisos perto da porta
            Movel(sala, "cadeiras_espera", new Vector3(-w / 2 + 0.35f, 0, -0.2f), 90f, 1.9f, false);
            Movel(sala, "tv_parede", new Vector3(-w / 2 + 0.05f, 1.45f, -0.2f), 90f, 1.0f, false);
            var eng = Movel(sala, "engradado_madeira", new Vector3(-w / 2 + 0.4f, 0, -d / 2 + 1.0f), 90f, 0.42f);
            Movel(sala, "filtro_barro", new Vector3(-w / 2 + 0.4f, Topo(sala, eng), -d / 2 + 1.0f), 90f, 0.5f);
            Movel(sala, "quadro_avisos", new Vector3(-w / 2 + 0.04f, 1.25f, -d / 2 + 2.1f), 90f, 0.8f, false);
            // canto do fundo: vassoura e pá encostadas
            Movel(sala, "vassoura", new Vector3(-w / 2 + 0.25f, 0, d / 2 - 0.25f), 45f, 1.4f);
            Movel(sala, "pa_lixo", new Vector3(-w / 2 + 0.6f, 0, d / 2 - 0.25f), 20f, 0.8f);
            Movel(sala, "relogio", new Vector3(1.9f, 2.25f, -d / 2 + 0.04f), 0f, 0.42f);
            Mural(sala, "grafite_05", new Vector3(-0.9f, 1.9f, d / 2 - 0.03f), 0f, 1.6f);
            Cartaz(sala, "poster_cortes", new Vector3(1.35f, 1.05f, d / 2 - 0.03f), 0f, 1.3f);
            Teto(sala, d, 0.8f);
            Vaso(sala, "vaso_arbusto", new Vector3(-w / 2 + 0.45f, 0, d / 2 - 1.1f), 0.95f);
            Ponto(sala, "balcao", c + new Vector3(0f, 0f, -1.0f), 0f);
            Ponto(sala, "vendedor", new Vector3(w / 2 - 1.3f, 0f, -0.4f), -30f);
            Ponto(sala, "letreiro", new Vector3(-w / 2 + 0.06f, 2.9f, 0.3f), 90f);
        }

        // ================================================================ modelos baixados (Interiores/Modelos)
        /// <summary>Correção de cada modelo para a frente ficar em +Z e em pé (como vieram do Sketchfab).</summary>
        static readonly Dictionary<string, Vector3> Correcao = new Dictionary<string, Vector3>
        {
            { "relogio", new Vector3(0, 180, 0) }, { "relogio_3", new Vector3(90, 0, 0) }, { "relogio_2", new Vector3(0, -90, 0) },
            { "espelho_pe", new Vector3(0, 90, 0) }, { "painel_perfurado", new Vector3(0, 90, 0) }, { "quadro_avisos", new Vector3(0, 90, 0) },
            { "balcao_barbeiro", new Vector3(0, 90, 0) }, { "balcao_barbeiro_espelho", new Vector3(0, 90, 0) }, { "arara_3", new Vector3(0, 90, 0) },
        };

        /// <summary>
        /// Um modelo das lojas: virado para "yaw", com a altura (ou o maior lado na horizontal) igual a
        /// "medida", apoiado em "pos" (y = altura da base). Devolve a instância (null se o modelo faltar).
        /// </summary>
        static GameObject Movel(GameObject sala, string nome, Vector3 pos, float yaw, float medida, bool porAltura = true)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/PipaVerse/Interiores/Modelos/{nome}/{nome}.gltf");
            if (p == null) { Debug.LogWarning($"Modelo da loja não encontrado: {nome}"); return null; }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p);
            g.name = nome;
            g.transform.SetParent(sala.transform, false);
            var cor = Correcao.TryGetValue(nome, out var e) ? Quaternion.Euler(e) : Quaternion.identity;
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0) * cor * g.transform.localRotation;
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return g;
            var b = Limites(rs);
            float atual = porAltura ? b.size.y : Mathf.Max(b.size.x, b.size.z);
            if (atual > 1e-5f) g.transform.localScale *= medida / atual;
            b = Limites(rs);
            var alvo = sala.transform.TransformPoint(pos);
            g.transform.position += alvo - new Vector3(b.center.x, b.min.y, b.center.z);
            foreach (var r in rs) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return g;
        }

        static Bounds Limites(Renderer[] rs)
        {
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Altura do topo de um modelo, em coordenadas da sala.</summary>
        static float Topo(GameObject sala, GameObject g)
        {
            if (g == null) return 0f;
            var rs = g.GetComponentsInChildren<Renderer>();
            return rs.Length == 0 ? 0f : Limites(rs).max.y - sala.transform.position.y;
        }

        /// <summary>Ventilador de teto (entre as vigas) e duas luminárias pendentes sobre o balcão.</summary>
        static void Teto(GameObject sala, float d, float zBalcao)
        {
            float h = Altura;
            var v = Movel(sala, "ventilador", new Vector3(0, 0, -d * 0.15f), 0f, 0.42f);
            if (v != null) v.transform.position += Vector3.up * (h - 0.42f);
            for (int i = -1; i <= 1; i += 2)
            {
                var l = Movel(sala, "lampada_2", new Vector3(i * 0.8f, 0, zBalcao), 0f, 0.5f);
                if (l != null) l.transform.position += Vector3.up * (h - 0.5f);
            }
        }

        /// <summary>Cartaz emoldurado (textura em Texturas/interiores), na parede.</summary>
        static void Cartaz(GameObject sala, string textura, Vector3 pos, float yaw, float altura)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PastaGerada}/{textura}.png");
            if (tex == null) return;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.35f);
            m = Salvar($"int_{textura}", m);
            float larg = altura * tex.width / tex.height;
            var g = new GameObject(textura);
            g.transform.SetParent(sala.transform, false);
            g.transform.localPosition = pos + Vector3.up * (altura / 2f);
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(g.transform, false);
            q.transform.localPosition = new Vector3(0, 0, -0.012f);
            q.transform.localScale = new Vector3(larg, altura, 1f);
            q.GetComponent<MeshRenderer>().sharedMaterial = m;
            Caixa(g, "moldura", new Vector3(0, 0, 0), new Vector3(larg + 0.06f, altura + 0.06f, 0.02f), mRodape, false);
        }

        // ================================================================ peças
        static void Balcao(GameObject sala, float zb, Color frente)
        {
            var corpo = Liso($"int_balcao_{ColorUtility.ToHtmlStringRGB(frente)}", frente, 0.35f);
            Caixa(sala, "balcao_corpo", new Vector3(0, 0.5f, zb), new Vector3(3.2f, 1.0f, 0.7f), corpo);
            Caixa(sala, "balcao_rodape", new Vector3(0, 0.06f, zb - 0.36f), new Vector3(3.2f, 0.12f, 0.02f), mRodape, false);
            Caixa(sala, "balcao_tampo", new Vector3(0, 1.02f, zb), new Vector3(3.3f, 0.05f, 0.8f), mMadeira, false);
            Caixa(sala, "caixa_registradora", new Vector3(1.1f, 1.16f, zb), new Vector3(0.4f, 0.24f, 0.35f), mEscuro, false);
        }

        static void Prateleiras(GameObject sala, float w, Color cor)
        {
            var m = Liso($"int_prateleira_{ColorUtility.ToHtmlStringRGB(cor)}", cor, 0.35f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                for (int n = 0; n < 3; n++)
                    Caixa(sala, $"prateleira_{(lado < 0 ? "e" : "d")}_{n}", new Vector3(lado * (w / 2 - 0.2f), 0.9f + n * 0.5f, 0.5f), new Vector3(0.4f, 0.04f, 3.2f), m);
                // mãos-francesas sob a prateleira de baixo
                for (int k = -1; k <= 1; k++)
                    Caixa(sala, $"mao_francesa_{lado}_{k}", new Vector3(lado * (w / 2 - 0.1f), 0.8f, 0.5f + k * 1.3f), new Vector3(0.2f, 0.18f, 0.04f), mMadeira, false);
            }
        }

        /// <summary>Toldo listrado inclinado, preso na parede por mãos-francesas, com babado de bandeirinhas.</summary>
        static void Toldo(GameObject sala, Vector3 pos, float largura, string textura, Color cor, float yaw = 0f)
        {
            var g = new GameObject("toldo");
            g.transform.SetParent(sala.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var listras = Listras(textura, new[] { cor, Branco }, (int)(largura * 3f), false);
            var lona = Caixa(g, "lona", new Vector3(0, 0, -0.32f), new Vector3(largura, 0.02f, 0.75f), listras, false);
            lona.transform.localRotation = Quaternion.Euler(-25f, 0, 0);
            Caixa(g, "babado", new Vector3(0, -0.2f, -0.66f), new Vector3(largura, 0.14f, 0.015f), listras, false);
            for (int i = -1; i <= 1; i += 2)
            {
                var m = Caixa(g, $"mao_francesa_{i}", new Vector3(i * (largura / 2 - 0.15f), -0.28f, -0.25f), new Vector3(0.04f, 0.04f, 0.6f), mMadeira, false);
                m.transform.localRotation = Quaternion.Euler(40f, 0, 0);
            }
        }

        static void Janela(GameObject sala, Vector3 pos, float yaw)
        {
            var g = new GameObject("janela");
            g.transform.SetParent(sala.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            Caixa(g, "ceu", new Vector3(0, 0, -0.004f), new Vector3(0.9f, 1.1f, 0.004f), mCeu, false); // rente à parede, do lado de dentro
            Caixa(g, "moldura_cima", new Vector3(0, 0.62f, -0.02f), new Vector3(1.1f, 0.14f, 0.06f), mPedraClara, false);
            Caixa(g, "moldura_baixo", new Vector3(0, -0.62f, -0.05f), new Vector3(1.15f, 0.1f, 0.12f), mPedraClara, false);
            Caixa(g, "moldura_e", new Vector3(-0.5f, 0, -0.02f), new Vector3(0.1f, 1.24f, 0.06f), mPedraClara, false);
            Caixa(g, "moldura_d", new Vector3(0.5f, 0, -0.02f), new Vector3(0.1f, 1.24f, 0.06f), mPedraClara, false);
            Caixa(g, "grade_h", new Vector3(0, 0, -0.012f), new Vector3(0.9f, 0.025f, 0.02f), mVerde, false);
            Caixa(g, "grade_v", new Vector3(0, 0, -0.012f), new Vector3(0.025f, 1.1f, 0.02f), mVerde, false);
            // venezianas abertas
            for (int i = -1; i <= 1; i += 2)
            {
                var v = Caixa(g, $"veneziana_{i}", new Vector3(i * 0.78f, 0, -0.12f), new Vector3(0.46f, 1.16f, 0.03f), mVerde, false);
                v.transform.localRotation = Quaternion.Euler(0, i * 25f, 0);
            }
        }

        /// <summary>Cordão de bandeirinhas (triângulos coloridos) em catenária entre dois pontos.</summary>
        static void Bandeirinhas(GameObject sala, Vector3 a, Vector3 b, int deslocaCor)
        {
            var g = new GameObject("bandeirinhas");
            g.transform.SetParent(sala.transform, false);
            var malha = MalhaBandeira();
            float comp = Vector3.Distance(a, b);
            int n = Mathf.Max(4, Mathf.RoundToInt(comp / 0.32f));
            Vector3 anterior = a;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                var p = Vector3.Lerp(a, b, t) - Vector3.up * (0.35f * 4f * t * (1f - t));
                if (i > 0)
                {
                    var fio = Caixa(g, $"fio_{i}", (p + anterior) / 2f, new Vector3(0.006f, 0.006f, Vector3.Distance(p, anterior)), mRodape, false);
                    fio.transform.localRotation = Quaternion.LookRotation(p - anterior);
                }
                if (i > 0 && i < n)
                {
                    var f = new GameObject($"bandeira_{i}", typeof(MeshFilter), typeof(MeshRenderer));
                    f.transform.SetParent(g.transform, false);
                    f.transform.localPosition = p;
                    f.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, (b - a).normalized)) * Quaternion.Euler(0, 0, 0);
                    f.GetComponent<MeshFilter>().sharedMesh = malha;
                    var mr = f.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = mBandeira[(i + deslocaCor) % mBandeira.Count];
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    f.isStatic = true;
                }
                anterior = p;
            }
        }

        /// <summary>Nomes em português das roupas Genies (id = roupa_{tipo}_{n}_{coleção}).</summary>
        static readonly Dictionary<string, string> NomesRoupas = new Dictionary<string, string>
        {
            { "roupa_dress_1_ad", "Vestido verde-água" }, { "roupa_dress_2_ad", "Vestido preto e branco" },
            { "roupa_pants_1_ad", "Calça cargo P&B" }, { "roupa_pants_2_ad", "Calça de couro" },
            { "roupa_shirt_1_ad", "Blusa listrada preta" }, { "roupa_shirt_2_ad", "Blusa gola alta" },
            { "roupa_shirt_3_ad", "Cropped coração" }, { "roupa_skirt_1_ad", "Saia de pregas" },
            { "roupa_hoodie_1_aw", "Moletom amarelo com colete" }, { "roupa_hoodie_2_aw", "Jaqueta azul-gelo" },
            { "roupa_hoodie_3_aw", "Corta-vento PXL" }, { "roupa_hoodie_4_aw", "Moletom azul e laranja" },
            { "roupa_hoodie_5_aw", "Moletom de florzinha" }, { "roupa_hoodie_6_aw", "Parca utilitária" },
            { "roupa_pants_1_aw", "Calça grafite neon" }, { "roupa_pants_2_aw", "Calça azul com meião" },
            { "roupa_dress_1_es", "Vestido tie-dye" }, { "roupa_dress_2_es", "Chemise amarela" },
            { "roupa_dress_3_es", "Vestido florido" }, { "roupa_hoodie_1_es", "Suéter listrado" },
            { "roupa_shirt_1_es", "Cropped arco-íris" }, { "roupa_shirt_2_es", "Suéter gola V" },
            { "roupa_shorts_1_es", "Short arco-íris" }, { "roupa_skirt_1_es", "Saia jeans" },
        };

        /// <summary>
        /// Registra as roupas Genies (FBX dos packs em Assets/Genies) no Jogo, com a
        /// versão de cabide de Interiores/Modelos para a arara e a prévia do painel.
        /// </summary>
        public static void RegistrarRoupasGenies(Jogo jogo)
        {
            var siglas = new Dictionary<string, string> { { "afterDark", "ad" }, { "alpineWinter", "aw" }, { "endlessSummer", "es" } };
            var lista = new List<Demo.RoupaGeniesDef>();
            foreach (var guid in AssetDatabase.FindAssets("_model t:Model", new[] { "Assets/Genies" }))
            {
                var caminho = AssetDatabase.GUIDToAssetPath(guid);
                var m = System.Text.RegularExpressions.Regex.Match(System.IO.Path.GetFileNameWithoutExtension(caminho), @"^(\w+)-0*(\d+)-(\w+)_model$");
                if (!m.Success || !siglas.TryGetValue(m.Groups[3].Value, out var sigla)) continue;
                string tipo = m.Groups[1].Value, id = $"roupa_{tipo}_{m.Groups[2].Value}_{sigla}";
                var vitrine = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/PipaVerse/Interiores/Modelos/{id}/{id}.gltf");
                var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(caminho);
                if (modelo == null) continue;
                lista.Add(new Demo.RoupaGeniesDef
                {
                    id = id,
                    nome = NomesRoupas.TryGetValue(id, out var n) ? n : id,
                    parte = tipo == "dress" ? "inteira" : tipo == "pants" || tipo == "shorts" || tipo == "skirt" ? "baixo" : "cima",
                    modelo = modelo,
                    vitrine = vitrine != null ? vitrine : modelo,
                });
            }
            // de cima primeiro, depois de baixo e vestidos
            lista.Sort((a, b) => a.parte == b.parte ? string.CompareOrdinal(a.nome, b.nome) : string.CompareOrdinal(a.parte == "cima" ? "0" : a.parte == "baixo" ? "1" : "2", b.parte == "cima" ? "0" : b.parte == "baixo" ? "1" : "2"));
            jogo.roupasGenies = lista.ToArray();
            EditorUtility.SetDirty(jogo);
            Debug.Log($"Roupas Genies registradas: {lista.Count}");
        }

        /// <summary>Escala das roupas Genies (modeladas para o avatar Genies, menor que um adulto).</summary>
        const float EscalaRoupa = 1.35f;

        static void Arara(GameObject sala, Vector3 pos, string[] roupas)
        {
            var g = new GameObject("arara");
            g.transform.SetParent(sala.transform, false);
            g.transform.localPosition = pos;
            Caixa(g, "barra", new Vector3(0, 1.55f, 0), new Vector3(1.6f, 0.03f, 0.03f), mBarra, false);
            for (int i = -1; i <= 1; i += 2)
            {
                Caixa(g, $"pe_{i}", new Vector3(i * 0.8f, 0.78f, 0), new Vector3(0.03f, 1.56f, 0.03f), mBarra);
                Caixa(g, $"base_{i}", new Vector3(i * 0.8f, 0.02f, 0), new Vector3(0.05f, 0.04f, 0.5f), mBarra, false);
            }
            // expositor de frente: um braço curto por peça, apontando para a entrada;
            // o gancho do cabide passa pelo braço e a peça fica de frente para quem entra
            float passo = 1.6f / roupas.Length;
            for (int i = 0; i < roupas.Length; i++)
            {
                float x = -0.8f + passo * (i + 0.5f);
                Caixa(g, $"braco_{i}", new Vector3(x, 1.55f, -0.15f), new Vector3(0.018f, 0.018f, 0.3f), mBarra, false);
                Roupa(sala, roupas[i], pos + new Vector3(x, 1.55f, -0.22f), 180f);
            }
        }

        /// <summary>Pendura uma roupa pelo gancho do cabide: o topo do gancho fica em <paramref name="gancho"/>.</summary>
        static GameObject Roupa(GameObject sala, string nome, Vector3 gancho, float yaw)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/PipaVerse/Interiores/Modelos/{nome}/{nome}.gltf");
            if (p == null) { Debug.LogWarning($"Roupa da loja não encontrada: {nome}"); return null; }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(p);
            g.name = nome;
            g.transform.SetParent(sala.transform, false);
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0) * g.transform.localRotation;
            g.transform.localScale *= EscalaRoupa;
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return g;
            var b = Limites(rs);
            var alvo = sala.transform.TransformPoint(gancho + new Vector3(0, 0.03f, 0));
            g.transform.position += alvo - new Vector3(b.center.x, b.max.y, b.center.z);
            foreach (var r in rs) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return g;
        }

        /// <summary>
        /// Cabine de provador no canto do fundo à direita: lateral de madeira clara, testeira,
        /// trilho cromado, espelho no fundo e cortina franzida que abre e fecha (Demo.Cortina).
        /// O ponto "cena" fica lá dentro, virado para a loja.
        /// </summary>
        static void Provador(GameObject sala, float w, float d)
        {
            const float larg = 1.3f, fundo = 1.25f, alt = 2.15f;
            float x0 = w / 2 - larg, z0 = d / 2 - fundo;
            var g = new GameObject("provador");
            g.transform.SetParent(sala.transform, false);
            // painéis brancos como as paredes (madeira escura destoava da loja branca)
            var mdf = Liso("int_provador_mdf", Hex("F4F2EE"), 0.35f);
            Caixa(g, "lateral", new Vector3(x0 + 0.02f, alt / 2, z0 + fundo / 2), new Vector3(0.04f, alt, fundo), mdf);
            Caixa(g, "testeira", new Vector3(x0 + larg / 2, alt + 0.07f, z0), new Vector3(larg + 0.04f, 0.14f, 0.04f), mdf, false);
            Caixa(g, "trilho", new Vector3(x0 + larg / 2, alt - 0.02f, z0 + 0.04f), new Vector3(larg, 0.022f, 0.022f), mCromado, false);
            Caixa(g, "moldura_espelho", new Vector3(x0 + larg / 2, 1.2f, d / 2 - 0.012f), new Vector3(0.64f, 1.54f, 0.02f), mCromado, false);
            Caixa(g, "espelho", new Vector3(x0 + larg / 2, 1.2f, d / 2 - 0.026f), new Vector3(0.56f, 1.46f, 0.01f), mEspelho, false);
            var c = new GameObject("cortina", typeof(MeshFilter), typeof(MeshRenderer));
            c.transform.SetParent(g.transform, false);
            // pivô na ponta da parede: a malha se estende para −X e recolhe junto à parede
            c.transform.localPosition = new Vector3(w / 2 - 0.01f, alt - 0.05f, z0 + 0.04f);
            c.GetComponent<MeshFilter>().sharedMesh = MalhaCortina(larg - 0.03f, alt - 0.1f);
            var mr = c.GetComponent<MeshRenderer>();
            mr.sharedMaterial = Liso("int_cortina_provador", Hex("2E4A5C"), 0.22f);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var cortina = c.AddComponent<Demo.Cortina>();
            c.transform.localScale = new Vector3(cortina.aberta, 1f, 1f); // começa aberta
            Ponto(sala, "cena", new Vector3(x0 + larg * 0.42f, 0f, z0 + fundo * 0.52f), 180f);
        }

        /// <summary>Cortina franzida (dois lados): de x=0 até x=−largura, do trilho (y=0) para baixo.</summary>
        static Mesh MalhaCortina(float largura, float altura)
        {
            const string caminho = PastaMat + "/cortina_provador.asset";
            var velho = AssetDatabase.LoadAssetAtPath<Mesh>(caminho);
            if (velho != null) AssetDatabase.DeleteAsset(caminho);
            const int nx = 64, ny = 10;
            const float dobras = 11f, fundoDobra = 0.035f;
            var vs = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            for (int lado = 0; lado < 2; lado++)
            {
                int b = vs.Count;
                for (int j = 0; j <= ny; j++)
                    for (int i = 0; i <= nx; i++)
                    {
                        float u = i / (float)nx, v = j / (float)ny;
                        // dobras um pouco mais fundas em cima (onde o tecido é franzido no trilho)
                        float z = Mathf.Sin(u * Mathf.PI * 2f * dobras) * fundoDobra * (1f - 0.35f * v);
                        vs.Add(new Vector3(-u * largura, -v * altura, z));
                        uv.Add(new Vector2(u, 1f - v));
                    }
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < nx; i++)
                    {
                        int a = b + j * (nx + 1) + i, c = a + 1, e = a + nx + 1, f = e + 1;
                        if (lado == 0) tri.AddRange(new[] { a, e, c, c, e, f });
                        else tri.AddRange(new[] { a, c, e, c, f, e });
                    }
            }
            var m = new Mesh { name = "cortina_provador" };
            m.SetVertices(vs);
            m.SetUVs(0, uv);
            m.SetTriangles(tri, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, caminho);
            return m;
        }

        static void Mural(GameObject sala, string grafite, Vector3 pos, float yaw, float altura)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PastaTex}/grafites/{grafite}.png");
            if (tex == null) return;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.4f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Smoothness", 0.15f);
            m = Salvar($"int_mural_{grafite}", m);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "mural";
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(sala.transform, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            q.transform.localScale = new Vector3(altura * tex.width / tex.height, altura, 1f);
            q.GetComponent<MeshRenderer>().sharedMaterial = m;
            q.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            q.isStatic = true;
        }

        static void Vaso(GameObject sala, string nome, Vector3 pos, float altura)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/PipaVerse/Cenario/vasos/{nome}.prefab");
            if (p == null) return;
            Modelo(sala, p, pos, Random.Range(0f, 360f), altura);
        }

        /// <summary>Instância de um modelo com a altura dada, apoiada no chão da sala.</summary>
        static void Modelo(GameObject sala, GameObject prefab, Vector3 pos, float yaw, float altura)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            g.transform.SetParent(sala.transform, false);
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0) * g.transform.localRotation;
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            if (b.size.y > 1e-4f) g.transform.localScale *= altura / b.size.y;
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var alvo = sala.transform.TransformPoint(pos);
            g.transform.position += alvo - new Vector3(b.center.x, b.min.y, b.center.z);
            foreach (var r in rs) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.isStatic = true;
        }

        static GameObject Caixa(GameObject pai, string nome, Vector3 pos, Vector3 tam, Material mat, bool colide = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = nome;
            g.transform.SetParent(pai.transform, false);
            g.transform.localPosition = pos;
            g.transform.localScale = tam;
            if (mat != null) g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            else Object.DestroyImmediate(g.GetComponent<MeshRenderer>());
            if (!colide) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.isStatic = true;
            return g;
        }

        static GameObject Cilindro(GameObject pai, string nome, Vector3 pos, Vector3 tam, Material mat, bool colide = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = nome;
            g.transform.SetParent(pai.transform, false);
            g.transform.localPosition = pos;
            g.transform.localScale = tam;
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!colide) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.isStatic = true;
            return g;
        }

        static void Ponto(GameObject pai, string nome, Vector3 pos, float yaw)
        {
            var existente = pai.transform.Find(nome);
            var g = existente != null ? existente.gameObject : new GameObject(nome);
            g.transform.SetParent(pai.transform, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        // ================================================================ malhas e texturas geradas
        static Mesh MalhaBandeira()
        {
            const string caminho = PastaMat + "/bandeirinha.asset";
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(caminho);
            if (m != null) return m;
            m = new Mesh { name = "bandeirinha" };
            // triângulo com a ponta para baixo, duas faces
            var v = new[] { new Vector3(-0.11f, 0, 0), new Vector3(0.11f, 0, 0), new Vector3(0, -0.24f, 0) };
            m.vertices = new[] { v[0], v[1], v[2], v[0], v[1], v[2] };
            m.triangles = new[] { 0, 1, 2, 3, 5, 4 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, caminho);
            return m;
        }

        /// <summary>Textura listrada (toldo, poste de barbeiro) salva como PNG, em material Lit.</summary>
        static Material Listras(string nome, Color[] cores, int repeticoes, bool diagonal)
        {
            var caminho = $"{PastaGerada}/{nome}.png";
            const int W = 256, H = 256;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + (diagonal ? y : 0)) / (float)W * cores.Length;
                    px[y * W + x] = cores[Mathf.FloorToInt(u) % cores.Length];
                }
            t.SetPixels32(px);
            t.Apply();
            File.WriteAllBytes(caminho, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(caminho);
            if (AssetImporter.GetAtPath(caminho) is TextureImporter imp)
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.anisoLevel = 8;
                imp.mipmapEnabled = true;
                imp.SaveAndReimport();
            }
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(caminho));
            m.SetTextureScale("_BaseMap", new Vector2(Mathf.Max(1, repeticoes), 1));
            m.SetFloat("_Smoothness", 0.2f);
            return Salvar($"int_{nome}", m);
        }

        // ================================================================ materiais (salvos como asset)
        static Material Salvar(string nome, Material m)
        {
            var path = $"{PastaMat}/{nome}.mat";
            var velho = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (velho != null) { velho.shader = m.shader; velho.CopyPropertiesFromMaterial(m); velho.shaderKeywords = m.shaderKeywords; velho.enableInstancing = true; EditorUtility.SetDirty(velho); return velho; }
            m.enableInstancing = true;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Texture2D Tex(string nome)
        {
            foreach (var ext in new[] { "jpg", "png" })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PastaTex}/{nome}.{ext}");
                if (t != null) return t;
            }
            return null;
        }

        /// <summary>Material triplanar (mesmo shader da cidade), em metros de mundo.</summary>
        static Material Triplanar(string nome, string conjunto, Color cor, float metros, float normal, float rugosidade = 0.85f)
        {
            foreach (var suf in new[] { "_normal", "_rugosidade" })
                foreach (var ext in new[] { "jpg", "png" })
                    if (AssetImporter.GetAtPath($"{PastaTex}/{conjunto}{suf}.{ext}") is TextureImporter imp)
                    {
                        bool mudou = false;
                        if (suf == "_normal" && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; mudou = true; }
                        if (suf == "_rugosidade" && imp.sRGBTexture) { imp.sRGBTexture = false; mudou = true; }
                        if (imp.anisoLevel < 8) { imp.anisoLevel = 8; mudou = true; }
                        if (mudou) imp.SaveAndReimport();
                    }
            var m = new Material(Shader.Find("PipaVerse/Triplanar"));
            m.SetColor("_Cor", cor);
            m.SetTexture("_MapaCor", Tex($"{conjunto}_cor"));
            m.SetTexture("_MapaNormal", Tex($"{conjunto}_normal"));
            m.SetTexture("_MapaRugosidade", Tex($"{conjunto}_rugosidade"));
            m.SetFloat("_Metros", metros);
            m.SetFloat("_Rugosidade", rugosidade);
            m.SetFloat("_EscalaNormal", normal);
            m.SetFloat("_TrocaPiso", 0f);
            m.SetVector("_DeslocaPiso", Vector4.zero);
            return Salvar(nome, m);
        }

        static Material Liso(string nome, Color cor, float liso, float metal = 0f, bool doisLados = false)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", cor);
            m.SetFloat("_Smoothness", liso);
            m.SetFloat("_Metallic", metal);
            if (doisLados) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
            return Salvar(nome, m);
        }

        static Material Emissivo(string nome, Color cor, float forca)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", cor);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", cor * forca);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return Salvar(nome, m);
        }

        static Color Hex(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : Color.magenta;
    }
}
