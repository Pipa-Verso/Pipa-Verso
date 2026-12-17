using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.Networking;

namespace PipaVerse.Online
{
    /// <summary>
    /// Transporte do jogo: UnityWebRequest, sem bloquear o thread principal (a resposta chega pelo evento
    /// <c>completed</c> da operação e vira Task por TaskCompletionSource). Não é MonoBehaviour: não precisa de cena nem
    /// de corrotina. Chamar e cancelar sempre do thread principal (o UnityWebRequest exige).
    /// </summary>
    public sealed class TransporteUnity : ITransporteHttp
    {
        public Task<RespostaHttp> Enviar(PedidoHttp pedido, CancellationToken cancelar)
        {
            if (cancelar.IsCancellationRequested) return Task.FromCanceled<RespostaHttp>(cancelar);
            var tcs = new TaskCompletionSource<RespostaHttp>();
            UnityWebRequest req;
            try
            {
                req = new UnityWebRequest(pedido.url, pedido.metodo) { downloadHandler = new DownloadHandlerBuffer() };
                if (pedido.corpo != null)
                {
                    req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(pedido.corpo)) { contentType = "application/json" };
                    req.SetRequestHeader("Content-Type", "application/json");
                }
                foreach (var c in pedido.cabecalhos) req.SetRequestHeader(c.Key, c.Value);
                req.timeout = Math.Max(1, pedido.timeoutSegundos);
            }
            catch (Exception e)
            {
                return Task.FromResult(RespostaHttp.FalhaDeRede("pedido inválido: " + e.Message, false));
            }

            var registro = default(CancellationTokenRegistration);
            var op = req.SendWebRequest();
            if (cancelar.CanBeCanceled)
                registro = cancelar.Register(() => { try { req.Abort(); } catch (Exception) { } });

            op.completed += _ =>
            {
                registro.Dispose();
                try
                {
                    if (cancelar.IsCancellationRequested) { tcs.TrySetCanceled(cancelar); return; }
                    RespostaHttp r;
                    if (req.result == UnityWebRequest.Result.ConnectionError || req.responseCode == 0)
                    {
                        var erro = req.error ?? "falha de conexão";
                        r = RespostaHttp.FalhaDeRede(erro, erro.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0);
                    }
                    else
                    {
                        // 4xx/5xx também chegam aqui (ProtocolError) com o corpo de erro do Nakama
                        r = new RespostaHttp { status = (int)req.responseCode, corpo = req.downloadHandler?.text ?? "" };
                    }
                    tcs.TrySetResult(r);
                }
                catch (Exception e)
                {
                    tcs.TrySetResult(RespostaHttp.FalhaDeRede("resposta ilegível: " + e.Message, false));
                }
                finally
                {
                    req.Dispose();
                }
            };
            return tcs.Task;
        }
    }
}
