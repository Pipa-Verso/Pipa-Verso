using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PipaVerse.Online
{
    /// <summary>
    /// Quem leva o pedido HTTP até o servidor. No jogo é o <c>TransporteUnity</c> (UnityWebRequest); fora do Unity
    /// (teste em console) é um transporte com HttpClient. O cliente nunca sabe qual está usando.
    /// Regra para quem implementa: NUNCA lançar exceção por falha de rede ou status HTTP de erro — devolver
    /// <see cref="RespostaHttp"/> com <see cref="RespostaHttp.falhaDeRede"/> ou o status. Só cancelamento pode lançar.
    /// </summary>
    public interface ITransporteHttp
    {
        /// <summary>Envia o pedido e espera a resposta sem bloquear o thread que chamou.</summary>
        Task<RespostaHttp> Enviar(PedidoHttp pedido, CancellationToken cancelar);
    }

    /// <summary>Um pedido HTTP já montado (url completa, cabeçalhos, corpo JSON).</summary>
    public sealed class PedidoHttp
    {
        public string metodo = "POST";
        public string url = "";
        /// <summary>Corpo em JSON (null = sem corpo).</summary>
        public string corpo;
        public Dictionary<string, string> cabecalhos = new Dictionary<string, string>();
        public int timeoutSegundos = 10;
    }

    /// <summary>O que voltou do servidor (ou a falha de rede, se nada voltou).</summary>
    public sealed class RespostaHttp
    {
        /// <summary>Status HTTP; 0 quando não houve resposta.</summary>
        public int status;
        public string corpo = "";
        /// <summary>Nada voltou: sem internet, DNS, conexão recusada, certificado, tempo esgotado.</summary>
        public bool falhaDeRede;
        /// <summary>A falha foi tempo esgotado (o pedido pode ter chegado ao servidor).</summary>
        public bool tempoEsgotado;
        /// <summary>Texto técnico da falha, só para o registro (nunca mostrar ao jogador).</summary>
        public string detalhe = "";

        public bool Sucesso => !falhaDeRede && status >= 200 && status < 300;

        public static RespostaHttp FalhaDeRede(string detalhe, bool tempoEsgotado)
        {
            return new RespostaHttp { falhaDeRede = true, tempoEsgotado = tempoEsgotado, detalhe = detalhe ?? "" };
        }
    }
}
