# -*- coding: utf-8 -*-
# T14 (26/11/2026) — a chuva sai do jogo. Lista de trocas do aplicar.py: (arquivo relativo à raiz do projeto Unity, texto antigo,
# texto novo). Cada texto antigo tem de aparecer EXATAMENTE 1 vez no arquivo (na ordem da lista, depois das trocas anteriores).
# Eduardo: "Também pode tirar a chuva, não vamos mais ter chuva." Lei: o que sai é APAGADO, não desligado.
P = "Assets/PipaVerse/"
S = P + "Scripts/"
TROCAS = []
NOVOS = {}
RENOMEAR = []   # (arquivo, regex, novo, quantas vezes tem de casar) — os blocos somam aqui


def T(rel, velho, novo): TROCAS.append((rel, velho, novo))


# =================================================================== arquivos apagados (cada um com o seu .meta)
APAGAR = [
    S + "GTA4/Chuva/AbrigosChuva.cs", S + "GTA4/Chuva/ChuvaAnimais.cs", S + "GTA4/Chuva/ChuvaNoNpc.cs",
    S + "GTA4/Chuva/ChuvaPedestres.cs", S + "GTA4/Chuva/ChuvaPopulacao.cs", S + "GTA4/Chuva/ChuvaTransito.cs",
    S + "GTA4/Mundo/ChuvaClima.cs", S + "GTA4/Mundo/ChuvaGotas.cs", S + "GTA4/Mundo/ChuvaChao.cs", S + "GTA4/Mundo/ChuvaPocas.cs",
    S + "GTA4/Mundo/ConfigChuva.cs", S + "GTA4/Mundo/RelampagoClima.cs", S + "GTA4/Mundo/Editor/ClimaMenu.cs",
    S + "JogoPipaChuva.cs",
    P + "Resources/Clima/ConfigChuva.asset", P + "Resources/Clima/marquises_chuva.json",
    P + "Resources/Clima/PocaChuva.mat", P + "Resources/Clima/RespingoChuva.mat", P + "Resources/Clima/respingo_chuva.png",
    P + "Resources/Chuva/GuardaChuva.prefab", P + "Resources/Chuva/objeto_andar_guarda_chuva.json",
    P + "Resources/Chuva/objeto_parado_guarda_chuva.json",
    P + "Resources/Icones/clima_chuva.png", P + "Resources/Icones/clima_tempestade.png",
    P + "Resources/pose_chuva_andar_guarda_chuva.json", P + "Resources/pose_chuva_gola.json",
    P + "Resources/pose_chuva_parado_guarda_chuva.json",
    P + "Shaders/PocaChuva.shader",
    P + "FonteGlb/Chuva/GuardaChuva.glb",
    P + "Otimizado/GuardaChuva/GC_metal_compr.mat", P + "Otimizado/GuardaChuva/GC_nailon_compr.mat",
    P + "Otimizado/GuardaChuva/GC_plastico_compr.mat", P + "Otimizado/GuardaChuva/GuardaChuva_002_0.asset",
    P + "Otimizado/GuardaChuva/GuardaChuva_002_1.asset", P + "Otimizado/GuardaChuva/GuardaChuva_002_2.asset",
]
# pastas que ficam vazias (sai o .meta e a pasta)
PASTAS = [S + "GTA4/Chuva", P + "Resources/Chuva", P + "FonteGlb/Chuva", P + "Otimizado/GuardaChuva"]
# FICAM (não são chuva): Resources/Clima/GotaChuva.mat + Shaders/GotaChuva.shader + Resources/Clima/gota_chuva.png (água do
# chafariz da ReeloCity, 7 usos na cena), Resources/Icones/clima_nublado.png, ClimaHorario, ZonaClima, VariacaoClima.


# =================================================================== ClimaHorario.cs — sai a parte de chuva (fica céu/névoa/pós)
CH = S + "GTA4/Mundo/ClimaHorario.cs"
T(CH, """    // 18/10/2026 (chuva, etapa 1): modo contínuo — o ChuvaClima manda "quanto nublado" e "quanta chuva" a cada quadro;
    // céu nublado por shader próprio (PipaVerse/CeuNublado) sobre a mesma foto; dentro de loja o clima não escurece nada.
    public enum TipoClima { Ensolarado, Nublado, Chuva, Neblina, Tempestade }""",
"""    // Céu nublado por shader próprio (PipaVerse/CeuNublado) sobre a mesma foto; dentro de loja o clima não escurece nada.
    // 26/11/2026 (T14, Eduardo: "não vamos mais ter chuva"): saíram a chuva e a tempestade (ChuvaClima, modo contínuo, clarão do
    // relâmpago, perfis Chuva/Tempestade). Neblina mantém o número 3 (valor gravado).
    public enum TipoClima { Ensolarado = 0, Nublado = 1, Neblina = 3 }""")
