using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PipaVerse.GTA4
{
    // MUN-01 — Ciclo de tempo: clima × horário. Origem: GTA IV pc\data\timecyc.dat (9 climas × 11 chaves:
    // 0h, 5h, 6h, 7h, 9h, 12h, 18h, 19h, 20h, 21h, 22h). Aqui: ensolarado, nublado, chuva, neblina e tempestade.
    // NÃO mexe na hora: lê CicloDiaNoite.Hora (1 dia = 1 h real) e aplica o clima POR CIMA do visual que o ciclo já calculou
    // neste quadro (cor/força do sol, sombra, ambiente, névoa, céu, exposição, saturação, temperatura), misturando pelo peso.
    // 18/10/2026 (chuva, etapa 1): modo contínuo — o ChuvaClima manda "quanto nublado" e "quanta chuva" a cada quadro;
    // céu nublado por shader próprio (PipaVerse/CeuNublado) sobre a mesma foto; dentro de loja o clima não escurece nada.
    public enum TipoClima { Ensolarado, Nublado, Chuva, Neblina, Tempestade }

    [Serializable]
    public struct ChaveClima
    {
        [Tooltip("Hora da chave (0–24).")] public float hora;
        [Tooltip("Cor da luz direcional do timecyc.dat (RGB 0–255 convertido).")] public Color corLuz;
        [Tooltip("Quanto a cor do timecyc substitui a cor calculada pelo CicloDiaNoite (0–1).")] [Range(0, 1)] public float pesoCorLuz;
        [Tooltip("Multiplica a força do sol/lua do CicloDiaNoite.")] public float multLuz;
        [Tooltip("Multiplica a luz ambiente.")] public float multAmbiente;
        [Tooltip("Início da névoa linear (m) — coluna 'início da névoa' do timecyc.dat.")] public float nevoaInicio;
        [Tooltip("Multiplica o fim da névoa da cena (o corte do GTA é 1 500 m em todos os climas).")] public float multNevoaFim;
        [Tooltip("Tinta da névoa (multiplica a cor que o ciclo deu).")] public Color tintaNevoa;
        [Tooltip("Multiplica a exposição do céu (panorama).")] public float multCeu;
        [Tooltip("Soma na exposição do pós-processo (EV). Ajuste Pipa — a exposição do GTA é de outro sistema (guardada em exposicaoGta).")] public float deltaExposicao;
        [Tooltip("Exposição do timecyc.dat (só referência).")] public float exposicaoGta;
        // ---- 18/10/2026 (chuva etapa 1). Todos neutros em 0, para chaves antigas continuarem iguais.
        [Tooltip("Quanto a sombra do sol some (0 = sombra do ciclo, 1 = sem sombra).")] [Range(0, 1)] public float reducaoSombra;
        [Tooltip("Soma na saturação do pós (−100…100).")] public float deltaSaturacao;
        [Tooltip("Soma na temperatura do balanço de branco (negativo = mais frio).")] public float deltaTemperatura;
        [Tooltip("Tira a cor do ambiente e da névoa (0 = igual, 1 = cinza).")] [Range(0, 1)] public float dessaturar;
        [Tooltip("Céu coberto pelo shader CeuNublado (0 = foto limpa, 1 = coberto).")] [Range(0, 1)] public float ceuNublado;
        [Tooltip("Nuvens escuras e pesadas no céu coberto (0–1).")] [Range(0, 1)] public float ceuPesado;
        [Tooltip("Quanto o reflexo do céu (sondas e reflexo padrão) apaga: vidro/vitrine não reflete céu de sol no nublado.")] [Range(0, 1)] public float reducaoReflexo;

        public static ChaveClima Nova(float h, int r, int g, int b, float peso, float luz, float amb, float ini, float fim, Color tinta, float ceu, float ev, float expoGta)
            => new ChaveClima { hora = h, corLuz = new Color(r / 255f, g / 255f, b / 255f), pesoCorLuz = peso, multLuz = luz, multAmbiente = amb, nevoaInicio = ini, multNevoaFim = fim, tintaNevoa = tinta, multCeu = ceu, deltaExposicao = ev, exposicaoGta = expoGta };

        /// <summary>Preenche os ajustes de céu coberto (chuva etapa 1).</summary>
        public ChaveClima Coberto(float sombra, float sat, float temp, float dessat, float ceuNub, float pesado)
        { reducaoSombra = sombra; deltaSaturacao = sat; deltaTemperatura = temp; dessaturar = dessat; ceuNublado = ceuNub; ceuPesado = pesado; return this; }
        public ChaveClima Reflexo(float r) { reducaoReflexo = r; return this; }

        public static ChaveClima Misturar(ChaveClima a, ChaveClima b, float t) => new ChaveClima
        {
            hora = Mathf.Lerp(a.hora, b.hora, t), corLuz = Color.Lerp(a.corLuz, b.corLuz, t), pesoCorLuz = Mathf.Lerp(a.pesoCorLuz, b.pesoCorLuz, t),
            multLuz = Mathf.Lerp(a.multLuz, b.multLuz, t), multAmbiente = Mathf.Lerp(a.multAmbiente, b.multAmbiente, t),
            nevoaInicio = Mathf.Lerp(a.nevoaInicio, b.nevoaInicio, t), multNevoaFim = Mathf.Lerp(a.multNevoaFim, b.multNevoaFim, t),
            tintaNevoa = Color.Lerp(a.tintaNevoa, b.tintaNevoa, t), multCeu = Mathf.Lerp(a.multCeu, b.multCeu, t),
            deltaExposicao = Mathf.Lerp(a.deltaExposicao, b.deltaExposicao, t), exposicaoGta = Mathf.Lerp(a.exposicaoGta, b.exposicaoGta, t),
            reducaoSombra = Mathf.Lerp(a.reducaoSombra, b.reducaoSombra, t), deltaSaturacao = Mathf.Lerp(a.deltaSaturacao, b.deltaSaturacao, t),
            deltaTemperatura = Mathf.Lerp(a.deltaTemperatura, b.deltaTemperatura, t), dessaturar = Mathf.Lerp(a.dessaturar, b.dessaturar, t),
            ceuNublado = Mathf.Lerp(a.ceuNublado, b.ceuNublado, t), ceuPesado = Mathf.Lerp(a.ceuPesado, b.ceuPesado, t),
            reducaoReflexo = Mathf.Lerp(a.reducaoReflexo, b.reducaoReflexo, t)
        };
    }

    [CreateAssetMenu(menuName = "PipaVerse/GTA4/Perfil de Clima", fileName = "Clima_")]
    public class PerfilClima : ScriptableObject
    {
        public TipoClima tipo;
        [Tooltip("Intensidade de chuva 0–1 (outros sistemas leem ClimaHorario.Chuva: pegadas molhadas, sons, aderência).")]
        [Range(0, 1)] public float chuva;
        [Tooltip("11 chaves na ordem das horas (timecyc.dat).")]
        public ChaveClima[] chaves = new ChaveClima[0];

        public ChaveClima Amostrar(float hora)
        {
            if (chaves == null || chaves.Length == 0) return ClimaHorario.Neutra(hora);
            int n = chaves.Length;
            for (int i = 0; i < n; i++)
            {
                var a = chaves[i]; var b = chaves[(i + 1) % n];
                float hb = b.hora <= a.hora ? b.hora + 24f : b.hora;
                float h = hora < a.hora ? hora + 24f : hora;
                if (h >= a.hora && h <= hb) return ChaveClima.Misturar(a, b, Mathf.InverseLerp(a.hora, hb, h));
            }
            return chaves[0];
        }
    }

    [DefaultExecutionOrder(830)]
    public class ClimaHorario : MonoBehaviour
    {
        [Tooltip("Perfis (assets). Vazio = os climas padrão com os números do timecyc.dat.")]
        public List<PerfilClima> perfis = new List<PerfilClima>();
        public TipoClima climaInicial = TipoClima.Ensolarado;
        [Tooltip("Tempo de transição entre climas (s reais).")]
        public float transicao = 40f;
        [Header("Troca automática antiga (desligada: quem sorteia a chuva agora é o ChuvaClima)")]
        public bool trocaAutomatica = false;
        [Tooltip("De quantas em quantas horas DO JOGO sorteia o clima (1 h do jogo = 2,5 min reais).")]
        public float horasEntreTrocas = 3f;
        [Tooltip("Pesos do sorteio: ensolarado, nublado, chuva, neblina.")]
        public float[] pesosSorteio = { 0.55f, 0.25f, 0.12f, 0.08f };
        [Header("Chuva (18/10/2026)")]
        [Tooltip("Liga o sorteio da chuva (ChuvaClima) junto com o clima.")]
        public bool sorteioChuva = true;
        [Tooltip("Tempo para o clima sair/voltar ao entrar/sair de uma loja (s).")]
        public float misturaInterior = 0.6f;
        [Header("Névoa")]
        [Tooltip("Liga: início da névoa em metros do timecyc. Desligado (padrão): proporcional — início da cena × (timecyc ÷ 73 m, o valor de dia do GTA), assim o ensolarado fica igual à cena de hoje.")]
        public bool nevoaAbsoluta = false;
        [Tooltip("Início da névoa de referência do timecyc (EXTRASUNNY de dia).")]
        public float nevoaReferencia = 73f;
        [Tooltip("Escala as distâncias de névoa do GTA para o mapa (Reelo City é menor que Liberty City).")]
        public float escalaNevoa = 1f;

        public static ClimaHorario Instancia { get; private set; }
        /// <summary>Clima atual (destino da transição; no modo contínuo, o que mais pesa agora).</summary>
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
        Jogo jogo; float pesoInterior, pesoLoja;
        Light sol; Material ceu; ColorAdjustments ajuste; WhiteBalance balanco;
        Shader shaderNublado, shaderCeuOriginal; Material ceuComShaderTrocado; string[] palavrasCeuOriginal;
        // valores-base: o que o CicloDiaNoite (ou a cena) deixou; recapturados quando alguém reescreve
        float solForcaBase, solForcaEscrita = -1f; Color solCorBase, solCorEscrita; float sombraBase, sombraEscrita = -1f;
        Color ambCBase, ambMBase, ambChBase, ambCEsc, ambMEsc, ambChEsc; SphericalHarmonicsL2 shBase, shEsc; bool ambOk;
        Color nevoaBase, nevoaEsc; float nevIniBase, nevFimBase, nevIniEsc = -1f, nevFimEsc = -1f;
        float reflexoBase, reflexoEsc = -1f, proximaBuscaSondas, multSondasEscrito = -1f; ReflectionProbe[] sondas;
        readonly Dictionary<ReflectionProbe, float> baseSonda = new Dictionary<ReflectionProbe, float>();
        float ceuBase, ceuEsc = -1f; float expoBase, expoEsc = float.NaN; float satBase, satEsc = float.NaN; float tempBase, tempEsc = float.NaN;

        void Awake() { Instancia = this; }
        void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
            DevolverShaderCeu();
            foreach (var kv in baseSonda) if (kv.Key != null) kv.Key.intensity = kv.Value;
            Chuva = 0f; Nublado = 0f; Clarao = 0f;
        }

        void Start()
        {
            if (perfis.Count == 0) perfis = PadraoGta4();
            else if (Perfil(TipoClima.Tempestade) == null) perfis.Add(PadraoGta4().Find(p => p.tipo == TipoClima.Tempestade));
            sol = RenderSettings.sun;
            if (sol == null) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sol = l; break; }
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (!v.isGlobal || v.sharedProfile == null) continue;
                var perfil = v.profile;
                if (ajuste == null && perfil.TryGet(out ColorAdjustments ca)) ajuste = ca;
                if (balanco == null && perfil.TryGet(out WhiteBalance wb)) balanco = wb;
                if (balanco == null && ajuste != null)
                {   // céu coberto esfria a imagem: sem balanço de branco no volume, cria um neutro (temperatura 0)
                    balanco = perfil.Add<WhiteBalance>(true); balanco.active = true; balanco.temperature.value = 0f; balanco.tint.value = 0f;
                }
            }
            var matNublado = Resources.Load<Material>("Clima/CeuNublado");
            if (matNublado != null) shaderNublado = matNublado.shader;
            if (shaderNublado == null || !shaderNublado.isSupported) { shaderNublado = null; Debug.LogWarning("[Clima] shader PipaVerse/CeuNublado não carregou: céu nublado só escurece a foto"); }
            jogo = FindFirstObjectByType<Jogo>();
            Definir(climaInicial, 0f);
            if (sorteioChuva && GetComponent<ChuvaClima>() == null) gameObject.AddComponent<ChuvaClima>();
        }

        /// <summary>Muda o clima (transição em segundos; 0 = na hora). Sai do modo contínuo do ChuvaClima.</summary>
        public static void Definir(TipoClima tipo, float segundos = -1f)
        {
            var c = Instancia; if (c == null) return;
            var p = c.Perfil(tipo); if (p == null) return;
            c.continuo = false;
            c.de = c.para != null ? c.Agora() : p; c.para = p; Atual = tipo;
            c.tMistura = 0f; c.duracaoMistura = segundos < 0f ? c.transicao : segundos;
            if (c.duracaoMistura <= 0f) c.tMistura = 1f;
        }

        /// <summary>Modo contínuo (ChuvaClima): céu coberto 0–1 e chuva 0–1, chamados a cada quadro (a suavidade é de quem chama).</summary>
        public static void DefinirContinuo(float nublado, float chuva)
        {
            var c = Instancia; if (c == null) return;
            if (c.para == null) c.para = c.Perfil(TipoClima.Ensolarado);
            c.continuo = true; c.alvoNublado = Mathf.Clamp01(nublado); c.alvoChuva = Mathf.Clamp01(chuva);
        }

        float duracaoMistura = 1f;
        PerfilClima congelado;
        // retrato do clima no meio de uma transição (para começar outra sem salto)
        PerfilClima Agora()
        {
            if (tMistura >= 1f || de == null) return para;
            if (congelado == null) congelado = ScriptableObject.CreateInstance<PerfilClima>();
            float h = CicloHora();
            congelado.chaves = new[] { ChaveClima.Misturar(de.Amostrar(h), para.Amostrar(h), tMistura) };
            congelado.chaves[0].hora = 0f;
            congelado.chuva = Mathf.Lerp(de.chuva, para.chuva, tMistura);
            return congelado;
        }

        PerfilClima Perfil(TipoClima t) { foreach (var p in perfis) if (p != null && p.tipo == t) return p; return null; }
        static float CicloHora() => PipaVerse.CicloDiaNoite.Instancia != null ? PipaVerse.CicloDiaNoite.Hora : 12f;

        /// <summary>Chave do clima contínuo: limpo → nublado pelo céu coberto; nublado → garoa → chuva → tempestade pela chuva.</summary>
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

        void LateUpdate()
        {
            if (para == null) return;
            float h = CicloHora();
            ChaveClima k;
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

            // dentro de loja: o clima não escurece, não tira a cor nem esfria a sala (luz ambiente e pós ficam os da loja).
            // Sol, sombra, céu e névoa continuam: nas lojas com vitrine para a rua, lá fora segue nublado/chovendo.
            if (jogo == null && Time.frameCount % 60 == 0) jogo = FindFirstObjectByType<Jogo>();
            bool dentro = jogo != null && jogo.DentroDeSalaFechada;          // loja "no mapa" (vitrine para a rua) = luz de fora
            bool naLoja = jogo != null && jogo.DentroDeLoja;
            pesoInterior = Mathf.MoveTowards(pesoInterior, dentro ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, misturaInterior));
            pesoLoja = Mathf.MoveTowards(pesoLoja, naLoja ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, misturaInterior));
            if (pesoInterior > 0f)
            {
                float f = 1f - pesoInterior;
                k.multAmbiente = Mathf.Lerp(1f, k.multAmbiente, f); k.dessaturar *= f;
                k.deltaExposicao *= f; k.deltaSaturacao *= f; k.deltaTemperatura *= f; k.reducaoReflexo *= f;
            }
            // relâmpago: clarão por cima (dentro da loja chega fraco, pela vitrine)
            if (Clarao > 0.001f)
            {
                float cl = Clarao * Mathf.Lerp(1f, 0.45f, pesoLoja);
                k.deltaExposicao += cl * 1.3f; k.multCeu *= 1f + cl * 3f; k.multAmbiente *= 1f + cl * 1.2f;
            }

            // MUN-02: zonas que contêm a câmera
            var cam = Camera.main;
            var z = ZonaClima.Combinar(cam != null ? cam.transform.position : Vector3.zero, Time.deltaTime);
            Aplicar(k, z);
        }

        void SortearSePreciso(float h)
        {
            if (proximaTrocaHora < 0f) { proximaTrocaHora = Mathf.Repeat(h + horasEntreTrocas, 24f); return; }
            if (Mathf.Abs(Mathf.DeltaAngle(h * 15f, proximaTrocaHora * 15f)) > 1.5f) return;     // 0,1 h de janela
            proximaTrocaHora = Mathf.Repeat(h + horasEntreTrocas, 24f);
            float soma = 0f; foreach (var w in pesosSorteio) soma += w;
            float r = UnityEngine.Random.value * soma; int i = 0;
            for (; i < pesosSorteio.Length - 1; i++) { r -= pesosSorteio[i]; if (r <= 0f) break; }
            Definir((TipoClima)Mathf.Clamp(i, 0, 3));
        }

        static bool Igual(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a) < 1e-4f;

        static Color Cinza(Color c, Color fria, float t)
        {
            float l = c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;
            return Color.Lerp(c, new Color(l * fria.r, l * fria.g, l * fria.b, c.a), t);
        }
        static readonly Color FRIO = new Color(0.94f, 0.98f, 1.06f);   // cinza levemente azulado (céu coberto)

        void Aplicar(ChaveClima k, ZonaClima.Resultado z)
        {
            // sol/lua
            if (sol != null)
            {
                if (solForcaEscrita < 0f || Mathf.Abs(sol.intensity - solForcaEscrita) > 1e-4f) solForcaBase = sol.intensity;
                if (!Igual(sol.color, solCorEscrita)) solCorBase = sol.color;
                if (sombraEscrita < 0f || Mathf.Abs(sol.shadowStrength - sombraEscrita) > 1e-4f) sombraBase = sol.shadowStrength;
                sol.intensity = solForcaEscrita = solForcaBase * k.multLuz * z.multLuz;
                sol.color = solCorEscrita = Color.Lerp(solCorBase, k.corLuz, k.pesoCorLuz);
                sol.shadowStrength = sombraEscrita = sombraBase * (1f - k.reducaoSombra);
            }
            // ambiente (o CicloDiaNoite não mexe dentro de loja: aí a base fica a última capturada, sem acumular)
            {
                var a1 = RenderSettings.ambientSkyColor; var a2 = RenderSettings.ambientEquatorColor; var a3 = RenderSettings.ambientGroundColor;
                if (!ambOk || !Igual(a1, ambCEsc) || !Igual(a2, ambMEsc) || !Igual(a3, ambChEsc)) { ambCBase = a1; ambMBase = a2; ambChBase = a3; }
                if (!ambOk || RenderSettings.ambientProbe != shEsc) shBase = RenderSettings.ambientProbe;
                ambOk = true;
                var m = z.tintaAmbiente * (k.multAmbiente * z.multAmbiente);
                float d = k.dessaturar;
                RenderSettings.ambientSkyColor = ambCEsc = Cinza(ambCBase, FRIO, d) * m;
                RenderSettings.ambientEquatorColor = ambMEsc = Cinza(ambMBase, FRIO, d) * m;
                RenderSettings.ambientGroundColor = ambChEsc = Cinza(ambChBase, FRIO, d) * m;
                var sh = shBase;
                for (int c = 0; c < 9; c++)
                {
                    float l = sh[0, c] * 0.2126f + sh[1, c] * 0.7152f + sh[2, c] * 0.0722f;   // dessaturar é linear: vale coeficiente a coeficiente
                    sh[0, c] = Mathf.Lerp(sh[0, c], l * FRIO.r, d) * m.r;
                    sh[1, c] = Mathf.Lerp(sh[1, c], l * FRIO.g, d) * m.g;
                    sh[2, c] = Mathf.Lerp(sh[2, c], l * FRIO.b, d) * m.b;
                }
                RenderSettings.ambientProbe = shEsc = sh;
            }
            // névoa (só a linear de superfície; embaixo d'água a VisualSubmerso troca o modo e aqui não mexe)
            if (RenderSettings.fogMode == FogMode.Linear)
            {
                if (!Igual(RenderSettings.fogColor, nevoaEsc)) nevoaBase = RenderSettings.fogColor;
                if (nevIniEsc < 0f || Mathf.Abs(RenderSettings.fogStartDistance - nevIniEsc) > 1e-3f) nevIniBase = RenderSettings.fogStartDistance;
                if (nevFimEsc < 0f || Mathf.Abs(RenderSettings.fogEndDistance - nevFimEsc) > 1e-3f) nevFimBase = RenderSettings.fogEndDistance;
                float alt = VisaoPorAltura.FatorNevoa;
                float ini = (nevoaAbsoluta ? k.nevoaInicio * escalaNevoa : nevIniBase * k.nevoaInicio / Mathf.Max(1f, nevoaReferencia)) * alt;
                float fim = Mathf.Max(ini + 5f, nevFimBase * k.multNevoaFim * alt);
                if (z.nevoaFim > 0f) { fim = Mathf.Lerp(fim, z.nevoaFim, z.peso); ini = Mathf.Min(ini, fim - 5f); }
                // 05/11/2026 (agente DD): a névoa termina antes do corte distante do perfil (Horizonte) — a borda da cidade some na névoa
                fim = PipaVerse.Mundo.Horizonte.LimitarFim(fim); ini = PipaVerse.Mundo.Horizonte.LimitarInicio(ini, fim);
                RenderSettings.fogStartDistance = nevIniEsc = ini;
                RenderSettings.fogEndDistance = nevFimEsc = fim;
                RenderSettings.fogColor = nevoaEsc = Cinza(nevoaBase, FRIO, k.dessaturar) * k.tintaNevoa;
            }
            // céu: a cópia do CicloDiaNoite (nunca o asset). Se o material do céu mudar, recomeça a base.
            var ceuAgora = RenderSettings.skybox;
            if (ceuAgora != ceu) { DevolverShaderCeu(); ceu = ceuAgora; ceuEsc = -1f; }
            if (ceu != null && ceu.HasProperty("_Exposure"))
            {
                float e = ceu.GetFloat("_Exposure");
                if (ceuEsc < 0f || Mathf.Abs(e - ceuEsc) > 1e-4f) ceuBase = e;
                ceu.SetFloat("_Exposure", ceuEsc = ceuBase * k.multCeu);
                AplicarCeuNublado(k);
            }
            // reflexo do céu (padrão + sondas): o vidro não reflete céu de sol com céu coberto
            {
                float rf = RenderSettings.reflectionIntensity;
                if (reflexoEsc < 0f || Mathf.Abs(rf - reflexoEsc) > 1e-4f) reflexoBase = rf;
                float mult = 1f - k.reducaoReflexo;
                RenderSettings.reflectionIntensity = reflexoEsc = reflexoBase * mult;
                if (Time.unscaledTime >= proximaBuscaSondas) { proximaBuscaSondas = Time.unscaledTime + 5f; sondas = FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None); }
                if (sondas != null && (Mathf.Abs(mult - multSondasEscrito) > 1e-3f || Time.frameCount % 120 == 0))
                {
                    foreach (var sd in sondas)
                    {
                        if (sd == null) continue;
                        if (!baseSonda.TryGetValue(sd, out var b)) { b = sd.intensity; baseSonda[sd] = b; }
                        sd.intensity = b * mult;
                    }
                    multSondasEscrito = mult;
                }
            }
            // pós: exposição, saturação, temperatura
            if (ajuste != null)
            {
                float e = ajuste.postExposure.value;
                if (float.IsNaN(expoEsc) || Mathf.Abs(e - expoEsc) > 1e-4f) expoBase = e;
                ajuste.postExposure.value = expoEsc = expoBase + k.deltaExposicao + z.deltaExposicao;
                float s = ajuste.saturation.value;
                if (float.IsNaN(satEsc) || Mathf.Abs(s - satEsc) > 1e-4f) satBase = s;
                if (!ajuste.saturation.overrideState && Mathf.Abs(k.deltaSaturacao) > 1e-3f) ajuste.saturation.overrideState = true;
                ajuste.saturation.value = satEsc = Mathf.Clamp(satBase + k.deltaSaturacao, -100f, 100f);
            }
            if (balanco != null)
            {
                float t = balanco.temperature.value;
                if (float.IsNaN(tempEsc) || Mathf.Abs(t - tempEsc) > 1e-4f) tempBase = t;
                balanco.temperature.value = tempEsc = Mathf.Clamp(tempBase + k.deltaTemperatura, -100f, 100f);
            }
        }

        // O céu é foto (Skybox/Panoramic). Nublado: o MESMO material passa a usar o shader CeuNublado (mesmas propriedades
        // _MainTex/_Tint/_Exposure/_Rotation, mesma conta da foto quando _Nublado = 0) e volta ao shader original no céu limpo.
        void AplicarCeuNublado(ChaveClima k)
        {
            if (shaderNublado == null) return;
            // 03/11/2026 (Eduardo: "de noite não aparece a lua nem estrelas, de dia não aparece o sol nem as nuvens"): o céu fica
            // SEMPRE no CeuNublado — com _Nublado = 0 é a mesma foto, e é ele que desenha lua, estrelas, sol e nuvens leves
            if (ceuComShaderTrocado != ceu)
            {
                DevolverShaderCeu();
                shaderCeuOriginal = ceu.shader; palavrasCeuOriginal = ceu.shaderKeywords;
                ceu.shader = shaderNublado; ceuComShaderTrocado = ceu;
            }
            ceu.SetFloat("_Nublado", k.ceuNublado > 0.001f ? k.ceuNublado : 0f);
            ceu.SetFloat("_Pesado", k.ceuPesado);
            ceu.SetColor("_CorHorizonte", RenderSettings.fogColor);
        }

        void DevolverShaderCeu()
        {
            if (ceuComShaderTrocado != null && shaderCeuOriginal != null)
            {
                ceuComShaderTrocado.shader = shaderCeuOriginal;
                if (palavrasCeuOriginal != null) ceuComShaderTrocado.shaderKeywords = palavrasCeuOriginal;
            }
            ceuComShaderTrocado = null;
        }

        // ------------------------------------------------ climas padrão (timecyc.dat)
        public static ChaveClima Neutra(float h) => ChaveClima.Nova(h, 255, 255, 255, 0f, 1f, 1f, 73f, 1f, Color.white, 1f, 0f, 0.2f);

        static readonly float[] HORAS = { 0f, 5f, 6f, 7f, 9f, 12f, 18f, 19f, 20f, 21f, 22f };

        public static List<PerfilClima> PadraoGta4()
        {
            var l = new List<PerfilClima>();
            var branco = Color.white;
            // ENSOLARADO = EXTRASUNNY/SUNNY. Cores e início de névoa do timecyc.dat (tabela MUN-01); pesoCor baixo: o GTA tinge forte,
            // o CicloDiaNoite já faz o dourado — o clima só puxa um pouco. (*) = chave sem valor medido, interpolada entre vizinhas.
            l.Add(Criar(TipoClima.Ensolarado, 0f, new[]
            {
                ChaveClima.Nova(0f, 47,187,196, 0.15f, 1f, 1f, 50f, 1f, branco, 1f, 0f, 2.69f),     // EXTRASUNNY meia-noite
                ChaveClima.Nova(5f, 150,215,213, 0.15f, 1f, 1f, 62f, 1f, branco, 1f, 0f, 1.4f),      // (*)
                ChaveClima.Nova(6f, 255,242,230, 0.2f, 1f, 1f, 74f, 1f, branco, 1f, 0f, 0.24f),      // EXTRASUNNY 6h
                ChaveClima.Nova(7f, 237,164,95, 0.25f, 1f, 1f, 73f, 1f, branco, 1f, 0f, 0.14f),      // EXTRASUNNY 7h (laranja)
                ChaveClima.Nova(9f, 232,168,98, 0.15f, 1f, 1f, 73f, 1f, branco, 1f, 0f, 0.17f),      // (*)
                ChaveClima.Nova(12f, 227,172,100, 0.1f, 1f, 1f, 73f, 1f, branco, 1f, 0f, 0.19f),     // EXTRASUNNY meio-dia
                ChaveClima.Nova(18f, 255,150,60, 0.25f, 1f, 1f, 73f, 1f, branco, 1f, 0f, 0.14f),     // (*)
                ChaveClima.Nova(19f, 255,134,42, 0.3f, 1f, 1f, 73f, 1f, branco, 1f, 0f, 0.14f),      // SUNNY 19h (pôr do sol)
                ChaveClima.Nova(20f, 255,134,42, 0.08f, 1f, 1f, 73f, 1f, branco, 1f, 0f, 0.21f),      // SUNNY 20h
                ChaveClima.Nova(21f, 250,125,117, 0.04f, 1f, 1f, 9f, 1f, branco, 1f, 0f, 2.85f),      // SUNNY 21h — névoa 9 m
                ChaveClima.Nova(22f, 150,156,156, 0.15f, 1f, 1f, 30f, 1f, branco, 1f, 0f, 2.7f),     // (*)
            }));
            // NUBLADO = CLOUDY (18/10: refeito para céu coberto de verdade): luz cinza-fria e fraca, quase sem sombra,
            // ambiente sem cor, névoa mais perto e cinza, céu coberto pelo shader, pós menos saturado e mais frio.
            var cinza = new Color(0.8f, 0.82f, 0.86f);
            l.Add(Criar(TipoClima.Nublado, 0f, Uniforme(205, 210, 220, 0.7f, 0.4f, 0.88f, 45f, 0.65f, cinza, 0.8f, -0.2f, 0.2f,
                sombra: 0.6f, sat: -22f, temp: -6f, dessat: 0.5f, pesado: 0f, reflexo: 0.5f)));
            // CHUVA = RAIN 7h: luz 255 255 255, névoa começando a 40,5 m, exposição 0.11. Representa chuva 0,55 (média):
            // abaixo disso é garoa (mistura com o nublado), acima vai para a tempestade.
            var chuvaTinta = new Color(0.66f, 0.7f, 0.75f);
            l.Add(Criar(TipoClima.Chuva, 0.55f, Uniforme(195, 202, 214, 0.75f, 0.22f, 0.72f, 30f, 0.42f, chuvaTinta, 0.6f, -0.35f, 0.11f,
                sombra: 0.85f, sat: -32f, temp: -10f, dessat: 0.68f, pesado: 0.35f, reflexo: 0.65f)));
            // NEBLINA = FOGGY 7h–meio-dia: luz 254–255, névoa 73 m com sol 2,4× maior (halo); fim da névoa bem perto.
            var neb = new Color(0.95f, 0.95f, 0.97f);
            l.Add(Criar(TipoClima.Neblina, 0f, Uniforme(255, 254, 250, 0.5f, 0.6f, 1f, 10f, 0.22f, neb, 0.8f, 0.1f, 0.12f,
                sombra: 0.5f, sat: -10f, temp: 0f, dessat: 0.3f, pesado: 0f, reflexo: 0.35f)));
            // TEMPESTADE = LIGHTNING (sem os raios ainda — etapa 2): céu quase noite, névoa curta, sem sombra.
            var tempTinta = new Color(0.48f, 0.52f, 0.58f);
            l.Add(Criar(TipoClima.Tempestade, 1f, Uniforme(170, 180, 198, 0.8f, 0.1f, 0.52f, 16f, 0.28f, tempTinta, 0.38f, -0.6f, 0.2f,
                sombra: 0.97f, sat: -42f, temp: -14f, dessat: 0.8f, pesado: 1f, reflexo: 0.75f)));
            return l;
        }

        static ChaveClima[] Uniforme(int r, int g, int b, float peso, float luz, float amb, float ini, float fim, Color tinta, float ceu, float ev, float expoGta,
            float sombra = 0f, float sat = 0f, float temp = 0f, float dessat = 0f, float pesado = 0f, float reflexo = 0f)
        {
            var c = new ChaveClima[HORAS.Length];
            bool coberto = sombra > 0f;
            for (int i = 0; i < c.Length; i++)
            {
                c[i] = ChaveClima.Nova(HORAS[i], r, g, b, peso, luz, amb, ini, fim, tinta, ceu, ev, expoGta)
                    .Coberto(sombra, sat, temp, dessat, coberto ? 1f : 0f, pesado).Reflexo(reflexo);
                bool noite = HORAS[i] < 5.5f || HORAS[i] > 19.5f;
                if (noite)
                {
                    c[i].pesoCorLuz *= 0.3f; c[i].multLuz = Mathf.Lerp(luz, 1f, 0.5f);      // à noite a lua do ciclo manda
                    c[i].deltaExposicao *= 0.5f;                                            // a noite já é escura: o clima tira só metade
                    c[i].multAmbiente = Mathf.Lerp(amb, 1f, 0.4f);
                    c[i].deltaTemperatura *= 0.5f;
                }
            }
            return c;
        }

        static PerfilClima Criar(TipoClima t, float chuva, ChaveClima[] chaves)
        {
            var p = ScriptableObject.CreateInstance<PerfilClima>();
            p.name = "Clima_" + t; p.tipo = t; p.chuva = chuva; p.chaves = chaves;
            return p;
        }
    }
}
