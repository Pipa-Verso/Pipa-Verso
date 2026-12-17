using System.Collections.Generic;
using PipaVerse.Historia;
using PipaVerse.UI;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (Eduardo, tarefa 1): logo na entrada da loja aparece o cartão que ensina a comprar (<see cref="InstrucaoLoja"/>).
    ///  · Reelo Pipas, Reelo Wear e Barbearia da Quebrada (11/11, aprovada): sala própria — entrou pela porta (<see cref="EntrarInterior"/>, interiorAtual), depois do
    ///    escurecimento;
    ///  · Reelo Bikes e Reelo Skate (3 de cada): loja de vitrine no mapa — o jogador está dentro (<see cref="LojaVitrineRodas.Dentro"/>).
    /// Some sozinho (tempo da config), quando a compra abre (inventário), ao sair da loja; fica escondido em pausa/fala/cena.
    /// Mostra sozinho nas primeiras N entradas de cada loja (contadas no save: itens "dica_loja_&lt;id&gt;_&lt;n&gt;", como o
    /// JA_SOLTOU_PIPA); dentro da loja a tecla de ajuda (H) mostra/esconde o cartão, fora dela o H continua sendo a ajuda de
    /// controles do HUD. Chamado todo quadro pelo <see cref="Atalhos"/>.
    /// </summary>
    public partial class Jogo
    {
        InstrucaoLoja instrucaoLoja;
        ConfigInstrucaoLoja cfgInstrucaoLoja;
        /// <summary>Loja onde o jogador estava no último quadro (null = fora).</summary>
        string lojaDicaAtual;
        /// <summary>Entrada contada, esperando o atraso da config para mostrar.</summary>
        string lojaDicaPendente;
        float lojaDicaQuando;
        readonly List<LojaVitrineRodas> vitrinesDica = new List<LojaVitrineRodas>();

        void AtualizarInstrucaoLoja()
        {
            if (cfgInstrucaoLoja == null) cfgInstrucaoLoja = ConfigInstrucaoLoja.Carregar();
            var cfg = cfgInstrucaoLoja;
            string loja = LojaComInstrucao();
            if (loja != null && cfg.De(loja) == null) loja = null;
            // troca de loja (ou saída) só depois do escurecimento da porta, para o cartão não aparecer no preto
            if (!emTransicao && loja != lojaDicaAtual)
            {
                lojaDicaAtual = loja;
                lojaDicaPendente = loja != null && VezesInstrucao(loja) < cfg.vezesPorLoja ? loja : null;
                lojaDicaQuando = Time.time + Mathf.Max(0f, cfg.atrasoAoEntrar);
                if (loja == null && instrucaoLoja != null) instrucaoLoja.Esconder();
            }
            if (inventario.Aberto || tela == TelaDemo.Criacao) lojaDicaPendente = null;   // já começou a comprar (ou sentou na barbearia) antes do cartão: não precisa
            if (lojaDicaPendente != null && Time.time >= lojaDicaQuando && tela == TelaDemo.Jogo && !dialogo.Ativo && !MotorHistoria.EmCena && !EscolhaUI.AlgumaAtiva)
            {
                estado.Adicionar($"dica_loja_{lojaDicaPendente}_{VezesInstrucao(lojaDicaPendente) + 1}");   // conta a entrada (e salva)
                CartaoInstrucaoLoja().Mostrar(lojaDicaPendente, true);
                lojaDicaPendente = null;
            }
            // H: dentro da loja (e fora da compra) mostra/esconde o cartão; no resto, a ajuda de controles de sempre
            if (lojaDicaAtual != null && tela == TelaDemo.Jogo && !inventario.Aberto && entrada.TeclaPressionada(cfg.teclaAjuda))
            {
                lojaDicaPendente = null;
                CartaoInstrucaoLoja().Alternar(lojaDicaAtual);
            }
            else if (entrada.TeclaPressionada(UnityEngine.InputSystem.Key.H)) hud.AlternarAjuda();
        }

        InstrucaoLoja CartaoInstrucaoLoja()
        {
            if (instrucaoLoja == null)
            {
                instrucaoLoja = gameObject.AddComponent<InstrucaoLoja>();
                instrucaoLoja.Configurar(hud.canvas, entrada, cfgInstrucaoLoja,
                    () => !inventario.Aberto && tela != TelaDemo.Criacao && lojaDicaAtual != null && lojaDicaAtual == instrucaoLoja.Loja,   // Criacao = painel da barbearia aberto
                    () => tela != TelaDemo.Jogo || dialogo.Ativo || MotorHistoria.EmCena || EscolhaUI.AlgumaAtiva);
            }
            return instrucaoLoja;
        }

        /// <summary>Quantas vezes o cartão desta loja já apareceu sozinho (save).</summary>
        int VezesInstrucao(string loja)
        {
            int n = 0;
            while (n < 99 && estado.Tem($"dica_loja_{loja}_{n + 1}")) n++;
            return n;
        }

        /// <summary>Id da loja em que o jogador está (sala da porta ou loja de vitrine), ou null.</summary>
        string LojaComInstrucao()
        {
            if (estado == null || !estado.introConcluida || jogador == null) return null;
            if (interiorAtual != null) return interiorAtual;   // pipas, roupas, barbearia, casa… (a config diz quais têm cartão)
            if (!LojaVitrineRodas.JogadorDentro) return null;   // barato: só procura as vitrines com o jogador dentro de alguma
            if (vitrinesDica.Count == 0) vitrinesDica.AddRange(FindObjectsByType<LojaVitrineRodas>(FindObjectsSortMode.None));
            var p = jogador.Posicao;
            foreach (var v in vitrinesDica)
            {
                if (v == null || !v.isActiveAndEnabled || !v.Dentro(p)) continue;
                if (v.name.StartsWith("loja_bikes_")) return "bicicletaria";
                if (v.name.StartsWith("loja_skate_")) return "skate";
            }
            return null;
        }
    }
}
