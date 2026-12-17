using UnityEngine;

namespace PipaVerse.Online
{
    /// <summary>
    /// Ponto de entrada do online no jogo. Nada aqui roda sozinho: a conta só é montada na primeira vez que alguém
    /// lê <see cref="Conta"/> (o modo offline não toca em nada disto). Não é MonoBehaviour.
    ///
    /// Uso típico (de um MonoBehaviour, no thread principal):
    /// <code>
    /// if (!OnlineJogo.Conta.RetomarSessao()) { /* mostrar tela de login */ }
    /// try { var est = await OnlineJogo.Conta.Estado(); }
    /// catch (ErroOnline e) { aviso.text = e.MensagemJogador; if (e.Tipo == TipoErroOnline.SessaoVencida) { /* login */ } }
    /// </code>
    /// </summary>
    public static class OnlineJogo
    {
        /// <summary>Caminho em Resources do servidor.json (sem extensão).</summary>
        public const string CaminhoConfig = "Online/servidor";

        static ContaOnline conta;

        /// <summary>A conta do jogador (montada na primeira leitura com TransporteUnity + PlayerPrefs).</summary>
        public static ContaOnline Conta => conta ?? (conta = Montar());

        /// <summary>Id do aparelho para <see cref="ClienteServidor.AutenticarDispositivo"/> (hoje recusado pelo servidor).</summary>
        public static string IdDoAparelho => SystemInfo.deviceUniqueIdentifier;

        /// <summary>Lê Resources/Online/servidor.json.</summary>
        public static ConfigServidor CarregarConfig()
        {
            var ta = Resources.Load<TextAsset>(CaminhoConfig);
            if (ta == null) throw new System.InvalidOperationException("Faltou Resources/" + CaminhoConfig + ".json");
            var c = ConfigServidor.DeJson(ta.text);
            Resources.UnloadAsset(ta);
            return c;
        }

        static ContaOnline Montar()
        {
            var config = CarregarConfig();
            string chave = SessaoOnline.ChavePadrao;
#if UNITY_EDITOR
            // 12/12/2026 (T3): teste do lobby no editor contra o Nakama LOCAL ("url|chave" no SessionState, só nesta sessão do
            // editor; nunca no build) — a sessão do teste fica numa chave própria e não toca na sessão de verdade
            var teste = UnityEditor.SessionState.GetString("PV_ServidorTeste", "");
            int barra = teste.IndexOf('|');
            if (barra > 0)
            {
                config = new ConfigServidor { url = teste.Substring(0, barra), serverKey = teste.Substring(barra + 1) };
                chave = SessaoOnline.ChavePadrao + ".teste";
                Debug.Log("[OnlineJogo] editor: servidor de teste " + config.UrlBase);
            }
#endif
            var cliente = new ClienteServidor(config, new TransporteUnity(), new ArmazenamentoPlayerPrefs(), null, null, chave);
            cliente.Registro = m => Debug.LogWarning(m);
            return new ContaOnline(cliente);
        }

        // Play sem recarregar o domínio (Enter Play Mode Options): não carregar a conta da sessão anterior do editor.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { conta = null; }
    }
}
