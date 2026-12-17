#if GENIES_PACOTE
// 13/10/2026: só existe enquanto o pacote Genies está no projeto (ferramentas de extração); o jogo não usa mais
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// O CDN da Genies guarda o corpo e as roupas em /v{versão}/lod{n}/arquivo.
    /// O plugin pede o mesmo arquivo com ?v=&amp;lod= e o CDN responde 403.
    /// Este tradutor local reescreve o pedido e busca o arquivo certo.
    /// </summary>
    public static class GeniesCdnLocal
    {
        public const string Prefixo = "http://127.0.0.1:18766/";
        const string Origem = "https://content-universal.genies.com";

        static HttpListener escuta;
        static int pronta;
        static readonly object travaLog = new object();
        static string arquivoLog;

        /// <summary>
        /// 09/10/2026: para o tradutor e LIBERA a porta. Sem isso, a cada recompilação/Play a cópia antiga (de um domínio já
        /// descarregado) continuava segurando 127.0.0.1:18766 sem atender: a nova não abria ("porta em uso"), o Genies esperava os
        /// arquivos para sempre — avatares não carregavam e o editor travou.
        /// </summary>
        public static void Parar()
        {
            try { if (escuta != null) { escuta.Stop(); escuta.Close(); } } catch (Exception) { }
            escuta = null;
            Interlocked.Exchange(ref pronta, 0);
        }

        static void Registrar(string linha)
        {
            try
            {
                lock (travaLog)
                {
                    if (arquivoLog == null) arquivoLog = Path.Combine(Path.GetTempPath(), "pipaverse_genies_cdn.log");
                    File.AppendAllText(arquivoLog, DateTime.Now.ToString("HH:mm:ss") + " " + linha + Environment.NewLine);
                }
            }
            catch (Exception) { }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Subir()
        {
            Application.quitting -= Parar; Application.quitting += Parar;
            Garantir();
        }

        public static void Garantir()
        {
            if (Interlocked.CompareExchange(ref pronta, 1, 0) != 0) return;
            try
            {
                escuta = new HttpListener();
                escuta.Prefixes.Add(Prefixo);
                escuta.Start();
                arquivoLog = Path.Combine(Path.GetTempPath(), "pipaverse_genies_cdn.log");
                var fio = new Thread(Loop) { IsBackground = true, Name = "GeniesCdn" };
                fio.Start();
                Debug.Log("Genies CDN local em " + Prefixo);
            }
            catch (Exception e)
            {
                Interlocked.Exchange(ref pronta, 0);
                Debug.LogWarning("Genies CDN local não abriu: " + e.Message);
            }
        }

        static void Loop()
        {
            while (escuta != null && escuta.IsListening)
            {
                HttpListenerContext ctx = null;
                try
                {
                    ctx = escuta.GetContext();
                }
                catch (Exception)
                {
                    return;
                }
                ThreadPool.QueueUserWorkItem(_ => Atender(ctx));
            }
        }

        static void Atender(HttpListenerContext ctx)
        {
            try
            {
                var pedido = ctx.Request.Url.PathAndQuery;
                byte[] corpo = null;
                string tipo = "application/octet-stream";
                string usado = null;
                foreach (var candidato in Candidatos(pedido))
                {
                    corpo = Baixar(candidato, out tipo, out var status);
                    if (status == 200 && corpo != null && corpo.Length > 0)
                    {
                        usado = candidato;
                        break;
                    }
                    corpo = null;
                }

                if (corpo == null)
                {
                    Debug.LogWarning("Genies CDN sem arquivo para " + pedido); Registrar(pedido + " -> NADA");
                    ctx.Response.StatusCode = 404;
                    ctx.Response.Close();
                    return;
                }

                Registrar(pedido + " -> " + usado + " (" + corpo.Length / 1024 + " KB)");
                ctx.Response.StatusCode = 200;
                ctx.Response.ContentType = string.IsNullOrEmpty(tipo) ? "application/octet-stream" : tipo;
                ctx.Response.ContentLength64 = corpo.Length;
                ctx.Response.OutputStream.Write(corpo, 0, corpo.Length);
                ctx.Response.Close();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Genies CDN: " + e.Message);
                try { ctx.Response.Abort(); } catch (Exception) { }
            }
        }

        public static List<string> Candidatos(string pedido)
        {
            var lista = new List<string>();
            var q = pedido.IndexOf('?');
            var caminho = q >= 0 ? pedido.Substring(0, q) : pedido;
            var consulta = q >= 0 ? pedido.Substring(q + 1) : "";
            string versao = null;
            string lod = null;
            if (consulta.Length > 0)
            {
                foreach (var parte in consulta.Split('&'))
                {
                    var i = parte.IndexOf('=');
                    if (i <= 0) continue;
                    var chave = parte.Substring(0, i);
                    var valor = Uri.UnescapeDataString(parte.Substring(i + 1));
                    if (chave == "v") versao = valor;
                    else if (chave == "lod") lod = valor;
                }
            }

            var barra = caminho.LastIndexOf('/');
            if (barra > 0 && !string.IsNullOrEmpty(versao))
            {
                var pasta = caminho.Substring(0, barra);
                var arquivo = caminho.Substring(barra + 1);
                if (!string.IsNullOrEmpty(lod))
                {
                    if (!lod.StartsWith("lod", StringComparison.Ordinal)) lod = "lod" + lod;
                    Adicionar(lista, pasta + "/v" + versao + "/" + lod + "/" + arquivo);
                    // o manifesto às vezes pede um lod onde o arquivo não está: tenta do MELHOR para o pior (09/10: antes ia para o
                    // lod2 primeiro — o mais pobre — e os cabelos chegavam com textura de 512 e mechas grossas)
                    Adicionar(lista, pasta + "/v" + versao + "/lod0/" + arquivo);
                    Adicionar(lista, pasta + "/v" + versao + "/lod1/" + arquivo);
                    Adicionar(lista, pasta + "/v" + versao + "/lod2/" + arquivo);
                }
                else
                {
                    Adicionar(lista, pasta + "/v" + versao + "/" + arquivo);
                    Adicionar(lista, pasta + "/v" + versao + "/lod0/" + arquivo);
                    Adicionar(lista, pasta + "/v" + versao + "/lod1/" + arquivo);
                    Adicionar(lista, pasta + "/v" + versao + "/lod2/" + arquivo);
                }
            }
            Adicionar(lista, caminho);
            return lista;
        }

        static void Adicionar(List<string> lista, string caminho)
        {
            if (!string.IsNullOrEmpty(caminho) && !lista.Contains(caminho)) lista.Add(caminho);
        }

        static byte[] Baixar(string caminho, out string tipo, out int status)
        {
            tipo = null;
            status = 0;
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(Origem + caminho);
                req.Method = "GET";
                req.Timeout = 30000;
                req.UserAgent = "PipaVerse";
                using var resp = (HttpWebResponse)req.GetResponse();
                status = (int)resp.StatusCode;
                tipo = resp.ContentType;
                using var fluxo = resp.GetResponseStream();
                using var ms = new MemoryStream();
                fluxo.CopyTo(ms);
                return ms.ToArray();
            }
            catch (WebException e)
            {
                if (e.Response is HttpWebResponse resp)
                {
                    status = (int)resp.StatusCode;
                    resp.Close();
                }
                return null;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}

#if UNITY_EDITOR
namespace PipaVerse.Avatares
{
    /// <summary>Libera a porta do tradutor antes de recompilar e ao sair do Play (09/10/2026).</summary>
    [UnityEditor.InitializeOnLoad]
    static class GeniesCdnLocalEditor
    {
        static GeniesCdnLocalEditor()
        {
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += GeniesCdnLocal.Parar;
            UnityEditor.EditorApplication.playModeStateChanged += e => { if (e == UnityEditor.PlayModeStateChange.ExitingPlayMode) GeniesCdnLocal.Parar(); };
        }
    }
}
#endif

#endif
