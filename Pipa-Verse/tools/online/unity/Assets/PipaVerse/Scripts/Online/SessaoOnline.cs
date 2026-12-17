using System;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace PipaVerse.Online
{
    /// <summary>
    /// Sessão do jogador no Nakama: token (vale 2 h) e refresh token (vale 30 dias). Guardada no armazenamento
    /// (PlayerPrefs no jogo) na chave <see cref="ChavePadrao"/>, carregada ao abrir e apagada ao sair.
    /// A senha NUNCA é guardada.
    /// </summary>
    [Serializable]
    public sealed class SessaoOnline
    {
        /// <summary>Chave do PlayerPrefs.</summary>
        public const string ChavePadrao = "pipaverse.online.sessao";

        public int versao = 1;
        public string token = "";
        public string refreshToken = "";
        /// <summary>Id da conta no Nakama (uid do token).</summary>
        public string userId = "";
        /// <summary>Username da conta (usn do token).</summary>
        public string apelido = "";
        /// <summary>Quando o token vence (segundos Unix, relógio do servidor).</summary>
        public long expira;
        /// <summary>Quando o refresh token vence (segundos Unix).</summary>
        public long refreshExpira;

        /// <summary>Monta a sessão a partir dos dois tokens que o Nakama devolve.</summary>
        public static SessaoOnline DeTokens(string token, string refreshToken)
        {
            if (string.IsNullOrEmpty(token)) throw new ArgumentException("token vazio");
            var p = LerCarga(token);
            var s = new SessaoOnline
            {
                token = token,
                refreshToken = refreshToken ?? "",
                userId = (string)p["uid"] ?? "",
                apelido = (string)p["usn"] ?? "",
                expira = (long?)p["exp"] ?? 0,
            };
            if (!string.IsNullOrEmpty(refreshToken)) s.refreshExpira = (long?)LerCarga(refreshToken)["exp"] ?? 0;
            return s;
        }

        /// <summary>Falta menos que a margem para o token vencer (ou já venceu)?</summary>
        public bool PrecisaRenovar(DateTimeOffset agora, TimeSpan margem)
        {
            return agora.ToUnixTimeSeconds() + (long)margem.TotalSeconds >= expira;
        }

        /// <summary>O refresh token venceu (aí só entrando de novo com e-mail e senha)?</summary>
        public bool RefreshVencido(DateTimeOffset agora)
        {
            return string.IsNullOrEmpty(refreshToken) || agora.ToUnixTimeSeconds() >= refreshExpira;
        }

        public void Guardar(IArmazenamentoSessao armazenamento, string chave = ChavePadrao)
        {
            armazenamento.Gravar(chave, JsonConvert.SerializeObject(this));
        }

        /// <summary>Sessão guardada, ou null se não houver ou estiver ilegível (aí é apagada).</summary>
        public static SessaoOnline Carregar(IArmazenamentoSessao armazenamento, string chave = ChavePadrao)
        {
            var txt = armazenamento.Ler(chave);
            if (string.IsNullOrEmpty(txt)) return null;
            try
            {
                var s = JsonConvert.DeserializeObject<SessaoOnline>(txt);
                if (s != null && !string.IsNullOrEmpty(s.token) && !string.IsNullOrEmpty(s.refreshToken)) return s;
            }
            catch (JsonException) { }
            armazenamento.Apagar(chave);
            return null;
        }

        public static void Apagar(IArmazenamentoSessao armazenamento, string chave = ChavePadrao)
        {
            armazenamento.Apagar(chave);
        }

        /// <summary>Carga (meio) de um JWT, sem conferir assinatura — quem confere é o servidor.</summary>
        static JObject LerCarga(string jwt)
        {
            var partes = jwt.Split('.');
            if (partes.Length < 2) throw new ArgumentException("token em formato inesperado");
            var b = partes[1].Replace('-', '+').Replace('_', '/');
            switch (b.Length % 4) { case 2: b += "=="; break; case 3: b += "="; break; }
            return JObject.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(b)));
        }
    }
}