T(CH, """    // MUN-01 — Ciclo de tempo: clima × horário. Origem: GTA IV pc\\data\\timecyc.dat (9 climas × 11 chaves:
    // 0h, 5h, 6h, 7h, 9h, 12h, 18h, 19h, 20h, 21h, 22h). Aqui: ensolarado, nublado, chuva, neblina e tempestade.""",
"""    // MUN-01 — Ciclo de tempo: clima × horário. Origem: GTA IV pc\\data\\timecyc.dat (9 climas × 11 chaves:
    // 0h, 5h, 6h, 7h, 9h, 12h, 18h, 19h, 20h, 21h, 22h). Aqui: ensolarado, nublado e neblina.""")
T(CH, """        // ---- 18/10/2026 (chuva etapa 1). Todos neutros em 0, para chaves antigas continuarem iguais.""",
"""        // ---- 18/10/2026 (céu coberto). Todos neutros em 0, para chaves antigas continuarem iguais.""")
T(CH, """        /// <summary>Preenche os ajustes de céu coberto (chuva etapa 1).</summary>""",
"""        /// <summary>Preenche os ajustes de céu coberto.</summary>""")
T(CH, """        public TipoClima tipo;
        [Tooltip("Intensidade de chuva 0–1 (outros sistemas leem ClimaHorario.Chuva: pegadas molhadas, sons, aderência).")]
        [Range(0, 1)] public float chuva;
""", """        public TipoClima tipo;
""")
T(CH, """        [Header("Troca automática antiga (desligada: quem sorteia a chuva agora é o ChuvaClima)")]
        public bool trocaAutomatica = false;
        [Tooltip("De quantas em quantas horas DO JOGO sorteia o clima (1 h do jogo = 2,5 min reais).")]
        public float horasEntreTrocas = 3f;
        [Tooltip("Pesos do sorteio: ensolarado, nublado, chuva, neblina.")]
        public float[] pesosSorteio = { 0.55f, 0.25f, 0.12f, 0.08f };
        [Header("Chuva (18/10/2026)")]
        [Tooltip("Liga o sorteio da chuva (ChuvaClima) junto com o clima.")]
        public bool sorteioChuva = true;
        [Tooltip("Tempo para o clima sair/voltar ao entrar/sair de uma loja (s).")]""",
"""        [Header("Troca automática antiga (desligada)")]
        public bool trocaAutomatica = false;
        [Tooltip("De quantas em quantas horas DO JOGO sorteia o clima (1 h do jogo = 2,5 min reais).")]
        public float horasEntreTrocas = 3f;
        [Tooltip("Pesos do sorteio: ensolarado, nublado, neblina.")]
        public float[] pesosSorteio = { 0.62f, 0.28f, 0.1f };
        static readonly TipoClima[] SORTEIO = { TipoClima.Ensolarado, TipoClima.Nublado, TipoClima.Neblina };
        [Tooltip("Tempo para o clima sair/voltar ao entrar/sair de uma loja (s).")]""")
T(CH, """        /// <summary>Clima atual (destino da transição; no modo contínuo, o que mais pesa agora).</summary>
        public static TipoClima Atual { get; private set; }
        /// <summary>Chuva 0–1 já misturada pela transição. ESTADO ÚNICO que os outros sistemas leem.</summary>
        public static float Chuva { get; private set; }
        /// <summary>Céu coberto 0–1 (nuvens) já misturado.</summary>
        public static float Nublado { get; private set; }
        /// <summary>Clarão do relâmpago 0–1 (RelampagoClima escreve; aqui vira exposição, céu e ambiente — sem brigar com a base).</summary>
        public static float Clarao;

        PerfilClima de, para; float tMistura = 1f; float proximaTrocaHora = -1f;
        // modo contínuo (ChuvaClima)
        bool continuo; float alvoNublado, alvoChuva;
""", """        /// <summary>Clima atual (destino da transição).</summary>
        public static TipoClima Atual { get; private set; }
        /// <summary>Céu coberto 0–1 (nuvens) já misturado.</summary>
        public static float Nublado { get; private set; }

        PerfilClima de, para; float tMistura = 1f; float proximaTrocaHora = -1f;
""")
T(CH, """            Chuva = 0f; Nublado = 0f; Clarao = 0f;
        }""", """            Nublado = 0f;
        }""")
