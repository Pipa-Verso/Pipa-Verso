using UnityEngine;

namespace PipaVerse.GTA4
{
    public enum TipoDecisao { Esperar, Atacar, Bloquear, Recuar, Empurrar, PassoDeLado, Provocar, Fugir }

    /// <summary>O que o NPC faz agora (lido pelo RevideNpc — ver importação).</summary>
    public struct DecisaoLuta
    {
        public TipoDecisao tipo;
        public ResultadoLuta resultado;   // Atacar: golpe aprovado (resultado.clipe) já iniciado no LutadorGTA
        public float espera;              // s em guarda antes de decidir de novo (inclui o "aviso" da LUT-19)
        public float velocidade;          // playback do golpe (IA 0,8–0,9; grogue ×0,7)
        public string fala;               // provocação/xingamento (balão), pode ser null
    }

    /// <summary>
    /// IA de luta do NPC. LUT-17 (bloqueio 83% em chute, espaçamento, provocação), LUT-18 (pune fuga), LUT-19 (mais lenta,
    /// dano menor, aviso antes do golpe, janelas de combo tardias), LUT-20 (atributos), LUT-26 (perfis Covarde/Normal/
    /// Brabo/Chefe). A decisão usa a mesma tabela de ações (filtro IA) com "botões virtuais".
    /// </summary>
    [RequireComponent(typeof(LutadorGTA))]
    public class IALutaNpc : MonoBehaviour
    {
        [Header("LUT-26 perfil")]
        public PerfilBriga perfil = PerfilBriga.Normal;
        [SerializeField] bool perfilDaFicha = true;          // lê VidaNpc.ficha (apanhar/cor/ene/pav)
        [Header("LUT-19 telegrafar")]
        [SerializeField] Vector2 aviso = new Vector2(0.2f, 0.3f);      // s de troca de peso antes do golpe
        [SerializeField] Vector2 pausaDepoisDeAcertar = new Vector2(0.8f, 1.5f);
        [SerializeField] Vector2 pausaDepoisDeErrar = new Vector2(0.25f, 0.7f);
        [Header("LUT-17 defesa")]
        [SerializeField] float chanceBloqueioSocoNormal = 0.25f;
        [SerializeField] float chanceBloqueioSocoBrabo = 0.4f;
        [SerializeField] float chanceBloqueioSocoChefe = 0.55f;
        [SerializeField] float chanceEspacar = 0.6f;          // colado: empurra/passo de lado (senão bate)
        [SerializeField] float intervaloProvocacao = 4f;

        LutadorGTA eu; float ultimaProvocacao = -99f; bool levouGolpe; int golpesLevados;
        public bool QuerFugir { get; private set; }

        void Awake()
        {
            eu = GetComponent<LutadorGTA>();
            eu.AoApanhar += (_, __, ___) => { levouGolpe = true; golpesLevados++; };
        }

        void Start() { if (perfilDaFicha) LerFicha(); }

        /// <summary>LUT-20/26: perfil e atributos pela ficha do morador (VidaNpc). Sem ficha, fica o que está no Inspector.</summary>
        public void LerFicha()
        {
            var v = GetComponent<PipaVerse.VidaNpc>();
            if (v == null || v.ficha == null) return;
            var f = v.ficha;
            eu.Vida.DaFicha(f.cor, f.ene, f.pav);
            if (f.apanhar == "revida") perfil = f.cor >= 0.8f ? PerfilBriga.Chefe : f.cor >= 0.55f ? PerfilBriga.Brabo : PerfilBriga.Normal;
            else if (f.apanhar == "empurra") perfil = PerfilBriga.Normal;
            // 19/11/2026 (T21, "ela não reage, ela deveria estar brigando"): quem apanhou do jogador briga (VidaNpc.RevidarSempre) —
            // a ficha "foge"/"chama" vira briga Normal (foge só com a vida abaixo de 30%), não mais o covarde que larga no 1º golpe
            else perfil = PipaVerse.VidaNpc.RevidarSempre ? PerfilBriga.Normal : PerfilBriga.Covarde;
        }

        /// <summary>Velocidade dos golpes da IA (LUT-19: 0,85 base; LUT-21: grogue 0,7×; Chefe um pouco mais rápido).</summary>
        public float Velocidade => (perfil == PerfilBriga.Chefe ? 1.05f : 1f) * eu.Vida.MultVelocidade;

