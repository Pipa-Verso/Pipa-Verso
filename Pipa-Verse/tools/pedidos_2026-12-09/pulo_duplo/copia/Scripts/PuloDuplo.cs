namespace PipaVerse
{
    /// <summary>
    /// 09/12/2026 (Eduardo: "apertar duas vezes no espaço vai dar um pulo duplo e só abre o planador quando no segundo aperto do space
    /// ficar segurando a tecla"): regra do Espaço no ar, sem Unity (testável). O 2º toque no ar dá o pulo duplo (um por pulo; volta ao
    /// tocar o chão); se o Espaço desse 2º toque continuar apertado por <see cref="esperaPlanador"/> s, abre o planador. Soltou antes,
    /// fica só o pulo duplo. A queda de alto continua abrindo o planador sozinha (Planador), fora desta regra.
    /// </summary>
    public class PuloDuplo
    {
        public enum Acao { Nada, PuloDuplo, Planador }

        /// <summary>Tempo (s) com o Espaço do 2º toque apertado para abrir o planador.</summary>
        public float esperaPlanador = 0.25f;

        bool usado;
        float segurando = -1f;

        /// <summary>Já deu o pulo duplo neste pulo (só volta a valer no chão).</summary>
        public bool Usado => usado;

        /// <summary>No chão: o pulo duplo volta a valer.</summary>
        public void NoChao() { usado = false; segurando = -1f; }

        /// <summary>Esquece o Espaço segurado (fala, escalada, planador já aberto); o pulo duplo gasto continua gasto até o chão.</summary>
        public void Cancelar() { segurando = -1f; }

        /// <summary>
        /// Um passo no ar. <paramref name="desceu"/> = Espaço desceu neste passo; <paramref name="segurado"/> = Espaço apertado agora;
        /// <paramref name="alturaOk"/> = longe o bastante do chão para o 2º pulo; <paramref name="podeAbrir"/> = o planador pode abrir.
        /// </summary>
        public Acao PassoNoAr(bool desceu, bool segurado, bool alturaOk, bool podeAbrir, float dt)
        {
            if (desceu && !usado && alturaOk)
            {
                usado = true;
                segurando = podeAbrir ? 0f : -1f;
                return Acao.PuloDuplo;
            }
            if (segurando >= 0f)
            {
                if (!segurado || !podeAbrir) { segurando = -1f; return Acao.Nada; }
                segurando += dt;
                if (segurando >= esperaPlanador) { segurando = -1f; return Acao.Planador; }
            }
            return Acao.Nada;
        }
    }
}
