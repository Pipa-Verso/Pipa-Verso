using PipaVerse.Demo;
using PipaVerse.Historia;
using PipaVerse.UI;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 11/11/2026 (agente 3-perseguicao): o que a perseguição (<see cref="PerseguicaoPipas"/>, <see cref="CaesAtrasDoJogador"/>) precisa
    /// do Jogo, sem mexer nos arquivos dele: a pipa, o jogador, o HUD, o GPS, se o mundo está livre (fora do Prólogo, das missões e
    /// das cenas) e a regra da pipa perdida (a mesma do <c>AtualizarPipaCaida</c>: vai para a loja). Parcial do Jogo, não é outro
    /// MonoBehaviour.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>A pipa do jogador.</summary>
        public Pipa PipaDoJogador => pipa;
        /// <summary>O jogador.</summary>
        public Jogador JogadorAtual => jogador;
        /// <summary>HUD (avisos).</summary>
        public HudUI HudAtual => hud;
        /// <summary>GPS/mapa (alvo que anda: ícone + rota).</summary>
        public GpsMapa GpsAtual => gps;
        /// <summary>A missão do mundo vivo (molecada empinando).</summary>
        public Missao MissaoMundo => missao;
        /// <summary>Andando de bike agora.</summary>
        public bool JogadorDeBike => pedalar != null && pedalar.Ativo;
        /// <summary>Andando de skate agora.</summary>
        public bool JogadorDeSkate => skate != null && skate.Ativo;

        /// <summary>Mundo livre: jogo na tela, fora do Prólogo, de missão da história e de cena (a perseguição não atrapalha roteiro).</summary>
        public bool MundoLivrePerseguicao => tela == TelaDemo.Jogo && !emPrologo && !MotorHistoria.EmMissao && !MotorHistoria.EmCena
                                            && missao != null && missao.fase == Missao.Fase.Livre && estado != null;

        /// <summary>Cães atrás do jogador: jogo na tela, fora do Prólogo e de cena/diálogo (vale também durante missão, como na rua).</summary>
        public bool MundoLivreParaCaes => tela == TelaDemo.Jogo && !emPrologo && !MotorHistoria.EmCena && estado != null
                                          && (dialogo == null || !dialogo.Ativo);

        /// <summary>
        /// O ladrão sumiu com a pipa do jogador: a regra da pipa perdida que já existe (AtualizarPipaCaida) — a pipa equipada vai para a
        /// loja (de onde é recuperada), some do mundo e o jogo salva.
        /// </summary>
        public void PipaLevadaPeloLadrao(string quem)
        {
            if (estado == null || pipa == null) return;
            pipaCaida = false;
            // 02/12/2026 (item 07): no mundo livre a cortada já saiu do equipamento (pipa caída): vai para a loja ELA, nunca a equipada nova
            bool eraCaida = caidaNaMao != null;
            var caida = TirarCaidaDoLadrao();
            if (eraCaida) { if (caida != null && caida.local == "chao") Equip.MandarParaLoja(estado.equip, caida); }
            else Equip.MandarParaLoja(estado.equip, Equip.PipaEquipada(estado.equip));
            pipa.Sumir();
            estado.Salvar();
            AplicarPipaEquipada();
            hud.Toast($"{quem} sumiu com a sua pipa! Ela já está disponível na loja. Vá recuperá-la!", "ruim", 4.5f);
        }
    }
}
