using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>Tudo que as condições de uma AcaoLuta testam (preenchido pelo LutadorGTA a cada pedido). LUT-01.</summary>
    public struct ContextoLuta
    {
        public FiltroLutador quem;            // Jogador ou IA
        public BotaoLuta botao;               // botão do pedido (Nenhum = só ações sem botão)
        public EstadoBotao estadoBotao;
        public bool emLuta;                   // em guarda/travado (Type Melee) ou andando (FromOnFoot)
        public bool neutro;                   // AvailableFromIdle
        public bool bloqueando;
        public bool acabouDeAcertar;          // MustHaveJustStruckSomething
        public string acaoLiberadaPorRamo;    // LUT-06: ramo aberto do resultado atual (nome da ação)
        public float vida01;                  // própria vida 0–1
        public float multAtaque, multDefesa;
        public ClasseArma arma;
        public bool correndo;
        public bool travado;                  // LUT-03: +10 de prioridade
        // alvo
        public bool temAlvo;
        public float distancia, angulo, altura;
        public string resultadoOponente; public bool oponenteChutando, oponenteGolpeando;
        public float tempoOponente;           // s dentro da animação do oponente (OpponentAnimTime)
        public bool alvoCaido, alvoFugindo, alvoDeCostas, alvoAtordoado, alvoMachucado, alvoArmado;
    }

    /// <summary>
    /// LUT-01: filtra as ações cujas condições passam e escolhe a de maior Priority; empate sorteia pelo Bias.
    /// Sem alocação por chamada (lista reutilizada). Testável sem cena: só depende da tabela e do contexto.
    /// </summary>
    public static class SeletorDeAcao
    {
        public const int BONUS_TRAVA = 10;   // LUT-03: bloco "HIGHER PRIORITY LOCKON" (P22–26 em vez de 10–17)
        static readonly List<AcaoLuta> empatadas = new List<AcaoLuta>(8);

        public static bool Passa(AcaoLuta a, in ContextoLuta c)
        {
            if (a == null || !a.habilitada) return false;
            if (a.filtro != FiltroLutador.Todos && a.filtro != c.quem) return false;
            if (a.tipo == TipoAcao.APe && c.emLuta && !a.exigeCorrendo && a.arma != ClasseArma.ArmaDeFogo) return false;
            if (a.tipo == TipoAcao.Reacao) return false;   // reações são escolhidas pela vítima (ReacaoGolpe)
            // botão: ações sem botão só entram pelo pedido sem botão ou por ramo de combo
            bool porRamo = !string.IsNullOrEmpty(c.acaoLiberadaPorRamo) && c.acaoLiberadaPorRamo == a.nome;
            if (!porRamo)
            {
                if (a.botao != BotaoLuta.Nenhum && a.botao != c.botao && a.botaoOu != c.botao) return false;
                if (a.botao == BotaoLuta.Nenhum && c.botao != BotaoLuta.Nenhum) return false;
                if (a.botao != BotaoLuta.Nenhum && a.estadoBotao != c.estadoBotao && !(a.estadoBotao == EstadoBotao.Apertado && c.estadoBotao == EstadoBotao.Segurado && a.botao != BotaoLuta.Bloquear)) return false;
                if (!a.disponivelDoNeutro) return false;   // gancho/uppercut/contra: só por ramo
            }
            if (a.exigeAcertoAnterior && !c.acabouDeAcertar) return false;
            if (a.exigeBloqueando && !c.bloqueando) return false;
            if (c.vida01 < a.faixaVida.x || c.vida01 > a.faixaVida.y) return false;
            if (c.multAtaque < a.faixaMultAtaque.x || c.multAtaque > a.faixaMultAtaque.y) return false;
            if (c.multDefesa < a.faixaMultDefesa.x || c.multDefesa > a.faixaMultDefesa.y) return false;
            if (a.arma != ClasseArma.Qualquer && a.arma != c.arma && !(a.arma == ClasseArma.Punhos && a.botao == BotaoLuta.Bloquear)) return false;
            if (a.exigeCorrendo && !c.correndo) return false;
            if (a.exigeTrava && !c.travado) return false;
            if (a.exigeAlvo || a.exigeAlvoCaido || a.exigeAlvoFugindo || !string.IsNullOrEmpty(a.resultadoOponente))
            {
                if (!c.temAlvo) return false;
                if (c.distancia < a.faixaDistancia.x || c.distancia > a.faixaDistancia.y) return false;
                if (c.angulo < a.faixaAngulo.x || c.angulo > a.faixaAngulo.y) return false;
                if (c.altura < a.faixaAltura.x || c.altura > a.faixaAltura.y) return false;
            }
            if (!string.IsNullOrEmpty(a.resultadoOponente))
            {
                bool ok = a.resultadoOponente == "*golpe*" ? c.oponenteGolpeando
                        : a.resultadoOponente == "*chute*" ? c.oponenteChutando
                        : a.resultadoOponente == c.resultadoOponente;
                if (!ok) return false;
                if (c.tempoOponente < a.tempoOponente.x || c.tempoOponente > a.tempoOponente.y) return false;
            }
            if (a.exigeAlvoCaido && !c.alvoCaido) return false;
            if (!a.exigeAlvoCaido && a.exigeAlvo && c.alvoCaido) return false;   // golpe em pé não pega quem está no chão (LUT-14)
            if (a.exigeAlvoFugindo && !c.alvoFugindo) return false;
            if (a.exigeAlvoDeCostas && !c.alvoDeCostas) return false;
            if (a.exigeAlvoAtordoado && !c.alvoAtordoado) return false;
            if (a.exigeAlvoMachucado && !c.alvoMachucado) return false;
            if (a.exigeAlvoInteiro && c.alvoMachucado) return false;
            if (a.exigeAlvoArmado && !c.alvoArmado) return false;
            return true;
        }

        /// <summary>Melhor ação para o contexto (null = nenhuma). 'sorteio' em [0,1) — passe Random.value; fixo nos testes.</summary>
        public static AcaoLuta Escolher(TabelaAcoesLuta tabela, in ContextoLuta c, float sorteio)
        {
            if (tabela == null) return null;
            empatadas.Clear();
            int melhor = int.MinValue;
            var lista = tabela.acoes;
            for (int i = 0; i < lista.Count; i++)
            {
                var a = lista[i];
                if (!Passa(a, c)) continue;
                int p = a.prioridade + (c.travado && a.exigeAlvo ? BONUS_TRAVA : 0);
                if (p > melhor) { melhor = p; empatadas.Clear(); empatadas.Add(a); }
                else if (p == melhor) empatadas.Add(a);
            }
            if (empatadas.Count == 0) return null;
            if (empatadas.Count == 1) return empatadas[0];
            float soma = 0f; for (int i = 0; i < empatadas.Count; i++) soma += Mathf.Max(0f, empatadas[i].bias);
            float r = Mathf.Clamp01(sorteio) * soma;
            for (int i = 0; i < empatadas.Count; i++) { r -= Mathf.Max(0f, empatadas[i].bias); if (r < 0f) return empatadas[i]; }
            return empatadas[empatadas.Count - 1];
        }
    }
}