T(CH, """            if (perfis.Count == 0) perfis = PadraoGta4();
            else if (Perfil(TipoClima.Tempestade) == null) perfis.Add(PadraoGta4().Find(p => p.tipo == TipoClima.Tempestade));
""", """            if (perfis.Count == 0) perfis = PadraoGta4();
""")
T(CH, """            Definir(climaInicial, 0f);
            if (sorteioChuva && GetComponent<ChuvaClima>() == null) gameObject.AddComponent<ChuvaClima>();
        }

        /// <summary>Muda o clima (transição em segundos; 0 = na hora). Sai do modo contínuo do ChuvaClima.</summary>
        public static void Definir(TipoClima tipo, float segundos = -1f)
        {
            var c = Instancia; if (c == null) return;
            var p = c.Perfil(tipo); if (p == null) return;
            c.continuo = false;
            c.de""", """            Definir(climaInicial, 0f);
        }

        /// <summary>Muda o clima (transição em segundos; 0 = na hora).</summary>
        public static void Definir(TipoClima tipo, float segundos = -1f)
        {
            var c = Instancia; if (c == null) return;
            var p = c.Perfil(tipo); if (p == null) return;
            c.de""")
T(CH, """        /// <summary>Modo contínuo (ChuvaClima): céu coberto 0–1 e chuva 0–1, chamados a cada quadro (a suavidade é de quem chama).</summary>
        public static void DefinirContinuo(float nublado, float chuva)
        {
            var c = Instancia; if (c == null) return;
            if (c.para == null) c.para = c.Perfil(TipoClima.Ensolarado);
            c.continuo = true; c.alvoNublado = Mathf.Clamp01(nublado); c.alvoChuva = Mathf.Clamp01(chuva);
        }

""", "")
T(CH, """            congelado.chaves[0].hora = 0f;
            congelado.chuva = Mathf.Lerp(de.chuva, para.chuva, tMistura);
""", """            congelado.chaves[0].hora = 0f;
""")
T(CH, """        /// <summary>Chave do clima contínuo: limpo → nublado pelo céu coberto; nublado → garoa → chuva → tempestade pela chuva.</summary>
        ChaveClima AmostrarContinuo(float h, float n, float c)
        {
            var limpo = Perfil(TipoClima.Ensolarado); var nub = Perfil(TipoClima.Nublado);
            var chu = Perfil(TipoClima.Chuva); var tem = Perfil(TipoClima.Tempestade);
            var k = limpo != null ? limpo.Amostrar(h) : Neutra(h);
            if (nub != null) k = ChaveClima.Misturar(k, nub.Amostrar(h), Mathf.SmoothStep(0f, 1f, n));
            if (c > 0f && nub != null && chu != null && tem != null)
            {
                float meio = Mathf.Clamp(chu.chuva, 0.05f, 0.95f);      // intensidade que o perfil "Chuva" representa
                ChaveClima r = c <= meio
                    ? ChaveClima.Misturar(nub.Amostrar(h), chu.Amostrar(h), Mathf.Lerp(0.45f, 1f, c / meio))   // garoa já fecha bem o céu
                    : ChaveClima.Misturar(chu.Amostrar(h), tem.Amostrar(h), (c - meio) / (1f - meio));
                k = ChaveClima.Misturar(k, r, Mathf.Clamp01(c / 0.08f));
            }
            return k;
        }

""", "")
T(CH, """            ChaveClima k;
            if (continuo)
            {
                k = AmostrarContinuo(h, alvoNublado, alvoChuva);
                Chuva = alvoChuva; Nublado = Mathf.Max(alvoNublado, alvoChuva > 0f ? 1f : 0f);
                Atual = alvoChuva >= (ChuvaClima.Config != null ? ChuvaClima.Config.limiarTempestade : 0.8f) ? TipoClima.Tempestade
                      : alvoChuva > 0.01f ? TipoClima.Chuva : alvoNublado > 0.5f ? TipoClima.Nublado : TipoClima.Ensolarado;
            }
            else
            {
                if (trocaAutomatica) SortearSePreciso(h);
                if (tMistura < 1f) tMistura = Mathf.Min(1f, tMistura + Time.deltaTime / Mathf.Max(0.01f, duracaoMistura));
                k = de != null && tMistura < 1f ? ChaveClima.Misturar(de.Amostrar(h), para.Amostrar(h), Mathf.SmoothStep(0, 1, tMistura)) : para.Amostrar(h);
                Chuva = de != null && tMistura < 1f ? Mathf.Lerp(de.chuva, para.chuva, tMistura) : para.chuva;
                Nublado = k.ceuNublado;
            }
""", """            if (trocaAutomatica) SortearSePreciso(h);
            if (tMistura < 1f) tMistura = Mathf.Min(1f, tMistura + Time.deltaTime / Mathf.Max(0.01f, duracaoMistura));
            ChaveClima k = de != null && tMistura < 1f ? ChaveClima.Misturar(de.Amostrar(h), para.Amostrar(h), Mathf.SmoothStep(0, 1, tMistura)) : para.Amostrar(h);
            Nublado = k.ceuNublado;
""")
T(CH, """            // Sol, sombra, céu e névoa continuam: nas lojas com vitrine para a rua, lá fora segue nublado/chovendo.""",
"""            // Sol, sombra, céu e névoa continuam: nas lojas com vitrine para a rua, lá fora segue nublado.""")
T(CH, """            bool naLoja = jogo != null && jogo.DentroDeLoja;
            pesoInterior = Mathf.MoveTowards(pesoInterior, dentro ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, misturaInterior));
            pesoLoja = Mathf.MoveTowards(pesoLoja, naLoja ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, misturaInterior));
""", """            pesoInterior = Mathf.MoveTowards(pesoInterior, dentro ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, misturaInterior));
""")
T(CH, """            // relâmpago: clarão por cima (dentro da loja chega fraco, pela vitrine)
            if (Clarao > 0.001f)
            {
                float cl = Clarao * Mathf.Lerp(1f, 0.45f, pesoLoja);
                k.deltaExposicao += cl * 1.3f; k.multCeu *= 1f + cl * 3f; k.multAmbiente *= 1f + cl * 1.2f;
            }

""", "")
T(CH, """        Jogo jogo; float pesoInterior, pesoLoja;""", """        Jogo jogo; float pesoInterior;""")
T(CH, """            float soma = 0f; foreach (var w in pesosSorteio) soma += w;
            float r = UnityEngine.Random.value * soma; int i = 0;
            for (; i < pesosSorteio.Length - 1; i++) { r -= pesosSorteio[i]; if (r <= 0f) break; }
            Definir((TipoClima)Mathf.Clamp(i, 0, 3));""",
"""            int n = Mathf.Min(pesosSorteio.Length, SORTEIO.Length); if (n == 0) return;
            float soma = 0f; for (int j = 0; j < n; j++) soma += pesosSorteio[j];
            float r = UnityEngine.Random.value * soma; int i = 0;
            for (; i < n - 1; i++) { r -= pesosSorteio[i]; if (r <= 0f) break; }
            Definir(SORTEIO[i]);""")
