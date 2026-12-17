using UnityEngine;

namespace PipaVerse.Online
{
    /// <summary>Guarda a sessão no PlayerPrefs (chave <see cref="SessaoOnline.ChavePadrao"/>). Chamar do thread principal.</summary>
    public sealed class ArmazenamentoPlayerPrefs : IArmazenamentoSessao
    {
        public string Ler(string chave) => PlayerPrefs.HasKey(chave) ? PlayerPrefs.GetString(chave) : null;

        public void Gravar(string chave, string valor)
        {
            PlayerPrefs.SetString(chave, valor ?? "");
            PlayerPrefs.Save();
        }

        public void Apagar(string chave)
        {
            PlayerPrefs.DeleteKey(chave);
            PlayerPrefs.Save();
        }
    }
}
