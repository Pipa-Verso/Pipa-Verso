using System;
using Newtonsoft.Json;

namespace PipaVerse.Online
{
    /// <summary>
    /// Endereço e ajustes do servidor. No jogo vem de <c>Resources/Online/servidor.json</c> (OnlineJogo.CarregarConfig).
    /// A server_key vai no jogo (ela só abre a porta de login; não dá poder nenhum). A http_key e os segredos do
    /// servidor NUNCA entram aqui.
    /// </summary>
    [Serializable]
    public sealed class ConfigServidor
    {
        /// <summary>Raiz do Nakama, ex.: https://api.pipa-verso.com (sem barra no fim).</summary>
        public string url = "";
        /// <summary>server_key do Nakama (login com Basic).</summary>
        public string serverKey = "";
        /// <summary>Tempo máximo de cada tentativa.</summary>
        public int timeoutSegundos = 10;
        /// <summary>Tentativas por pedido quando a falha é de rede (1 = não repete).</summary>
        public int tentativas = 3;
        /// <summary>Espera antes da 2ª tentativa; dobra a cada nova tentativa.</summary>
        public int esperaInicialMs = 500;
        /// <summary>Renova o token quando faltar menos que isto para vencer (o token vale 2 h no servidor).</summary>
        public int margemRenovacaoSegundos = 300;

        /// <summary>Raiz sem barra no fim.</summary>
        public string UrlBase => (url ?? "").Trim().TrimEnd('/');

        /// <summary>Lê e confere a configuração. Lança <see cref="ArgumentException"/> se faltar algo.</summary>
        public static ConfigServidor DeJson(string json)
        {
            var c = JsonConvert.DeserializeObject<ConfigServidor>(json ?? "") ?? throw new ArgumentException("servidor.json vazio");
            c.Conferir();
            return c;
        }

        /// <summary>Confere os campos (url http/https, chave presente, números positivos).</summary>
        public void Conferir()
        {
            if (!Uri.TryCreate(UrlBase, UriKind.Absolute, out var u) || (u.Scheme != "https" && u.Scheme != "http"))
                throw new ArgumentException("servidor.json: url inválida");
            if (string.IsNullOrWhiteSpace(serverKey)) throw new ArgumentException("servidor.json: serverKey vazia");
            if (timeoutSegundos < 1) timeoutSegundos = 10;
            if (tentativas < 1) tentativas = 1;
            if (esperaInicialMs < 0) esperaInicialMs = 0;
            if (margemRenovacaoSegundos < 0) margemRenovacaoSegundos = 0;
        }
    }
}
