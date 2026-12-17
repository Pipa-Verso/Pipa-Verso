using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Números do sorteio da chuva (plano aprovado pelo Eduardo em 18/10/2026). O asset fica em Resources/Clima/ConfigChuva;
    /// sem o asset, valem os padrões daqui. 1 dia do jogo = 60 min reais → 1 h do jogo = 2,5 min reais.
    /// </summary>
    [CreateAssetMenu(menuName = "PipaVerse/Clima/Config da Chuva", fileName = "ConfigChuva")]
    public class ConfigChuva : ScriptableObject
    {
        [Header("Sorteio")]
        [Tooltip("Chance de chover num dia do jogo (sorteada uma vez por dia; no começo da sessão vale para o resto do dia).")]
        [Range(0, 1)] public float chanceDia = 0.2f;
        [Tooltip("Duração da chuva em HORAS DO JOGO (mín.–máx.). 2–5 h = 5–12,5 min reais.")]
        public Vector2 duracaoHoras = new Vector2(2f, 5f);
        [Tooltip("A chuva sorteada no começo da sessão nunca começa antes de tantas horas do jogo (deixa o jogador sair de casa).")]
        public float folgaInicioSessaoHoras = 0.5f;

        [Header("Intensidade (0–1): garoa, chuva, tempestade")]
        [Tooltip("Pesos do sorteio: garoa, chuva, tempestade.")]
        public Vector3 pesosTipo = new Vector3(0.3f, 0.5f, 0.2f);
        public Vector2 faixaGaroa = new Vector2(0.15f, 0.32f);
        public Vector2 faixaChuva = new Vector2(0.45f, 0.7f);
        public Vector2 faixaTempestade = new Vector2(0.85f, 1f);
        [Tooltip("Chuva acima disto conta como tempestade (ClimaHorario.Atual = Tempestade).")]
        [Range(0, 1)] public float limiarTempestade = 0.8f;
        [Tooltip("Variação lenta da intensidade durante a chuva (± isto).")]
        [Range(0, 0.3f)] public float variacao = 0.08f;
        [Tooltip("Período da variação (s reais).")]
        public float periodoVariacao = 90f;

        [Header("Transições (segundos REAIS)")]
        [Tooltip("Céu fechando antes da chuva (o plano: ~1 min de nublado).")]
        public float fecharCeu = 60f;
        [Tooltip("Do primeiro pingo até a intensidade cheia.")]
        public float engrossar = 25f;
        [Tooltip("Da intensidade até parar de chover, no fim normal.")]
        public float afinar = 45f;
        [Tooltip("Céu ainda nublado depois que a chuva para (mín.–máx.).")]
        public Vector2 nubladoDepois = new Vector2(60f, 120f);
        [Tooltip("Céu abrindo depois do nublado.")]
        public float abrirCeu = 90f;

        [Header("Missão / cutscene")]
        [Tooltip("Se uma missão ou cena começa chovendo: a chuva para em tantos segundos e o resto dela é cancelado.")]
        public float pararPorMissao = 20f;
        [Tooltip("…e o céu abre em tantos segundos depois (sem esperar o nublado).")]
        public float abrirPorMissao = 40f;
        [Tooltip("Uma chuva que caiu na hora de uma missão fica adiada; se sobrar menos que isto (h do jogo), é cancelada.")]
        public float minimoHorasRestantes = 1f;

        [Header("Ganchos (sistemas que já leem a chuva)")]
        [Tooltip("Chuva acima disto liga AmbienteNpc.Chovendo e RitmoAmbiente.Chovendo (NPCs procuram abrigo e não usam celular).")]
        [Range(0, 1)] public float limiarChovendoNpc = 0.12f;
        public bool alimentarNpcs = true;
        public bool alimentarVeiculos = true;

        [Header("Gotas (etapa 2) — MUN-03 do GTA IV: presas à câmera")]
        [Tooltip("Gotas vivas no máximo (perto + longe), na chuva cheia (1). GTA IV no PC: 16 384.")]
        public int gotasMax = 12000;
        [Tooltip("Raio do disco de gotas que batem no que tem em cima (marquise, telhado) e respingam no chão.")]
        public float raioPerto = 9f;
        [Tooltip("Raio total (as de fora do 'perto' não colidem — mais leves).")]
        public float raioLonge = 28f;
        [Tooltip("Adianta o centro do disco na direção em que a câmera olha (m).")]
        public float adiantar = 6f;
        [Tooltip("Altura onde as gotas nascem acima da câmera (m).")]
        public float alturaNascer = 12f;
        [Tooltip("Velocidade de queda: garoa → tempestade (m/s). GTA IV: chuva 25, tempestade 40.")]
        public Vector2 velocidadeQueda = new Vector2(9f, 38f);
        [Tooltip("Espessura da gota (m): garoa → tempestade.")]
        public Vector2 espessura = new Vector2(0.006f, 0.014f);
        [Tooltip("Comprimento do risco por m/s de queda (motion blur).")]
        public float riscoPorVelocidade = 0.016f;
        [Tooltip("Opacidade: garoa → tempestade.")]
        public Vector2 opacidade = new Vector2(0.24f, 0.42f);
        [Tooltip("Quanto o vento inclina a chuva (multiplica o vento do jogo; mais na tempestade).")]
        public Vector2 inclinacaoVento = new Vector2(0.15f, 0.6f);
        [Tooltip("Chance de cada gota que bate no chão perto da câmera virar respingo.")]
        [Range(0, 1)] public float chanceRespingo = 0.18f;

        [Header("Relâmpago e trovão (só na tempestade)")]
        [Tooltip("Intervalo entre relâmpagos (s reais).")]
        public Vector2 intervaloRelampago = new Vector2(9f, 28f);
        [Tooltip("Distância do raio (m): o trovão chega depois de distância ÷ 343 s.")]
        public Vector2 distanciaRaio = new Vector2(250f, 3200f);
        [Tooltip("Força do clarão perto (some com a distância).")]
        public float clarao = 1f;

        [Header("Sons (volume 0–1)")]
        public float volumeChuvaFraca = 0.5f;
        public float volumeChuvaForte = 0.65f;
        public float volumeTelhadoMetal = 0.7f;
        public float volumeTrovoada = 0.35f;
        public float volumeTrovao = 0.9f;

        [Header("Chão molhado (etapa 3)")]
        [Tooltip("Segundos reais de chuva cheia até o chão ficar todo molhado (garoa demora ~3× mais).")]
        public float tempoMolhar = 45f;
        [Tooltip("Segundos reais para secar de todo depois que a chuva para.")]
        public float tempoSecar = 240f;
        [Tooltip("Quanto o asfalto escurece molhado (0–1) e o brilho (smoothness) que ele chega.")]
        [Range(0, 1)] public float escurecerAsfalto = 0.35f;
        [Range(0, 1)] public float brilhoAsfalto = 0.58f;
        [Tooltip("Calçada, piso, concreto, faixa: escurecer e brilho.")]
        [Range(0, 1)] public float escurecerCalcada = 0.22f;
        [Range(0, 1)] public float brilhoCalcada = 0.48f;
        [Tooltip("Telhado e laje: brilho molhado.")]
        [Range(0, 1)] public float brilhoTelhado = 0.42f;

        [Header("Poças (etapa 3)")]
        public int pocasMax = 40;
        [Tooltip("Raio em volta da câmera onde aparecem poças (m).")]
        public float raioPocas = 30f;
        [Tooltip("Tamanho da célula de sorteio (m): no máximo uma poça por célula.")]
        public float celulaPoca = 6f;
        [Tooltip("Chance de uma célula com piso de rua/calçada plano e a céu aberto ter poça.")]
        [Range(0, 1)] public float chancePoca = 0.35f;
        [Tooltip("Diâmetro da poça (m), mín.–máx.")]
        public Vector2 tamanhoPoca = new Vector2(0.9f, 2.8f);

        [Header("Pipa e vento (etapa 5)")]
        [Tooltip("Chuva acima disto conta como chovendo para a pipa: pipa de papel não sai e a que está no ar começa a molhar.")]
        [Range(0, 1)] public float limiarChuvaPipa = 0.12f;
        [Tooltip("Vento × isto na chuva (no limiar da tempestade). Garoa fica no meio do caminho entre 1 e isto.")]
        public float ventoChuva = 1.3f;
        [Tooltip("Vento × isto na tempestade cheia (chuva 1).")]
        public float ventoTempestade = 1.75f;
        [Tooltip("Somado às rajadas do vento (base 0,25) na chuva / na tempestade: o vento fica mais instável (força e direção).")]
        [Range(0, 0.6f)] public float rajadasChuva = 0.2f;
        [Range(0, 0.6f)] public float rajadasTempestade = 0.45f;
        [Tooltip("Tranco de vento: até +isto da velocidade no pico (chuva / tempestade).")]
        [Range(0, 1)] public float trancoChuva = 0.25f;
        [Range(0, 1)] public float trancoTempestade = 0.55f;
        [Tooltip("Segundos reais entre um tranco e outro (mín.–máx.).")]
        public Vector2 intervaloTranco = new Vector2(6f, 16f);
        [Tooltip("Duração do tranco em segundos reais (sobe e desce).")]
        public Vector2 duracaoTranco = new Vector2(1.5f, 3.5f);
        [Tooltip("Força de cada tranco, sorteada (fração do máximo acima).")]
        public Vector2 forcaTranco = new Vector2(0.5f, 1f);
        [Tooltip("Segundos reais para o vento acompanhar a chuva (subir quando começa, acalmar quando para).")]
        public float transicaoVento = 20f;
        [Tooltip("Pipa de papel: segundos de chuva cheia (1) até encharcar. Na garoa demora mais (divide pela intensidade).")]
        public float tempoEncharcarPapel = 8f;
        [Tooltip("Pipa de papel: segundos sem chuva para secar de todo.")]
        public float tempoSecarPapel = 90f;
        [Tooltip("Pipa de papel encharcada: fração da sustentação que sobra (0 = nenhuma).")]
        [Range(0, 1)] public float sustentacaoPapelEncharcado = 0.08f;
        [Tooltip("Pipa de papel encharcada: peso da água, em fração da massa da pipa.")]
        public float pesoAguaPapel = 0.8f;
        [Tooltip("Aviso de queda quando a pipa de papel cai com pelo menos isto de água.")]
        [Range(0, 1)] public float molhadoParaAvisoQueda = 0.4f;
        [Tooltip("Pipa impermeável: quanto o brilho (smoothness) da vela sobe molhada (0 = sem brilho).")]
        [Range(0, 0.5f)] public float brilhoMolhado = 0.2f;
        [Tooltip("Pipa impermeável: segundos para molhar / secar o brilho.")]
        public float tempoMolharVela = 4f;
        public float tempoSecarVela = 30f;
        [Tooltip("Segundos que cada aviso de pipa na chuva fica na tela.")]
        public float duracaoAviso = 4.5f;
        [TextArea] public string avisoNaoSobe = "Tá chovendo: pipa de papel não sobe. Na chuva, só pipa impermeável (plástico ou tecido) da Reelo Pipas.";
        [TextArea] public string avisoMolhando = "Começou a chover! A pipa de papel tá molhando e vai cair. Recolhe a linha (F). Na chuva, só pipa impermeável da Reelo Pipas.";
        [TextArea] public string avisoCaiu = "A pipa de papel encharcou e caiu. Recolhe (F) e passa na Reelo Pipas para comprar uma impermeável.";

        static ConfigChuva padrao;
        /// <summary>O asset de Resources/Clima/ConfigChuva, ou os padrões.</summary>
        public static ConfigChuva Carregar()
        {
            var c = Resources.Load<ConfigChuva>("Clima/ConfigChuva");
            if (c != null) return c;
            if (padrao == null) { padrao = CreateInstance<ConfigChuva>(); padrao.name = "ConfigChuva_padrao"; }
            return padrao;
        }

        /// <summary>Sorteia a intensidade de uma chuva (garoa / chuva / tempestade pelos pesos).</summary>
        public float SortearIntensidade(System.Func<float> rnd)
        {
            float soma = Mathf.Max(1e-4f, pesosTipo.x + pesosTipo.y + pesosTipo.z);
            float r = rnd() * soma;
            Vector2 f = r < pesosTipo.x ? faixaGaroa : r < pesosTipo.x + pesosTipo.y ? faixaChuva : faixaTempestade;
            return Mathf.Lerp(f.x, f.y, rnd());
        }
    }
}
