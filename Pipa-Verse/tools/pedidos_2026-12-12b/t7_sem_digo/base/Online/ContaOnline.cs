using System;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace PipaVerse.Online
{
    /// <summary>
    /// Conta do jogador no online: entrar, criar, sair, baixar o estado, informar nascimento, comprar e converter.
    /// No jogo use <c>OnlineJogo.Conta</c>; em teste, crie com um <see cref="ClienteServidor"/> próprio.
    /// Todas as chamadas lançam <see cref="ErroOnline"/> com a mensagem em português para o jogador.
    ///
    /// pedidoId (compras e conversão): gere UM por clique com <see cref="NovoPedidoId"/> e guarde-o até a resposta
    /// chegar. Se der erro de rede e o jogador tentar de novo, reenvie o MESMO pedidoId — o servidor aplica cada id uma
    /// vez só, então a repetição não cobra duas vezes (volta comprado=false com o saldo atual). Um id novo é um novo
    /// pedido. Só gere outro depois de uma resposta (sucesso ou recusa da regra).
    /// </summary>
    public sealed class ContaOnline
    {
        /// <summary>O cliente HTTP por baixo (sessão, RPCs que ainda não têm método aqui).</summary>
        public ClienteServidor Cliente { get; }

        public ContaOnline(ClienteServidor cliente)
        {
            Cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        }

        /// <summary>Tem sessão (não garante que o servidor esteja no ar).</summary>
        public bool Logado => Cliente.Logado;

        /// <summary>Id da conta no servidor ("" = não logado).</summary>
        public string UserId => Cliente.Sessao?.userId ?? "";

        /// <summary>Gera um pedidoId novo (32 caracteres). Um por clique; reenviar o mesmo ao repetir.</summary>
        public static string NovoPedidoId() => Guid.NewGuid().ToString("N");

        /// <summary>
        /// Retoma a sessão guardada ao abrir o jogo (sem rede). true = já logado; o token é renovado sozinho.
        /// </summary>
        public bool RetomarSessao() => Cliente.CarregarSessaoGuardada();

        /// <summary>Entra numa conta que já existe.</summary>
        public Task<ResultadoLogin> Entrar(string email, string senha, CancellationToken cancelar = default)
            => Cliente.AutenticarEmail(email, senha, false, null, cancelar);

        /// <summary>
        /// Cria a conta (senha com 8+ caracteres; apelido opcional, único no servidor). Se o e-mail já tiver conta com
        /// esta mesma senha, só entra nela (contaNova = false).
        /// </summary>
        public Task<ResultadoLogin> CriarConta(string email, string senha, string apelido = null, CancellationToken cancelar = default)
            => Cliente.AutenticarEmail(email, senha, true, apelido, cancelar);

        /// <summary>Sai: apaga a sessão do PC e avisa o servidor.</summary>
        public Task Sair(CancellationToken cancelar = default) => Cliente.Sair(cancelar);

        /// <summary>Baixa saldo, itens, equipamento, visual, campanha e situação da conta (conta_estado).</summary>
        public Task<EstadoConta> Estado(CancellationToken cancelar = default)
            => Cliente.ChamarRpc<EstadoConta>("conta_estado", null, true, cancelar);

        /// <summary>
        /// Informa a data de nascimento (uma vez só; mudar depois é pelo suporte). Se a resposta se perder e a repetição
        /// automática chegar depois da primeira, o servidor responde "já foi informada" (Recusado) — aí baixe o Estado.
        /// </summary>
        public Task<RespostaNascimento> InformarNascimento(int ano, int mes, int dia, CancellationToken cancelar = default)
        {
            if (mes < 1 || mes > 12 || dia < 1 || dia > 31 || ano < 1900)
                throw new ErroOnline(TipoErroOnline.DadosInvalidos, "Data de nascimento inválida.");
            return InformarNascimento($"{ano:0000}-{mes:00}-{dia:00}", cancelar);
        }

        /// <summary>Mesma coisa, com a data em "AAAA-MM-DD".</summary>
        public Task<RespostaNascimento> InformarNascimento(string aaaaMmDd, CancellationToken cancelar = default)
        {
            var pedido = new JObject { ["nascimento"] = aaaaMmDd ?? "" };
            return Cliente.ChamarRpc<RespostaNascimento>("conta_nascimento", pedido, true, cancelar);
        }

        /// <summary>
        /// Compra um item do catálogo (loja_comprar). O preço é o do servidor. <paramref name="pedidoId"/>: veja o
        /// comentário da classe. Recusas da regra (sem saldo, já tem o item) vêm como ErroOnline Recusado.
        /// </summary>
        public Task<RespostaCompra> ComprarItem(string item, MoedaOnline moeda, string pedidoId, CancellationToken cancelar = default)
        {
            if (string.IsNullOrEmpty(item)) throw new ArgumentException("item vazio", nameof(item));
            ConferirPedidoId(pedidoId);
            var pedido = new JObject
            {
                ["item"] = item,
                ["moeda"] = moeda == MoedaOnline.Rubis ? "rubis" : "coins",
                ["pedidoId"] = pedidoId,
            };
            return Cliente.ChamarRpc<RespostaCompra>("loja_comprar", pedido, true, cancelar);
        }

        /// <summary>Converte Rubis em Coins (só neste sentido; taxa em EstadoConta.coinsPorRubi).</summary>
        public Task<RespostaConversao> RubiParaCoin(int rubis, string pedidoId, CancellationToken cancelar = default)
        {
            if (rubis < 1) throw new ErroOnline(TipoErroOnline.DadosInvalidos, "Escolha pelo menos 1 Rubi.");
            ConferirPedidoId(pedidoId);
            var pedido = new JObject { ["rubis"] = rubis, ["pedidoId"] = pedidoId };
            return Cliente.ChamarRpc<RespostaConversao>("rubi_para_coin", pedido, true, cancelar);
        }

        static void ConferirPedidoId(string pedidoId)
        {
            if (string.IsNullOrEmpty(pedidoId) || pedidoId.Length > 64)
                throw new ArgumentException("pedidoId deve ter de 1 a 64 caracteres (use ContaOnline.NovoPedidoId)", nameof(pedidoId));
        }
    }
}
