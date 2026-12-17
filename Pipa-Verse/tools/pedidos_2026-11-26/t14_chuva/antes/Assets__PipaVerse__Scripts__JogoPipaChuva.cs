using PipaVerse.GTA4;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Chuva — ETAPA 5 (19/10/2026, regras do Eduardo): pipa e vento na chuva.
    ///  • Empinar na chuva é PERMITIDO, mas só com pipa impermeável (MaterialPipa Plastico/Tecido, da Reelo Pipas).
    ///  • Pipa de papel não sai chovendo (aviso no toast do HUD). Se começa a chover com ela no ar, o papel encharca: perde a
    ///    sustentação e pesa com a água (Pipa.sustentacao / Pipa.massaAgua) — a física de sempre faz ela descer e cair.
    ///  • O vento fica mais forte e rajado na chuva e mais ainda na tempestade (Vento.multChuva / Vento.rajadasChuva), com
    ///    trancos de vento de tempos em tempos. O mesmo vento move a pipa, a rabiola, a biruta, o "Vento x m/s" do HUD e a
    ///    inclinação das gotas (JogoClima.VentoAqui).
    ///  • Pipa impermeável na chuva: a forma não muda; só um brilho molhado leve na vela (Pipa.Molhar).
    /// Todos os números ficam no ConfigChuva (Resources/Clima/ConfigChuva), cabeçalho "Pipa e vento (etapa 5)".
    /// Em missão/cena (BloqueiaChuva) a chuva não vale para a pipa nem para o vento: as missões de pipa seguem iguais.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Chuva suavizada que manda no vento (0–1).</summary>
        float chuvaVento;
        /// <summary>Tranco de vento (rajada forte) em curso.</summary>
        float rajadaInicio, rajadaDuracao, rajadaForca, proximaRajada = -1f;
        /// <summary>Papel encharcado (0 seco … 1 encharcado) e umidade da vela impermeável (só visual).</summary>
        float papelMolhado, umidadeVela;
        bool avisouMolhando, avisouCaiu;
        EstadoPipa estadoPipaChuva;

        static ConfigChuva CfgChuva => ChuvaClima.Config != null ? ChuvaClima.Config : ConfigChuva.Carregar();

        /// <summary>Chuva (0–1) que vale para a pipa e o vento. Em missão/cena vale 0 (a chuva está parando e a missão segue igual).</summary>
        float ChuvaParaPipa => BloqueiaChuva ? 0f : ClimaHorario.Chuva;

        /// <summary>Está chovendo o bastante para a pipa de papel não subir.</summary>
        public bool ChovendoParaPipa => ChuvaParaPipa > CfgChuva.limiarChuvaPipa;

        /// <summary>Pipa equipada aguenta chuva (plástico ou tecido).</summary>
        bool PipaImpermeavel => pipa != null && pipa.MaterialAtual.Impermeavel();

        /// <summary>Confere a chuva antes de soltar (chamado pelo PodeSoltarPipa): papel chovendo não sai, e o aviso explica.</summary>
        bool PodeSoltarNaChuva()
        {
            if (!ChovendoParaPipa || PipaImpermeavel) return true;
            hud.Toast(CfgChuva.avisoNaoSobe, "ruim", CfgChuva.duracaoAviso);
            return false;
        }

        /// <summary>A cada quadro, antes do passo fixo: vento da chuva, papel molhando/secando e brilho da vela impermeável.</summary>
        void AtualizarPipaChuva(float dt)
        {
            if (pipa == null || hud == null) return;
            var c = CfgChuva;
            float chuva = ChuvaParaPipa;
            AtualizarVentoChuva(c, chuva, dt);

            bool chovendo = chuva > c.limiarChuvaPipa;
            bool imperm = PipaImpermeavel;
            bool naChuva = chovendo && pipa.InWorld;   // na mochila (guardada) a pipa não molha

            // ---------------- papel: encharca na chuva (garoa demora mais), seca devagar sem chuva
            if (imperm) papelMolhado = 0f;
            else if (naChuva) papelMolhado = Mathf.Min(1f, papelMolhado + dt * chuva / Mathf.Max(0.1f, c.tempoEncharcarPapel));
            else papelMolhado = Mathf.Max(0f, papelMolhado - dt / Mathf.Max(0.1f, c.tempoSecarPapel));
            float k = Mathf.SmoothStep(0f, 1f, papelMolhado);
            pipa.sustentacao = Mathf.Lerp(1f, c.sustentacaoPapelEncharcado, k);
            pipa.massaAgua = pipa.mass * c.pesoAguaPapel * k;

            // ---------------- impermeável: só brilho molhado (a forma não muda)
            float alvoUmidade = imperm && naChuva ? 1f : 0f;
            float tempo = alvoUmidade > umidadeVela ? c.tempoMolharVela : c.tempoSecarVela;
            umidadeVela = Mathf.MoveTowards(umidadeVela, alvoUmidade, dt / Mathf.Max(0.1f, tempo));
            pipa.Molhar(imperm ? umidadeVela : 0f, c.brilhoMolhado);

            // ---------------- avisos (toast do HUD, o mesmo dos outros avisos de pipa)
            if (!chovendo) { avisouMolhando = false; avisouCaiu = false; }
            else if (!imperm && pipa.Active)
            {
                if (!avisouMolhando) { avisouMolhando = true; hud.Toast(c.avisoMolhando, "ruim", c.duracaoAviso); }
                if (!avisouCaiu && papelMolhado >= c.molhadoParaAvisoQueda && pipa.state == EstadoPipa.Caida && estadoPipaChuva != EstadoPipa.Caida)
                { avisouCaiu = true; hud.Toast(c.avisoCaiu, "ruim", c.duracaoAviso); }
            }
            estadoPipaChuva = pipa.state;
        }

        /// <summary>Vento mais forte e rajado com a chuva (garoa → chuva → tempestade) e trancos de vento de tempos em tempos.</summary>
        void AtualizarVentoChuva(ConfigChuva c, float chuva, float dt)
        {
            chuvaVento = Mathf.MoveTowards(chuvaVento, chuva, dt / Mathf.Max(0.1f, c.transicaoVento));
            float x = chuvaVento;
            if (x <= 0.0001f)
            {
                vento.multChuva = 1f; vento.rajadasChuva = 0f; proximaRajada = -1f; rajadaDuracao = 0f;
                return;
            }
            float lt = Mathf.Clamp(c.limiarTempestade, 0.05f, 0.99f);
            float mult, raj, forte;
            if (x <= lt)
            {
                float u = x / lt;
                mult = Mathf.Lerp(1f, c.ventoChuva, u); raj = Mathf.Lerp(0f, c.rajadasChuva, u); forte = Mathf.Lerp(0f, c.trancoChuva, u);
            }
            else
            {
                float u = Mathf.Clamp01((x - lt) / (1f - lt));
                mult = Mathf.Lerp(c.ventoChuva, c.ventoTempestade, u); raj = Mathf.Lerp(c.rajadasChuva, c.rajadasTempestade, u); forte = Mathf.Lerp(c.trancoChuva, c.trancoTempestade, u);
            }

            // tranco: o vento sobe e desce em meia senoide (sem salto), na força sorteada
            float agora = Time.time;
            if (proximaRajada < 0f) proximaRajada = agora + Random.Range(c.intervaloTranco.x, c.intervaloTranco.y);
            if (agora >= proximaRajada)
            {
                rajadaInicio = agora;
                rajadaDuracao = Mathf.Max(0.1f, Random.Range(c.duracaoTranco.x, c.duracaoTranco.y));
                rajadaForca = Random.Range(c.forcaTranco.x, c.forcaTranco.y);
                proximaRajada = agora + rajadaDuracao + Random.Range(c.intervaloTranco.x, c.intervaloTranco.y);
            }
            float tr = rajadaDuracao > 0f ? (agora - rajadaInicio) / rajadaDuracao : 1f;
            float tranco = tr >= 0f && tr < 1f ? forte * rajadaForca * Mathf.Sin(Mathf.PI * tr) : 0f;

            vento.multChuva = mult * (1f + tranco);
            vento.rajadasChuva = raj;
        }
    }
}
