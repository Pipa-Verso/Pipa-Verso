using System.Collections.Generic;

namespace PipaVerse.Online
{
    /// <summary>
    /// Onde a sessão fica guardada entre uma abertura do jogo e outra. No jogo é o PlayerPrefs
    /// (<c>ArmazenamentoPlayerPrefs</c>); nos testes, a memória.
    /// </summary>
    public interface IArmazenamentoSessao
    {
        /// <summary>Texto guardado na chave, ou null se não houver.</summary>
        string Ler(string chave);
        void Gravar(string chave, string valor);
        void Apagar(string chave);
    }

    /// <summary>Guarda só na memória (testes e ferramentas). Some quando o programa fecha.</summary>
    public sealed class ArmazenamentoNaMemoria : IArmazenamentoSessao
    {
        readonly Dictionary<string, string> valores = new Dictionary<string, string>();

        public string Ler(string chave) => valores.TryGetValue(chave, out var v) ? v : null;
        public void Gravar(string chave, string valor) => valores[chave] = valor;
        public void Apagar(string chave) => valores.Remove(chave);
    }
}