        /// <summary>
        /// Decide a próxima coisa a fazer contra 'alvo'. Atacar NÃO inicia: o RevideNpc chama PonteLuta.ComecouGolpe quando a
        /// pose começa (depois do aviso de 0,2–0,3 s da LUT-19).
        /// </summary>
        public DecisaoLuta Decidir(LutadorGTA alvo)
        {
            var dec = new DecisaoLuta { tipo = TipoDecisao.Esperar, espera = Random.Range(aviso.x, aviso.y) * RitmoLuta.MultAvisoIA, velocidade = Velocidade };
            if (alvo == null || eu.Caido) return dec;
            eu.AlvoAtual = alvo;
            // LUT-26: covarde foge no 1º golpe; normal foge com vida < 30%; brabo/chefe não fogem
            QuerFugir = perfil == PerfilBriga.Covarde && levouGolpe
                     || perfil == PerfilBriga.Normal && eu.Vida.Vida01 < 0.3f
                     || perfil != PerfilBriga.Chefe && eu.Vida.Coragem01() < 0.3f && eu.Vida.Atordoado;
            if (QuerFugir) { dec.tipo = TipoDecisao.Fugir; return dec; }

            // 1) ações sem botão de prioridade alta: punir fuga (LUT-18, só Brabo/Chefe), espaçamento (LUT-17)
            var c = eu.Contexto(BotaoLuta.Nenhum, EstadoBotao.Apertado, alvo);
            var semBotao = SeletorDeAcao.Escolher(eu.Tabela, c, Random.value);
            if (semBotao != null)
            {
                bool punir = semBotao.nome.StartsWith("IA_Punir");
                bool espacar = semBotao.nome == "IA_Empurrao" || semBotao.nome == "IA_PassoDeLado";
                if (punir && (perfil == PerfilBriga.Brabo || perfil == PerfilBriga.Chefe))
                    return Atacar(dec, eu.Tabela.Resultado(semBotao.resultado));
                if (espacar && Random.value < chanceEspacar)
                {
                    eu.Iniciar(eu.Tabela.Resultado(semBotao.resultado));
                    dec.tipo = semBotao.nome == "IA_Empurrao" ? TipoDecisao.Empurrar : TipoDecisao.PassoDeLado;
                    dec.resultado = eu.Atual; dec.espera = 0.5f * RitmoLuta.MultPausaIA; return dec;
                }
                if (semBotao.nome == "IA_Provocacao" && Time.time - ultimaProvocacao > intervaloProvocacao && perfil != PerfilBriga.Covarde)
                {
                    ultimaProvocacao = Time.time; dec.tipo = TipoDecisao.Provocar; dec.espera = 1.2f; dec.fala = Fala("ameacar"); return dec;
                }
            }
            if (c.distancia > 1.8f) { dec.tipo = TipoDecisao.Esperar; dec.espera = 0f; return dec; }   // longe: o RevideNpc corre até ele

            // 2) combo: o ramo só abre depois da janela da IA (0,3–1,1 s) — o LutadorGTA confere pelo tempo do recoil
            foreach (var b in new[] { BotaoLuta.Ataque, BotaoLuta.Ataque2 })
            {
                var cr = eu.Contexto(b, EstadoBotao.Apertado, alvo);
                if (cr.acaoLiberadaPorRamo != null && Random.value < (perfil == PerfilBriga.Normal ? 0.4f : 0.75f))
                {
                    var r = eu.Pedir(b, alvo, EstadoBotao.Apertado, -1f, false);
                    if (r != null) { dec.tipo = TipoDecisao.Atacar; dec.resultado = r; dec.espera = 0f; return dec; }
                }
            }

            // 3) atacar ou guardar: agressividade pelo perfil e pelo multAtaque
            float agress = perfil == PerfilBriga.Chefe ? 0.8f : perfil == PerfilBriga.Brabo ? 0.7f : 0.5f;
            agress *= Mathf.Clamp(eu.Vida.multAtaque, 0.5f, 1.2f);
            if (eu.Vida.SemEstamina) agress *= 0.3f;
            if (Random.value > agress) { dec.tipo = TipoDecisao.Bloquear; eu.Bloquear(true); dec.espera = Random.Range(0.5f, 1.0f) * RitmoLuta.MultPausaIA; return dec; }
            // botão virtual pela distância (LUT-04) — chutes só às vezes (o morador "Normal" chuta pouco)
            var botao = c.distancia > 1.1f && Random.value < (perfil == PerfilBriga.Normal ? 0.15f : 0.3f) ? BotaoLuta.Chute
                      : Random.value < 0.5f ? BotaoLuta.Ataque : BotaoLuta.Ataque2;
            var res = eu.Pedir(botao, alvo, EstadoBotao.Apertado, -1f, false);
            if (res == null) res = eu.Pedir(BotaoLuta.Ataque, alvo, EstadoBotao.Apertado, -1f, false);
            if (res == null) return dec;
            dec.tipo = TipoDecisao.Atacar; dec.resultado = res; dec.espera = Random.Range(aviso.x, aviso.y) * RitmoLuta.MultAvisoIA;
            return dec;
        }

