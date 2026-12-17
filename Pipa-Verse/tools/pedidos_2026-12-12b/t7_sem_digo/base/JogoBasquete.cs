using PipaVerse.Historia;

namespace PipaVerse
{
    /// <summary>
    /// Esportes com os moradores (16/10/2026): basquete na quadra da Praça do Vento (<see cref="Basquete"/>, painel 3×3/2×2/1×1/treino/
    /// assistir) e a pelada do campinho da Vila (FutebolPES.PeladaPES, painel "Jogar com eles"/"Só assistir"). Os painéis usam o mesmo
    /// EscolhaUI da história (visual Pipaverso) e os avisos a HUD.
    /// </summary>
    public partial class Jogo
    {
        Basquete basquete;
        bool BasqueteControla => basquete != null && basquete.Controla;
        bool EsporteControla => EsporteTeclas.Ocupadas || BasqueteControla;
        string DicaEsporte => BasqueteControla ? basquete.Dica : (FutebolPES.PeladaPES.Instancia != null ? FutebolPES.PeladaPES.Instancia.Dica : "");

        void Perguntar(string quem, string pergunta, string[] respostas, System.Action<int> ao)
        {
            if (hud == null) return;
            var esc = GetComponent<EscolhaUI>();
            if (esc == null) { esc = gameObject.AddComponent<EscolhaUI>(); esc.Configurar(hud.canvas, entrada); }
            esc.Perguntar(quem, pergunta, respostas, ao);
        }

        /// <summary>Liga os painéis de escolha e os avisos dos esportes à HUD (chamado na montagem do jogador; a HUD vem depois).</summary>
        void LigarBasquete()
        {
            if (basquete != null)
            {
                basquete.Perguntar = (p, r, ao) => Perguntar("Quadra", p, r, ao);
                basquete.Avisar = (texto, tipo) => { if (hud != null) hud.Toast(texto, tipo); };
            }
            FutebolPES.PeladaPES.Perguntar = (p, r, ao) => Perguntar("Campinho", p, r, ao);
            FutebolPES.PeladaPES.Avisar = (texto, tipo) => { if (hud != null) hud.Toast(texto, tipo); };
            FutebolPES.PeladaPES.CancelarPergunta = () => { var esc = GetComponent<EscolhaUI>(); if (esc != null) esc.Cancelar(); };
        }
    }
}
