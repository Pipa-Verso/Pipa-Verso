using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PipaVerse.Online.Teste
{
    /// <summary>Transporte de teste (fora do Unity) com HttpClient. Mesmas regras do TransporteUnity: falha vira resposta.</summary>
    public sealed class TransporteHttpClient : ITransporteHttp
    {
        static readonly HttpClient http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };

        /// <summary>Quantos pedidos foram enviados (para conferir as repetições).</summary>
        public int Enviados;

        public async Task<RespostaHttp> Enviar(PedidoHttp pedido, CancellationToken cancelar)
        {
            Interlocked.Increment(ref Enviados);
            using var tempo = CancellationTokenSource.CreateLinkedTokenSource(cancelar);
            tempo.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, pedido.timeoutSegundos)));
            try
            {
                using var msg = new HttpRequestMessage(new HttpMethod(pedido.metodo), pedido.url);
                if (pedido.corpo != null) msg.Content = new StringContent(pedido.corpo, Encoding.UTF8, "application/json");
                foreach (var c in pedido.cabecalhos) msg.Headers.TryAddWithoutValidation(c.Key, c.Value);
                using var r = await http.SendAsync(msg, tempo.Token);
                return new RespostaHttp { status = (int)r.StatusCode, corpo = await r.Content.ReadAsStringAsync(tempo.Token) };
            }
            catch (OperationCanceledException) when (!cancelar.IsCancellationRequested)
            {
                return RespostaHttp.FalhaDeRede("tempo esgotado", true);
            }
            catch (HttpRequestException e)
            {
                return RespostaHttp.FalhaDeRede(e.Message, false);
            }
        }
    }

    /// <summary>Faz o pedido chegar ao servidor mas "perde" a resposta da primeira vez que a url bate (rede caindo na volta).</summary>
    public sealed class TransportePerdeResposta : ITransporteHttp
    {
        readonly ITransporteHttp real;
        public string PerderQuandoUrlTiver;
        public int Perdidas;

        public TransportePerdeResposta(ITransporteHttp real) { this.real = real; }

        public async Task<RespostaHttp> Enviar(PedidoHttp pedido, CancellationToken cancelar)
        {
            var r = await real.Enviar(pedido, cancelar);
            if (PerderQuandoUrlTiver != null && pedido.url.Contains(PerderQuandoUrlTiver))
            {
                PerderQuandoUrlTiver = null;
                Perdidas++;
                return RespostaHttp.FalhaDeRede("resposta perdida (simulado)", false);
            }
            return r;
        }
    }
}