T(CH, """            // CHUVA = RAIN 7h: luz 255 255 255, névoa começando a 40,5 m, exposição 0.11. Representa chuva 0,55 (média):
            // abaixo disso é garoa (mistura com o nublado), acima vai para a tempestade.
            var chuvaTinta = new Color(0.66f, 0.7f, 0.75f);
            l.Add(Criar(TipoClima.Chuva, 0.55f, Uniforme(195, 202, 214, 0.75f, 0.22f, 0.72f, 30f, 0.42f, chuvaTinta, 0.6f, -0.35f, 0.11f,
                sombra: 0.85f, sat: -32f, temp: -10f, dessat: 0.68f, pesado: 0.35f, reflexo: 0.65f)));
""", "")
T(CH, """            l.Add(Criar(TipoClima.Neblina, 0f, Uniforme(""", """            l.Add(Criar(TipoClima.Neblina, Uniforme(""")
T(CH, """            // TEMPESTADE = LIGHTNING (sem os raios ainda — etapa 2): céu quase noite, névoa curta, sem sombra.
            var tempTinta = new Color(0.48f, 0.52f, 0.58f);
            l.Add(Criar(TipoClima.Tempestade, 1f, Uniforme(170, 180, 198, 0.8f, 0.1f, 0.52f, 16f, 0.28f, tempTinta, 0.38f, -0.6f, 0.2f,
                sombra: 0.97f, sat: -42f, temp: -14f, dessat: 0.8f, pesado: 1f, reflexo: 0.75f)));
""", "")
T(CH, """            l.Add(Criar(TipoClima.Ensolarado, 0f, new[]""", """            l.Add(Criar(TipoClima.Ensolarado, new[]""")
T(CH, """            l.Add(Criar(TipoClima.Nublado, 0f, Uniforme(""", """            l.Add(Criar(TipoClima.Nublado, Uniforme(""")
T(CH, """        static PerfilClima Criar(TipoClima t, float chuva, ChaveClima[] chaves)
        {
            var p = ScriptableObject.CreateInstance<PerfilClima>();
            p.name = "Clima_" + t; p.tipo = t; p.chuva = chuva; p.chaves = chaves;""",
"""        static PerfilClima Criar(TipoClima t, ChaveClima[] chaves)
        {
            var p = ScriptableObject.CreateInstance<PerfilClima>();
            p.name = "Clima_" + t; p.tipo = t; p.chaves = chaves;""")


