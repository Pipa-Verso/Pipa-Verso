using PipaVerse.UI;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>Gatilho da dica "correr" (bloco "correr" de Resources/Hud/dicas_controle.json).</summary>
    [System.Serializable]
    public class ConfigDicaCorrer
    {
        /// <summary>Segundos andando a pé, sem correr, até a dica aparecer.</summary>
        public float segundosAndandoAntes = 4f;
        /// <summary>Velocidade (m/s) a partir da qual o jogador conta como andando.</summary>
        public float velocidadeMinimaAndando = 0.8f;
        /// <summary>Correndo = Shift/LB segurado E velocidade acima de Jogador.andar + esta folga (m/s).</summary>
        public float folgaAcimaDoAndarParaContarCorrida = 0.5f;
        /// <summary>Segundos seguidos correndo para contar como aprendido.</summary>
        public float segundosCorrendoParaAprender = 0.5f;
    }

    /// <summary>Raiz do arquivo só com o bloco "correr" (o resto é do DicaControle).</summary>
    [System.Serializable]
    public class ArquivoDicaCorrer { public ConfigDicaCorrer correr = new ConfigDicaCorrer(); }

    /// <summary>
    /// 11/11/2026 (Eduardo: andando na calçada não há nada dizendo como correr) — dica "Segure Shift para correr" (LB/L3 no
    /// controle, analógico na borda no toque; a tecla real está em Entrada.Ler). Aparece depois de alguns segundos andando a pé
    /// sem correr, no rodapé do HUD (<see cref="DicaControle"/>), e some de vez na 1ª corrida de verdade — que fica guardada no
    /// save como o item-flag "dica_aprendida_correr" (mesmo padrão de "ja_soltou_pipa"). Quem corre sozinho antes da dica
    /// também aprende (a dica nem aparece). Sem aprender, volta no máximo vezesPorSessao vezes por sessão.
    /// O <see cref="dicaControle"/> é genérico: outras dicas usam <c>dicaControle.Pedir(id)</c> / <c>Aprendeu(id)</c>.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Prefixo dos itens-flag do save que guardam as dicas de controle já aprendidas.</summary>
        public const string PREFIXO_DICA_APRENDIDA = "dica_aprendida_";
        const string DICA_CORRER = "correr";

        DicaControle dicaControle;
        ConfigDicaCorrer cfgDicaCorrer;
        EscadaMaoControle escadaMaoDica;
        float dicaCorrerAndando, dicaCorrerCorrendo;
        bool dicaCorrerAprendida;

        /// <summary>Sistema de dicas de controle (cria na 1ª chamada, já ligado ao save e aos bloqueios do jogo).</summary>
        DicaControle DicasDeControle()
        {
            if (dicaControle != null || hud == null || hud.canvas == null) return dicaControle;
            dicaControle = gameObject.AddComponent<DicaControle>();
            dicaControle.Configurar(hud.canvas, entrada);
            dicaControle.bloqueio = DicaControleBloqueada;
            dicaControle.jaAprendida = id => estado != null && estado.Tem(PREFIXO_DICA_APRENDIDA + id);
            dicaControle.marcarAprendida = id => { if (estado != null && !estado.Tem(PREFIXO_DICA_APRENDIDA + id)) estado.Adicionar(PREFIXO_DICA_APRENDIDA + id); };   // Adicionar já grava (respeita SemGravar/SemGravarTeste)
            var ta = Resources.Load<TextAsset>("Hud/dicas_controle");
            try { cfgDicaCorrer = (ta != null ? JsonUtility.FromJson<ArquivoDicaCorrer>(ta.text)?.correr : null) ?? new ConfigDicaCorrer(); }
            catch (System.Exception e) { Debug.LogWarning("[DicaCorrer] config: " + e.Message); cfgDicaCorrer = new ConfigDicaCorrer(); }
            return dicaControle;
        }

        /// <summary>Nenhuma dica de controle na tela: fala, cutscene/cena da história, mapa, bag, texto, transição, menus.</summary>
        bool DicaControleBloqueada()
        {
            if (tela != TelaDemo.Jogo || emTransicao || guardaRoupaAberto) return true;
            if (!entrada.pointerLocked && !entrada.touchMode) return true;   // cartão "Clique para jogar" na tela
            if (dialogo != null && dialogo.Ativo) return true;
            if (Historia.EscolhaUI.AlgumaAtiva) return true;   // 12/11/2026: pergunta da campanha na tela (a dica saía por cima dela)
            if (Historia.MotorHistoria.EmCena) return true;
            if (gps != null && gps.open) return true;
            if (inventario != null && inventario.Aberto) return true;
            if (campoTexto != null && campoTexto.Ativo) return true;
            if (instrucaoEnredo != null && instrucaoEnredo.Ativo) return true;
            return false;
        }

        /// <summary>A pé, livre para correr (fora de bike, skate, planador, água, escada de agarrar, pipa, loja, quadra e quarto).</summary>
        bool APeParaCorrer()
        {
            if (jogador == null || NoQuarto || SemPuloNoQuarto || DentroDeLoja || EsporteControla) return false;
            if (empinando || (pipa != null && pipa.InWorld)) return false;   // com a pipa no ar não se corre
            if ((pedalar != null && pedalar.Ativo) || (skate != null && skate.Ativo) || (planador != null && planador.Ativo)) return false;
            if (jogador.Nadando || jogador.Escalando) return false;
            if (escadaMaoDica == null) escadaMaoDica = jogador.GetComponent<EscadaMaoControle>();
            if (escadaMaoDica != null && escadaMaoDica.Ativo) return false;
            return true;
        }

        /// <summary>Chamado a cada quadro (Jogo.Update, depois do DemoQuadro).</summary>
        void AtualizarDicaCorrer(float dt)
        {
            if (dicaCorrerAprendida || tela != TelaDemo.Jogo || estado == null) return;
            var dicas = DicasDeControle();
            if (dicas == null) return;
            if (dicas.Aprendida(DICA_CORRER)) { dicaCorrerAprendida = true; return; }
            var c = cfgDicaCorrer;
            bool aPe = APeParaCorrer() && !DicaControleBloqueada();
            bool correndo = aPe && entrada.acoes.run && jogador.speed > jogador.andar + c.folgaAcimaDoAndarParaContarCorrida;
            dicaCorrerCorrendo = correndo ? dicaCorrerCorrendo + dt : 0f;
            if (dicaCorrerCorrendo >= c.segundosCorrendoParaAprender)
            {
                dicas.Aprendeu(DICA_CORRER);   // some na hora e vai para o save
                dicaCorrerAprendida = true;
                return;
            }
            bool andando = aPe && jogador.grounded && !entrada.acoes.run && jogador.speed >= c.velocidadeMinimaAndando;
            dicaCorrerAndando = andando ? dicaCorrerAndando + dt : 0f;
            if (dicaCorrerAndando >= c.segundosAndandoAntes)
            {
                dicaCorrerAndando = 0f;
                dicas.Pedir(DICA_CORRER, APeParaCorrer);   // montou na bike, entrou na água/loja…: a dica sai
            }
        }
    }
}
