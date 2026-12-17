using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 01/12/2026 (Eduardo, PipaVerse_Plano_Beta.html, "Modo História e Modo Online, separados", etapa 8): o modo escolhido no menu
    /// inicial (<see cref="Demo.MenuInicial"/>: botões "Modo História" e "Modo Online"). Lido por quem precisa: capítulos e
    /// MotorHistoria (JogoDemo), marcadores (JogoMarcadores), diárias (JogoDiarias, pelos marcadores), empinadores (Missao), save
    /// (EstadoDemo) e o Digo (Jogo).
    /// <list type="bullet">
    /// <item><b>História</b> (padrão): o jogo de hoje, sem nenhuma mudança.</item>
    /// <item><b>Online</b>: sem missão, cutscene ou marcador da história do Digo; só as diárias da Dona Cida; dos empinadores, só os
    /// soltos pelas ruas (os quatro grupos grandes não são criados); save próprio, que nunca grava por cima do save da história.</item>
    /// </list>
    /// Não é MonoBehaviour (classe estática): passa de cena em cena (menu leve → cidade) sozinho.
    /// </summary>
    public static class ModoJogo
    {
        public enum Tipo { Historia, Online }

        /// <summary>Modo da partida atual. O menu leve (TelaAbertura) volta para História toda vez que abre.</summary>
        public static Tipo Atual { get; set; } = Tipo.Historia;

        /// <summary>Partida no Modo História (o jogo de hoje).</summary>
        public static bool Historia => Atual == Tipo.Historia;

        /// <summary>Partida no Modo Online: toda mudança em relação ao jogo de hoje fica atrás disto.</summary>
        public static bool Online => Atual == Tipo.Online;

        /// <summary>Online: maior grupo de NPCs empinando juntos que pode existir (grupos maiores não são criados).</summary>
        public const int MAX_GRUPO_ONLINE = 3;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() => Atual = Tipo.Historia;   // Play sem recarregar o domínio

        /// <summary>
        /// Estado do Modo Online: sem a história, o mundo já é o "depois do Prólogo" (pipa e lojas liberadas, nenhuma missão salva).
        /// Só mexe no objeto da memória (quem grava é o EstadoDemo, na chave do online).
        /// </summary>
        public static void PrepararEstadoOnline(Demo.EstadoDemo e)
        {
            if (e == null) return;
            e.introConcluida = true;
            e.campanha ??= new global::PipaVerse.Historia.EstadoCampanha();
            e.campanha.prologoConcluido = true;
            e.campanha.tutorialBasico = true;
            e.campanha.missao = "";
        }
    }
}
