using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace PipaVerse.Online
{
    /// <summary>
    /// 12/12/2026 (T3, lobby online V4): chamadas do lobby ao servidor (módulo lobby.ts): presença, amigos, grupo (convite 60 s,
    /// limite 4 contando o dono), salas (Casual com o grupo inteiro na mesma sala pública, Sala privada por código, Treino solo) e o
    /// avatar da conta. Só HTTP (o cliente não tem socket): o lobby consulta a cada 3 s enquanto está aberto. Não é MonoBehaviour.
    /// Nada aqui mexe em saldo: o servidor nunca cobra nestas rotas.
    /// </summary>
    public static class GrupoOnline
    {
        /// <summary>Resultado de uma chamada: <see cref="dados"/> ou a frase do servidor em <see cref="erro"/>.</summary>
        public struct Resposta
        {
            public JToken dados; public string erro; public bool transitorio;
            public bool reservaPerdida;
            public bool Ok => erro == null;
        }

        public static async Task<Resposta> Chamar(string rpc, JObject pedido, bool podeRepetir = true)
        {
            try
            {
                var r = await OnlineJogo.Conta.Cliente.ChamarRpc(rpc, pedido ?? new JObject(), podeRepetir);
                return new Resposta { dados = r ?? new JObject() };
            }
            catch (ErroOnline e)
            {
                Debug.LogWarning($"[Lobby] {rpc}: {e}");
                return new Resposta
                {
                    transitorio = e.Transitorio,
                    reservaPerdida = rpc == "lobby_presenca" && e.CodigoGrpc == 9 &&
                        (e.MensagemServidor == "reserva vencida" || e.MensagemServidor == "reserva incompatível"),
                    erro = string.IsNullOrEmpty(e.MensagemJogador) ? "Não deu para falar com o servidor agora." : e.MensagemJogador
                };
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Lobby] {rpc}: {e.Message}");
                return new Resposta { transitorio = rpc == "cidade_entrar", erro = "Não deu para falar com o servidor agora." };
            }
        }

        public static Task<Resposta> Presenca(string onde) => Chamar("lobby_presenca", new JObject { ["onde"] = onde });
        public static Task<Resposta> Amigos() => Chamar("amigos_lista", null);
        public static Task<Resposta> PedirAmizade(string apelido) => Chamar("amigos_pedir", new JObject { ["apelido"] = apelido }, false);
        public static Task<Resposta> ResponderAmizade(string id, bool aceitar) => Chamar("amigos_responder", new JObject { ["id"] = id, ["aceitar"] = aceitar }, false);
        public static Task<Resposta> Estado() => Chamar("grupo_estado", null);
        public static Task<Resposta> Convidar(string amigo) => Chamar("grupo_convidar", new JObject { ["amigo"] = amigo }, false);
        public static Task<Resposta> ResponderConvite(string dono, bool aceitar) => Chamar("grupo_responder", new JObject { ["dono"] = dono, ["aceitar"] = aceitar }, false);
        public static Task<Resposta> CancelarConvite(string amigo) => Chamar("grupo_cancelar", new JObject { ["amigo"] = amigo }, false);
        public static Task<Resposta> Remover(string membro) => Chamar("grupo_remover", new JObject { ["membro"] = membro }, false);
        public static Task<Resposta> Sair() => Chamar("grupo_sair", null, false);

        /// <summary>
        /// Entrada numa sala. O mesmo <paramref name="pedidoId"/> repetido (falha de rede, duplo clique) devolve a MESMA resposta no
        /// servidor — nunca duas entradas. <paramref name="modo"/>: casual | privada | treino.
        /// </summary>
        public static async Task<Resposta> EntrarSala(string modo, string codigo, string pedidoId)
        {
            var p = new JObject { ["modo"] = modo, ["pedidoId"] = pedidoId };
            if (!string.IsNullOrEmpty(codigo)) p["codigo"] = codigo;
            var cliente = OnlineJogo.Conta.Cliente;
            var usuario = cliente.Sessao?.userId;
            var tentativa = ++versaoEntrada;
            bool Atual() => tentativa == versaoEntrada && !string.IsNullOrEmpty(usuario) &&
                OnlineJogo.Conta.Cliente == cliente && cliente.Sessao?.userId == usuario;
            await saida;
            if (!Atual()) return new Resposta { erro = "Reserva indisponivel. Volte ao lobby." };
            var r = await Chamar("sala_entrar", p, true);
            if (!r.Ok) return r;
            if (!Atual()) return new Resposta { erro = "Reserva indisponivel. Volte ao lobby." };
            if (!(r.dados is JObject dados) || dados["cidade"] == null) return r;
            // Apenas salas com instancia registrada exigem bilhete. Nao persistir o bilhete.
            var reserva = dados["sala"] as JObject;
            var destino = (dados["cidade"] as JValue)?.Value as string;
            var sala = (reserva?["id"] as JValue)?.Value as string;
            if (string.IsNullOrWhiteSpace(sala) || string.IsNullOrWhiteSpace(destino) ||
                (reserva["modo"] as JValue)?.Value as string != modo)
                return new Resposta { erro = "Reserva indisponivel. Volte ao lobby." };
            var cidade = await Chamar("cidade_entrar", new JObject { ["salaId"] = sala }, true);
            if (cidade.Ok)
            {
                var bilhete = ((cidade.dados as JObject)?["bilhete"] as JValue)?.Value as string;
                var partes = bilhete?.Split('|');
                if (partes != null && partes.Length == 5 && partes[0] == usuario && partes[1] == destino &&
                    !string.IsNullOrEmpty(partes[4]) && Atual()) return r;
                cidade = new Resposta { erro = "A cidade mudou. Entre novamente." };
            }
            if (!cidade.transitorio && Atual() && SalaAtual == null && reserva["em"]?.Type == JTokenType.Integer)
            {
                saida = LiberarSeMesmaReserva(reserva, cliente.Sessao, Atual);
                await saida;
            }
            return cidade;
        }

        static int versaoEntrada;

        // grupo_estado descreve o grupo. Só lobby/minha_sala identifica a reserva individual,
        // inclusive quando outro pedido já reservou a mesma sala em outro instante.
        static async Task LiberarSeMesmaReserva(JObject reserva, SessaoOnline sessao, Func<bool> atual)
        {
            try
            {
                var url = OnlineJogo.CarregarConfig().UrlBase;
#if UNITY_EDITOR
                var teste = UnityEditor.SessionState.GetString("PV_ServidorTeste", "");
                int barra = teste.IndexOf('|');
                if (barra > 0) url = teste.Substring(0, barra).Trim().TrimEnd('/');
#endif
                var id = new JObject { ["collection"] = "lobby", ["key"] = "minha_sala", ["user_id"] = sessao.userId };
                var pedido = new PedidoHttp { url = url + "/v2/storage",
                    corpo = new JObject { ["object_ids"] = new JArray(id) }.ToString() };
                pedido.cabecalhos["Authorization"] = "Bearer " + sessao.token;
                var transporte = new TransporteUnity();
                var fim = Application.exitCancellationToken;
                var leitura = await transporte.Enviar(pedido, fim);
                if (!leitura.Sucesso || !atual() || SalaAtual != null || OnlineJogo.Conta.Cliente.Sessao != sessao) return;
                var objetos = JObject.Parse(leitura.corpo)["objects"] as JArray;
                if (objetos?.Count != 1 || !(objetos[0] is JObject obj) || (string)obj["collection"] != "lobby" ||
                    (string)obj["key"] != "minha_sala" || (string)(obj["user_id"] ?? obj["userId"]) != sessao.userId) return;
                var minha = JObject.Parse((string)obj["value"]);
                if (!JToken.DeepEquals(minha["id"], reserva["id"]) || !JToken.DeepEquals(minha["modo"], reserva["modo"]) ||
                    !JToken.DeepEquals(minha["em"], reserva["em"])) return;

                // sala_sair é incondicional. Usar a mesma autorização, sem renovação ou reenvio.
                pedido.url = url + "/v2/rpc/sala_sair?unwrap";
                pedido.corpo = "{}";
                var liberacao = await transporte.Enviar(pedido, fim);
                if (!liberacao.Sucesso) Debug.LogWarning("[Lobby] Falha ao liberar a reserva.");
            }
            catch (Exception)
            {
                Debug.LogWarning("[Lobby] Não foi possível conferir ou liberar a reserva.");
            }
        }

        public static Task<Resposta> SairSala()
        {
            ++versaoEntrada;
            var tarefa = Chamar("sala_sair", null, false);
            saida = tarefa;
            return tarefa;
        }

        /// <summary>Grava a ficha do avatar na conta (peça paga só se estiver na bag; nunca cobra).</summary>
        public static Task<Resposta> SalvarAvatar(string ficha) => Chamar("avatar_salvar", new JObject { ["ficha"] = ficha }, false);

        /// <summary>Sala da última entrada (o mundo lê; null = ainda não entrou).</summary>
        public static JObject SalaAtual { get; private set; }
        static string titular;
        public static bool SalaDaConta => SalaAtual != null && titular != null &&
            OnlineJogo.Conta.Cliente.Sessao?.userId == titular;
        static Task saida = Task.CompletedTask;

        public static bool ConfirmarSala(JObject sala, string modo, string usuario)
        {
            if (!ModoJogo.Online || string.IsNullOrEmpty(usuario) || sala?["id"]?.Type != JTokenType.String ||
                string.IsNullOrWhiteSpace((string)sala["id"]) || sala["modo"]?.Type != JTokenType.String ||
                (string)sala["modo"] != modo || OnlineJogo.Conta.Cliente.Sessao?.userId != usuario) return false;
            ++versaoEntrada;
            SalaAtual = sala;
            titular = usuario;
            ManterReserva(sala, usuario);
            return true;
        }

        static async void ManterReserva(JObject sala, string usuario)
        {
            var fim = Application.exitCancellationToken;
            try
            {
                while (!fim.IsCancellationRequested && SalaAtual == sala && ModoJogo.Online &&
                       OnlineJogo.Conta.Cliente.Sessao?.userId == usuario)
                {
                    await Presenca("mundo");
                    await Task.Delay(30000, fim);
                }
            }
            catch (OperationCanceledException) when (fim.IsCancellationRequested) { }
        }

        // O servidor já descartou ou substituiu esta reserva. Uma saída incondicional
        // poderia liberar a sala mais recente de outra sessão da mesma conta.
        internal static bool EsquecerReserva(JObject sala)
        {
            if (SalaAtual != sala || !SalaDaConta) return false;
            ++versaoEntrada;
            SalaAtual = null;
            titular = null;
            return true;
        }

        public static Task VoltarAoLobby()
        {
            if (SalaAtual == null) return saida;
            SalaAtual = null;
            bool mesmaConta = OnlineJogo.Conta.Cliente.Sessao?.userId == titular;
            titular = null;
            if (mesmaConta) SairSala();
            return saida;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { ++versaoEntrada; SalaAtual = null; titular = null; saida = Task.CompletedTask; }
    }
}
