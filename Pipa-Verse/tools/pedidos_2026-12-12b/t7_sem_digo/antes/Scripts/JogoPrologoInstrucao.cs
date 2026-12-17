using PipaVerse.UI;

namespace PipaVerse
{
    /// <summary>
    /// 29/10/2026 (Eduardo, item 2): no começo do Prólogo, a instrução de qual tecla/botão segue o enredo (PC: E; controle: A;
    /// celular: Continuar). Some quando o jogador usa a tecla pela 1ª vez (<see cref="InstrucaoEnredo"/>).
    /// </summary>
    public partial class Jogo
    {
        InstrucaoEnredo instrucaoEnredo;

        void MostrarInstrucaoEnredo()
        {
            if (instrucaoEnredo == null)
            {
                instrucaoEnredo = gameObject.AddComponent<InstrucaoEnredo>();
                instrucaoEnredo.Configurar(hud.canvas, entrada);
            }
            instrucaoEnredo.Mostrar(NoQuartoDoPrologo);
        }

        /// <summary>
        /// 29/10/2026: o cartão só vale dentro do quarto do Prólogo. Se o jogador sair dele por qualquer caminho (teleporte de
        /// teste, Continuar no meio do Prólogo, fim do Prólogo), some de vez e não volta.
        /// </summary>
        bool NoQuartoDoPrologo()
        {
            if (!emPrologo || salaPrologo == null || !salaPrologo.gameObject.activeInHierarchy || jogador == null) return false;
            var e = salaPrologo.Find("entrada");   // onde o jogador nasce no quarto (EntrarSalaPrologo)
            var d = jogador.transform.position - (e != null ? e.position : salaPrologo.position); d.y = 0f;
            return d.sqrMagnitude < 12f * 12f;   // o quarto tem poucos metros: 12 m da entrada já é fora dele
        }
    }
}
