using System;
using Newtonsoft.Json.Linq;
using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse.Online
{
    /// <summary>
    /// Entrada pelo launcher ou pelo formulário do jogo. O launcher usa O launcher abre o jogo com
    /// <c>--bilhete=&lt;x&gt;</c> (também aceita <c>--bilhete &lt;x&gt;</c> e <c>-bilhete</c>); o jogo troca o bilhete (uso único, 60 s) pela
    /// sessão na rota pública <c>bilhete_trocar</c> (tools/online/CONTRATO_BETA.md), baixa o <c>conta_estado</c> e aplica no save do
    /// online. O formulário solicita o mesmo bilhete após o login.
    /// O Modo História não passa por aqui e funciona sem conta. Não é MonoBehaviour.
    /// </summary>
    public static class EntradaOnline
    {
        public const string MsgLauncher = "Abra o Pipa Verso pelo launcher.";

        static string bilhete;
        static bool lido, usado, sessaoAberta;
        /// <summary>13/12/2026 (T3): troca do bilhete começada na partida do jogo (null = não começou ou já foi lida).</summary>
        static System.Threading.Tasks.Task trocaCedo;
        static bool contaAnteriorLida;

        /// <summary>
        /// 13/12/2026 (CQ T3): id da última conta que entrou neste PC (a sessão guardada ANTES desta entrada trocar o bilhete);
        /// "" = nenhuma. Prova de dono para o save do online antigo, que não tem <see cref="Demo.EstadoDemo.contaOnline"/>.
        /// </summary>
        public static string ContaAnterior { get; private set; } = "";

        static void LerContaAnterior()
        {
            if (contaAnteriorLida) return;
            contaAnteriorLida = true;
            try
            {
                string chave = SessaoOnline.ChavePadrao;
#if UNITY_EDITOR
                if (UnityEditor.SessionState.GetString("PV_ServidorTeste", "").IndexOf('|') > 0) chave += ".teste";   // como o OnlineJogo
#endif
                ContaAnterior = SessaoOnline.Carregar(new ArmazenamentoPlayerPrefs(), chave)?.userId ?? "";
            }
            catch (Exception) { ContaAnterior = ""; }
        }

        /// <summary>Último conta_estado (reaplicado depois da criação do personagem, que zera o estado).</summary>
        public static JToken UltimoEstado { get; private set; }

        /// <summary>Missão de boas-vindas e moderação do último conta_estado (null = ainda não baixou).</summary>
        public static JObject BoasVindas => UltimoEstado?["boasVindas"] as JObject;
        public static bool TemMochila => (bool?)UltimoEstado?["temMochila"] ?? false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { bilhete = null; lido = usado = sessaoAberta = false; UltimoEstado = null; trocaCedo = null; contaAnteriorLida = false; ContaAnterior = ""; }

        /// <summary>
        /// 13/12/2026 (T3): o bilhete vale 60 s (uso único) contados de quando o launcher abre o jogo. Esperar a tela do lobby para
        /// trocar gastava esse tempo com a partida do jogo; agora a troca começa antes da primeira cena e o lobby só aguarda o
        /// resultado. A segurança do bilhete não muda (60 s, uso único, conferido pelo servidor).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void TrocarCedo()
        {
            if (sessaoAberta || usado || ReinicioMenu.DepoisDoReinicio || string.IsNullOrEmpty(Bilhete)) return;
            LerContaAnterior();   // antes da troca, que grava a sessão nova por cima
            usado = true;   // uso único: nunca manda o mesmo bilhete duas vezes
            trocaCedo = TrocarAgora();
        }

        static async System.Threading.Tasks.Task TrocarAgora()
        {
            float t0 = Time.realtimeSinceStartup;
            await OnlineJogo.Conta.Cliente.TrocarBilhete(Bilhete);
            sessaoAberta = true;
            Debug.Log($"[EntradaOnline] bilhete trocado na partida do jogo ({Time.realtimeSinceStartup:0.0} s desde o início; troca {Time.realtimeSinceStartup - t0:0.0} s)");
        }

        /// <summary>O bilhete da linha de comando ("" = não veio).</summary>
        public static string Bilhete
        {
            get
            {
                if (lido) return bilhete ?? "";
                lido = true;
                var args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                {
                    var a = args[i];
                    if (a.StartsWith("--bilhete=") || a.StartsWith("-bilhete=")) { bilhete = a.Substring(a.IndexOf('=') + 1).Trim('"', ' '); break; }
                    if ((a == "--bilhete" || a == "-bilhete") && i + 1 < args.Length) { bilhete = args[i + 1].Trim('"', ' '); break; }
                }
#if UNITY_EDITOR
                // 12/12/2026 (T3): teste do lobby no editor (Nakama LOCAL): o bilhete vem do SessionState, como o launcher passaria
                if (string.IsNullOrEmpty(bilhete)) bilhete = UnityEditor.SessionState.GetString("PV_Bilhete", "");
                // 13/12/2026 (T3): a troca na partida lê antes do teste pôr o bilhete; vazio não fica guardado no editor
                if (string.IsNullOrEmpty(bilhete)) lido = false;
#endif
                return bilhete ?? "";
            }
        }

        /// <summary>Dá para tentar o online agora (bilhete ainda não usado, ou sessão já aberta nesta execução)?</summary>
        public static bool PodeEntrar => sessaoAberta || trocaCedo != null || (!usado && !string.IsNullOrEmpty(Bilhete)) || ReinicioMenu.DepoisDoReinicio;

        // A sessão de login fica só em memória. Apenas o bilhete aceito abre a sessão de jogo.
        public static async System.Threading.Tasks.Task EntrarComEmail(string email, string senha, System.Threading.CancellationToken cancelar)
        {
            var cfg = OnlineJogo.CarregarConfig();
            if (!cfg.UrlBase.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("O login exige HTTPS.");
            LerContaAnterior();
            var login = new ClienteServidor(cfg, new TransporteUnity(), new ArmazenamentoNaMemoria());
            await login.AutenticarEmail(email, senha, false, cancelar: cancelar);
            senha = null;
            var resposta = await login.ChamarRpc("launcher_bilhete", null, false, cancelar);
            cancelar.ThrowIfCancellationRequested();
            await OnlineJogo.Conta.Cliente.TrocarBilhete((string)resposta?["bilhete"], cancelar);
            sessaoAberta = true;
            usado = true;
            UltimoEstado = null;
        }

        /// <summary>
        /// Abre a sessão (troca o bilhete, só na primeira vez) e baixa o estado da conta. <paramref name="ok"/> recebe o conta_estado;
        /// <paramref name="falha"/> a frase do servidor (bilhete vencido, sem beta, conta suspensa, sem internet...).
        /// </summary>
        public static async void Conectar(Action<JToken> ok, Action<string> falha)
        {
            try
            {
                LerContaAnterior();   // 13/12/2026 (CQ T3): antes de qualquer troca/retomada de sessão
                var cliente = OnlineJogo.Conta.Cliente;
                // 12/12/2026 (T3): de volta da cidade (processo novo do ReinicioMenu) o bilhete já foi usado: o lobby retoma a sessão
                // guardada desta conta (o servidor renova ou recusa; recusa = "Abra o Pipa Verso pelo launcher")
                if (!sessaoAberta && ReinicioMenu.DepoisDoReinicio && cliente.CarregarSessaoGuardada()) sessaoAberta = true;
                if (!sessaoAberta && trocaCedo != null)
                {
                    var t = trocaCedo; trocaCedo = null;   // começada na partida do jogo: aguarda (erro dela cai no catch abaixo)
                    await t;
                }
                if (!sessaoAberta)
                {
                    if (usado || string.IsNullOrEmpty(Bilhete)) { falha?.Invoke(MsgLauncher); return; }
                    usado = true;   // uso único: nunca manda o mesmo bilhete duas vezes
                    await cliente.TrocarBilhete(Bilhete);
                    sessaoAberta = true;
                }
                var estado = await cliente.ChamarRpc("conta_estado", null, true);
                UltimoEstado = estado;
                ok?.Invoke(estado);
            }
            catch (ErroOnline e)
            {
                Debug.LogWarning("[EntradaOnline] " + e);
                if (e.Tipo == TipoErroOnline.SessaoVencida || e.Tipo == TipoErroOnline.SemSessao) sessaoAberta = false;
                falha?.Invoke(e.Tipo == TipoErroOnline.SessaoVencida || e.Tipo == TipoErroOnline.SemSessao ? MsgLauncher : e.MensagemJogador);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[EntradaOnline] " + e.Message);
                falha?.Invoke("Não deu para entrar no online agora. Tente de novo pelo launcher.");
            }
        }

        /// <summary>Aplica o conta_estado no save do online (saldo, itens, equipamento, visual, lojas) e grava o cache.</summary>
        public static void AplicarNoEstado(EstadoDemo e)
        {
            if (e == null || UltimoEstado == null) return;
            LojaServidor.Aplicar(e, UltimoEstado, null, true);
            e.Salvar();
        }

        /// <summary>Guarda campos de uma resposta (itens/visual/boasVindas) no último estado, para a próxima reaplicação.</summary>
        public static void Atualizar(JToken resposta)
        {
            if (!(UltimoEstado is JObject u) || !(resposta is JObject r)) return;
            foreach (var campo in new[] { "itens", "visual", "boasVindas", "saldo", "equip", "lojas", "rodaVila" })   // 09/12/2026: + rodaVila
                if (r[campo] != null) u[campo] = r[campo].DeepClone();
            if (r["visual"] is JObject v && !string.IsNullOrEmpty((string)v["bag"])) u["temMochila"] = true;
            if ((bool?)r["recebida"] == true) u["temMochila"] = true;
        }
    }
}