        DecisaoLuta Atacar(DecisaoLuta dec, ResultadoLuta r)
        {
            if (r == null) return dec;
            eu.Pendente = r; dec.tipo = TipoDecisao.Atacar; dec.resultado = r; dec.espera = 0f; return dec;   // começa em PonteLuta.ComecouGolpe
        }

        /// <summary>Pausa em guarda depois do golpe (LUT-19: depois de acertar respira e mede; errou, tenta logo).</summary>
        public float PausaDepoisDoGolpe(bool acertou)
        {
            float m = RitmoLuta.MultPausaIA;   // 03/11 RitmoLuta
            if (!acertou) return Random.Range(pausaDepoisDeErrar.x, pausaDepoisDeErrar.y) * m;
            // Brabo/Chefe às vezes emendam o combo (LUT-06: ramos da IA a partir de 0,3–0,5 s)
            if (perfil != PerfilBriga.Normal && perfil != PerfilBriga.Covarde && Random.value < 0.5f) return Random.Range(0.35f, 0.6f) * m;
            return Random.Range(pausaDepoisDeAcertar.x, pausaDepoisDeAcertar.y) * m;
        }

        /// <summary>
        /// LUT-17: o golpe 'r' vai pegar em mim — bloqueio? Chute/joelhada: Tough_Block (bias 5) × Take_Hit (bias 1) = 83%
        /// para Brabo/Chefe (Normal: metade). Socos: chance do perfil × multDefesa baixo. Covarde nunca bloqueia.
        /// </summary>
        public bool DecidirBloqueio(LutadorGTA atacante, ResultadoLuta r)
        {
            if (perfil == PerfilBriga.Covarde || eu.Vida.SemEstamina || eu.Vida.Atordoado || r == null) return false;
            if (atacante != null)
            {
                var c = eu.Contexto(BotaoLuta.Nenhum, EstadoBotao.Apertado, atacante);
                c.oponenteChutando = TabelaAcoesLuta.EhChute(r.clipe); c.oponenteGolpeando = true; c.tempoOponente = 0f;
                if (c.oponenteChutando)
                {
                    var a = SeletorDeAcao.Escolher(eu.Tabela, c, Random.value);   // IA_BloqueioChute (5) × IA_LevarChute (1)
                    bool bloq = a != null && a.nome == "IA_BloqueioChute";
                    return perfil == PerfilBriga.Normal ? bloq && Random.value < 0.5f : bloq;
                }
            }
            float ch = perfil == PerfilBriga.Chefe ? chanceBloqueioSocoChefe : perfil == PerfilBriga.Brabo ? chanceBloqueioSocoBrabo : chanceBloqueioSocoNormal;
            return Random.value < ch;
        }

        string Fala(string tipo)
        {
            var v = GetComponent<PipaVerse.VidaNpc>();
            if (v == null || v.ficha == null || v.ficha.falas == null) return null;
            var lista = tipo == "ameacar" ? v.ficha.falas.ameacar : tipo == "xingar" ? v.ficha.falas.xingar : v.ficha.falas.reclamar;
            return lista != null && lista.Length > 0 ? lista[Random.Range(0, lista.Length)] : null;
        }

        /// <summary>Esquecer a briga (o RevideNpc desistiu).</summary>
        public void Zerar() { levouGolpe = false; golpesLevados = 0; QuerFugir = false; }
    }

    static class ExtVida
    {
        public static float Coragem01(this VidaLuta v) => v != null ? Mathf.InverseLerp(1f, 5f, v.coragem) : 0.5f;
    }
}