# =================================================================== JogoClima.cs — sai BloqueiaChuva e VentoAqui (só a chuva usava);
# fica DentroDeSalaFechada (ClimaHorario e JogoPrologo usam).
JC = S + "JogoClima.cs"
T(JC, """using PipaVerse.Demo;
using PipaVerse.Historia;

namespace PipaVerse
{
    /// <summary>
    /// Chuva, etapa 1 (18/10/2026): o Eduardo pediu que nunca chova durante missão ou cutscene. Aqui o Jogo diz ao
    /// ChuvaClima quando está em uma: missão da campanha (MotorHistoria), Prólogo, menu/criação/cutscene 1 (tela fora do jogo)
    /// e as fases da missão introdutória da demo (Digo).
    /// </summary>
    public partial class Jogo
    {
        /// <summary>true = não pode chover agora (missão, cena ou fora do jogo).</summary>
        public bool BloqueiaChuva =>
            MotorHistoria.EmMissao
            || emPrologo
            || tela == TelaDemo.Menu || tela == TelaDemo.Criacao
            || (missao != null && missao.fase != Missao.Fase.Inativa && missao.fase != Missao.Fase.Livre);

        /// <summary>Dentro de uma sala fechada (fora do mapa, sem vista da rua). As lojas "no mapa" (vitrine para a rua) não contam:
        /// lá a luz é a mesma de fora e a chuva aparece pelo vidro.</summary>
        public bool DentroDeSalaFechada => DentroDeLoja && !salaNoMapa;

        /// <summary>Chuva etapa 2: vento do jogo (o mesmo da pipa) num ponto — inclina as gotas.</summary>
        public UnityEngine.Vector3 VentoAqui(UnityEngine.Vector3 p) => vento.Amostra(p);
    }
}""", """namespace PipaVerse
{
    /// <summary>
    /// Clima do Jogo (ClimaHorario). 26/11/2026 (T14): a chuva saiu do jogo — saíram BloqueiaChuva e VentoAqui (só a chuva usava).
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Dentro de uma sala fechada (fora do mapa, sem vista da rua). As lojas "no mapa" (vitrine para a rua) não contam:
        /// lá a luz é a mesma de fora.</summary>
        public bool DentroDeSalaFechada => DentroDeLoja && !salaNoMapa;
    }
}""")

# =================================================================== Jogo.cs — sai a chamada da pipa na chuva (JogoPipaChuva apagado)
JG = S + "Jogo.cs"
T(JG, """        static readonly Unity.Profiling.ProfilerMarker PM_PipaChuva = new Unity.Profiling.ProfilerMarker("PV.PipaChuva");
""", "")
T(JG, """            PM_PipaChuva.Begin();
            AtualizarPipaChuva(dt);   // chuva etapa 5: vento da chuva e pipa de papel molhando (JogoPipaChuva)
            PM_PipaChuva.End();
""", "")

# =================================================================== JogoEquipamento.cs — soltar a pipa não confere mais chuva
JE = S + "JogoEquipamento.cs"
T(JE, """            if (Equip.PodeEmpinar(estado.equip, out var motivo)) return PodeSoltarNaChuva();   // chuva etapa 5: papel não sai chovendo""",
"""            if (Equip.PodeEmpinar(estado.equip, out var motivo)) return true;""")

# =================================================================== Vento.cs — sai o vento da chuva (multChuva / rajadasChuva)
VT = S + "Vento.cs"
T(VT, """        /// <summary>19/10/2026 (chuva, etapa 5): multiplica a velocidade (chuva, tempestade e trancos). 1 = sem chuva. Quem escreve é o Jogo (JogoPipaChuva).</summary>
        public float multChuva = 1f;
        /// <summary>19/10/2026 (chuva, etapa 5): somado às rajadas (vento mais instável na chuva). 0 = sem chuva.</summary>
        public float rajadasChuva = 0f;
""", "")
T(VT, """            float r = rajadas + rajadasChuva;   // chuva: mais rajado (etapa 5)""", """            float r = rajadas;""")
T(VT, """            float s = velocidade * multChuva * heightFactor * gust;""", """            float s = velocidade * heightFactor * gust;""")
T(VT, """            v.y = r * velocidade * multChuva * 0.15f * Mathf.Sin(t * 1.3f + px * 0.05f);""",
"""            v.y = r * velocidade * 0.15f * Mathf.Sin(t * 1.3f + px * 0.05f);""")

# =================================================================== Pipa.cs — sai o papel encharcado e a vela molhada
PI = S + "Pipa.cs"
T(PI, """        /// <summary>19/10/2026 (chuva, etapa 5): fração da sustentação que sobra (1 = seca; papel encharcado perde quase toda). Quem escreve é o JogoPipaChuva.</summary>
        public float sustentacao = 1f;
        /// <summary>19/10/2026 (chuva, etapa 5): água no papel (kg): pesa e dá inércia. 0 = seca.</summary>
        public float massaAgua = 0f;
        float MassaTotal => mass + Mathf.Max(0f, massaAgua);""",
"""        /// <summary>Massa usada pela física da pipa (26/11/2026, T14: saiu a água do papel na chuva — é a própria massa).</summary>
        float MassaTotal => mass;""")
T(PI, """            force += up2 * (lift * sustentacao * area * q * power * (0.25f + 0.75f * tautNow0));""",
"""            force += up2 * (lift * area * q * power * (0.25f + 0.75f * tautNow0));""")
T(PI, """        // ------------------------------------------------------------ chuva (etapa 5): brilho molhado da vela impermeável
        static readonly int idSmoothness = Shader.PropertyToID("_Smoothness");
        MaterialPropertyBlock blocoMolhado;
        Transform malhaMolhada; MaterialPipa matMolhado; float umidadeAplicada;
        readonly System.Collections.Generic.List<MeshRenderer> velasMolhadas = new System.Collections.Generic.List<MeshRenderer>();

        /// <summary>
        /// 19/10/2026 (chuva, etapa 5): vela molhada = só mais brilho (smoothness da própria vela + <paramref name="brilho"/> × umidade),
        /// por MaterialPropertyBlock nas folhas ("Vela") desta pipa; a forma e o material compartilhado não mudam. 0 = seca (tira o bloco).
        /// </summary>
        public void Molhar(float umidade, float brilho)
        {
            umidade = Mathf.Clamp01(umidade);
            bool trocou = malhaMolhada != kiteMesh || matMolhado != MaterialAtual;
            if (!trocou && Mathf.Abs(umidade - umidadeAplicada) < 0.01f && (umidade > 0f || umidadeAplicada <= 0f)) return;
            if (trocou)
            {
                malhaMolhada = kiteMesh; matMolhado = MaterialAtual; velasMolhadas.Clear();
                foreach (var mr in kiteMesh.GetComponentsInChildren<MeshRenderer>(true)) if (mr.name == "Vela") velasMolhadas.Add(mr);
            }
            umidadeAplicada = umidade;
            if (blocoMolhado == null) blocoMolhado = new MaterialPropertyBlock();
            foreach (var mr in velasMolhadas)
            {
                if (mr == null) continue;
                var m = mr.sharedMaterial;
                if (umidade <= 0f || m == null || !m.HasProperty(idSmoothness)) { mr.SetPropertyBlock(null); continue; }
                blocoMolhado.Clear();
                blocoMolhado.SetFloat(idSmoothness, Mathf.Min(1f, m.GetFloat(idSmoothness) + brilho * umidade));
                mr.SetPropertyBlock(blocoMolhado);
            }
        }

""", "")


# =================================================================== blocos seguintes (um arquivo .py por bloco, na ordem do nome)
import os as _os, io as _io
for _f in sorted(f for f in _os.listdir(_os.path.dirname(_os.path.abspath(__file__))) if f.startswith("bloco_") and f.endswith(".py")):
    exec(compile(_io.open(_os.path.join(_os.path.dirname(_os.path.abspath(__file__)), _f), encoding="utf-8").read(), _f, "exec"))
