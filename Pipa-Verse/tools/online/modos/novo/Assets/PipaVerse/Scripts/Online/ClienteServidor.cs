using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace PipaVerse.Online
{
    /// <summary>Resultado de um login (e-mail ou dispositivo).</summary>
    public sealed class ResultadoLogin
    {
        /// <summary>true = a conta foi criada agora; false = já existia (entrou nela).</summary>
        public bool contaNova;
        public SessaoOnline sessao;
    }

    /// <summary>
    /// Fala com o Nakama pela API HTTP, sem SDK: login, renovação da sessão, chamada de RPC, tradução dos erros e
    /// repetição em falha de rede. Não é MonoBehaviour e não usa UnityEngine (o transporte e o armazenamento vêm de fora).
    ///
    /// Thread: no Unity, chame sempre do thread principal e use <c>await</c> (sem ConfigureAwait(false)) — o
    /// UnityWebRequest só pode ser criado no thread principal e o contexto do Unity faz o await voltar para ele.
    ///
    /// Repetição: só repete quando <c>podeRepetir</c> é true e a falha é de rede/servidor fora/conflito. Pedido que mexe
    /// em saldo só pode ser marcado assim se levar um pedidoId: o servidor aplica cada pedidoId uma vez só, então a
    /// repetição de um pedido que já tinha chegado não cobra de novo.
    /// </summary>
    public sealed class ClienteServidor
    {
        readonly ConfigServidor config;
        readonly ITransporteHttp transporte;
        readonly IArmazenamentoSessao armazenamento;
        readonly string chaveSessao;
        readonly Func<DateTimeOffset> agora;
        readonly Func<TimeSpan, CancellationToken, Task> esperar;
        readonly Dictionary<string, DateTimeOffset> ultimoRegistro = new Dictionary<string, DateTimeOffset>();
        Task<SessaoOnline> renovando;

        /// <summary>Sessão atual (null = não logado).</summary>
        public SessaoOnline Sessao { get; private set; }

        /// <summary>Logado (com sessão carregada ou recém-criada)?</summary>
        public bool Logado => Sessao != null;

        /// <summary>
        /// Recebe as anomalias de rede (falhas, repetições, sessão vencida), no máximo uma vez a cada 10 s por tipo.
        /// Nunca recebe token, senha ou corpo de pedido.
        /// </summary>
        public Action<string> Registro;

        /// <summary>Avisa quando a sessão muda: login, renovação, saída ou vencimento (null).</summary>
        public event Action<SessaoOnline> SessaoMudou;

        /// <param name="config">Endereço, server_key e tempos.</param>
        /// <param name="transporte">TransporteUnity no jogo; HttpClient nos testes.</param>
        /// <param name="armazenamento">PlayerPrefs no jogo; memória nos testes.</param>
        /// <param name="agora">Relógio (injetável para testar a renovação); padrão = UTC do sistema.</param>
        /// <param name="esperar">Espera entre tentativas; padrão = Task.Delay.</param>
        /// <param name="chaveSessao">Chave do armazenamento; padrão = <see cref="SessaoOnline.ChavePadrao"/>.</param>
        public ClienteServidor(ConfigServidor config, ITransporteHttp transporte, IArmazenamentoSessao armazenamento,
            Func<DateTimeOffset> agora = null, Func<TimeSpan, CancellationToken, Task> esperar = null,
            string chaveSessao = SessaoOnline.ChavePadrao)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.config.Conferir();
            this.transporte = transporte ?? throw new ArgumentNullException(nameof(transporte));
            this.armazenamento = armazenamento ?? throw new ArgumentNullException(nameof(armazenamento));
            this.agora = agora ?? (() => DateTimeOffset.UtcNow);
            this.esperar = esperar ?? ((t, ct) => Task.Delay(t, ct));
            this.chaveSessao = chaveSessao;
        }

        // ------------------------------------------------------------------ sessão guardada

        /// <summary>
        /// Carrega a sessão guardada (ao abrir o jogo). true = tem sessão com refresh ainda válido; o token é renovado
        /// sozinho na primeira chamada. Não fala com o servidor.
        /// </summary>
        public bool CarregarSessaoGuardada()
        {
            var s = SessaoOnline.Carregar(armazenamento, chaveSessao);
            if (s == null) return false;
            if (s.RefreshVencido(agora()))
            {
                SessaoOnline.Apagar(armazenamento, chaveSessao);
                return false;
            }
            Sessao = s;
            SessaoMudou?.Invoke(s);
            return true;
        }

        // ------------------------------------------------------------------ login

        /// <summary>
        /// Login por e-mail. <paramref name="criar"/> = true cria a conta se o e-mail ainda não existir (se existir e a
        /// senha bater, só entra: veja <see cref="ResultadoLogin.contaNova"/>). <paramref name="apelido"/> só vale ao criar.
        /// </summary>
        public async Task<ResultadoLogin> AutenticarEmail(string email, string senha, bool criar, string apelido = null, CancellationToken cancelar = default)
        {
            var op = criar ? OperacaoOnline.CriarConta : OperacaoOnline.Entrar;
            email = (email ?? "").Trim();
            if (email.Length < 6 || email.IndexOf('@') <= 0)
                throw new ErroOnline(TipoErroOnline.DadosInvalidos, "E-mail inválido. Confira o que você digitou.");
            if (string.IsNullOrEmpty(senha) || senha.Length < 8)
                throw new ErroOnline(TipoErroOnline.DadosInvalidos, "A senha precisa ter pelo menos 8 caracteres.");
            var caminho = "/v2/account/authenticate/email?create=" + (criar ? "true" : "false");
            if (criar && !string.IsNullOrWhiteSpace(apelido)) caminho += "&username=" + Uri.EscapeDataString(apelido.Trim());
            var corpo = new JObject { ["email"] = email, ["password"] = senha };
            return await Autenticar(caminho, corpo, op, cancelar);
        }

        /// <summary>
        /// Login por dispositivo (conta provisória, sem e-mail). ATENÇÃO: hoje o servidor do Pipa Verse RECUSA este
        /// login (antes de autenticar por dispositivo ele devolve PERMISSION_DENIED, para ninguém criar contas em massa
        /// e pegar o saldo inicial). Fica pronto para o dia em que for liberado. Id: 10 a 128 caracteres.
        /// </summary>
        public async Task<ResultadoLogin> AutenticarDispositivo(string idAparelho, bool criar = true, string apelido = null, CancellationToken cancelar = default)
        {
            if (string.IsNullOrEmpty(idAparelho) || idAparelho.Length < 10 || idAparelho.Length > 128)
                throw new ErroOnline(TipoErroOnline.DadosInvalidos, "Não foi possível identificar este aparelho.");
            var caminho = "/v2/account/authenticate/device?create=" + (criar ? "true" : "false");
            if (criar && !string.IsNullOrWhiteSpace(apelido)) caminho += "&username=" + Uri.EscapeDataString(apelido.Trim());
            return await Autenticar(caminho, new JObject { ["id"] = idAparelho }, OperacaoOnline.EntrarPorDispositivo, cancelar);
        }

        async Task<ResultadoLogin> Autenticar(string caminho, JObject corpo, OperacaoOnline op, CancellationToken cancelar)
        {
            // login repetido é seguro: com create=true a 2ª vez só entra na conta criada pela 1ª
            var txt = await Enviar(caminho, corpo.ToString(Formatting.None), AutorizacaoBasica(), op, true, cancelar);
            var j = LerObjeto(txt, op);
            var s = SessaoOnline.DeTokens((string)j["token"], (string)j["refresh_token"]);
            Definir(s);
            return new ResultadoLogin { contaNova = (bool?)j["created"] ?? false, sessao = s };
        }

        /// <summary>
        /// Troca o bilhete do launcher pela sessão (rota pública POST /publico/bilhete_trocar, sem Authorization: o Caddy põe a
        /// http_key). O bilhete é de uso único e vence em 60 s, então NÃO repete sozinho. Contrato: tools/online/CONTRATO_BETA.md.
        /// </summary>
        public async Task<SessaoOnline> TrocarBilhete(string bilhete, CancellationToken cancelar = default)
        {
            if (string.IsNullOrWhiteSpace(bilhete))
                throw new ErroOnline(TipoErroOnline.DadosInvalidos, "Abra o Pipa Verso pelo launcher.");
            var corpo = new JObject { ["bilhete"] = bilhete.Trim() };
            var txt = await Enviar("/publico/bilhete_trocar", corpo.ToString(Formatting.None), null, OperacaoOnline.Rpc, false, cancelar);
            var j = LerObjeto(txt, OperacaoOnline.Entrar);
            var s = SessaoOnline.DeTokens((string)j["token"], (string)j["refresh_token"]);
            Definir(s);
            return s;
        }

        // ------------------------------------------------------------------ renovação

        /// <summary>
        /// Troca o token por um novo usando o refresh token. Pedidos simultâneos dividem a mesma renovação.
        /// Se o refresh foi recusado (vencido, conta saiu em outro lugar), apaga a sessão e lança SessaoVencida.
        /// </summary>
        public Task<SessaoOnline> RenovarSessao(CancellationToken cancelar = default)
        {
            if (renovando == null || renovando.IsCompleted) renovando = RenovarAgora(cancelar);
            return renovando;
        }

        async Task<SessaoOnline> RenovarAgora(CancellationToken cancelar)
        {
            var s = Sessao;
            if (s == null) throw new ErroOnline(TipoErroOnline.SemSessao, TradutorErros.MsgSemSessao);
            if (s.RefreshVencido(agora()))
            {
                Esquecer("refresh vencido");
                throw new ErroOnline(TipoErroOnline.SessaoVencida, TradutorErros.MsgSessao);
            }
            string txt;
            try
            {
                var corpo = new JObject { ["token"] = s.refreshToken };
                txt = await Enviar("/v2/account/session/refresh", corpo.ToString(Formatting.None), AutorizacaoBasica(),
                    OperacaoOnline.RenovarSessao, true, cancelar);
            }
            catch (ErroOnline e) when (e.Tipo == TipoErroOnline.SessaoVencida || e.Tipo == TipoErroOnline.DadosInvalidos || e.Tipo == TipoErroOnline.NaoPermitido)
            {
                Esquecer("renovação recusada: " + e.MensagemServidor);
                throw new ErroOnline(TipoErroOnline.SessaoVencida, TradutorErros.MsgSessao, e.CodigoGrpc, e.StatusHttp, e.MensagemServidor);
            }
            var j = LerObjeto(txt, OperacaoOnline.RenovarSessao);
            var refresh = (string)j["refresh_token"];
            var nova = SessaoOnline.DeTokens((string)j["token"], string.IsNullOrEmpty(refresh) ? s.refreshToken : refresh);
            // saiu enquanto renovava: não ressuscita a sessão
            if (Sessao != s) throw new ErroOnline(TipoErroOnline.SemSessao, TradutorErros.MsgSemSessao);
            Definir(nova);
            return nova;
        }

        /// <summary>Garante um token que ainda vale por mais que a margem (renova se precisar).</summary>
        public async Task<SessaoOnline> GarantirSessao(CancellationToken cancelar = default)
        {
            var s = Sessao;
            if (s == null) throw new ErroOnline(TipoErroOnline.SemSessao, TradutorErros.MsgSemSessao);
            if (s.PrecisaRenovar(agora(), TimeSpan.FromSeconds(config.margemRenovacaoSegundos)))
                s = await RenovarSessao(cancelar);
            return s;
        }

        // ------------------------------------------------------------------ sair

        /// <summary>
        /// Sai da conta: apaga a sessão guardada na hora e avisa o servidor (invalida o refresh token). Se o aviso
        /// falhar (sem internet), a saída local vale do mesmo jeito.
        /// </summary>
        public async Task Sair(CancellationToken cancelar = default)
        {
            var s = Sessao;
            Esquecer(null);
            if (s == null) return;
            try
            {
                var corpo = new JObject { ["token"] = s.token, ["refresh_token"] = s.refreshToken };
                await Enviar("/v2/session/logout", corpo.ToString(Formatting.None), "Bearer " + s.token, OperacaoOnline.Sair, false, cancelar);
            }
            catch (ErroOnline e)
            {
                Registrar("sair", "aviso de saída ao servidor falhou: " + e);
            }
        }

        // ------------------------------------------------------------------ RPC

        /// <summary>
        /// Chama uma RPC do módulo do Pipa Verse (exige sessão; renova o token antes se estiver perto de vencer, e uma
        /// vez mais se o servidor recusar o token). <paramref name="podeRepetir"/>: repetir sozinho em falha de rede —
        /// só para leitura ou pedido com pedidoId. Devolve o JSON da resposta ({} se vazia).
        /// RPC sem sessão não existe para o jogo: o Nakama só aceita sem sessão com a http_key, que não pode ir no jogo.
        /// </summary>
        public async Task<JToken> ChamarRpc(string id, JObject pedido, bool podeRepetir, CancellationToken cancelar = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id da RPC vazio", nameof(id));
            var corpo = (pedido ?? new JObject()).ToString(Formatting.None);
            var caminho = "/v2/rpc/" + Uri.EscapeDataString(id) + "?unwrap";
            var s = await GarantirSessao(cancelar);
            string txt;
            try
            {
                txt = await Enviar(caminho, corpo, "Bearer " + s.token, OperacaoOnline.Rpc, podeRepetir, cancelar);
            }
            catch (ErroOnline e) when (e.Tipo == TipoErroOnline.SessaoVencida)
            {
                // token recusado antes da hora (relógio do PC errado, servidor reiniciado com outra chave): renova e repete uma vez
                Registrar("rpc401", "token recusado em " + id + ", renovando");
                s = await RenovarSessao(cancelar);
                txt = await Enviar(caminho, corpo, "Bearer " + s.token, OperacaoOnline.Rpc, podeRepetir, cancelar);
            }
            if (string.IsNullOrWhiteSpace(txt)) return new JObject();
            try { return JToken.Parse(txt); }
            catch (JsonException) { throw new ErroOnline(TipoErroOnline.ErroServidor, TradutorErros.MsgInterno, -1, 200, "resposta não é JSON"); }
        }

        /// <summary>Igual a <see cref="ChamarRpc(string, JObject, bool, CancellationToken)"/>, já convertendo a resposta.</summary>
        public async Task<T> ChamarRpc<T>(string id, JObject pedido, bool podeRepetir, CancellationToken cancelar = default)
        {
            var j = await ChamarRpc(id, pedido, podeRepetir, cancelar);
            try { return j.ToObject<T>(); }
            catch (JsonException e) { throw new ErroOnline(TipoErroOnline.ErroServidor, TradutorErros.MsgInterno, -1, 200, "resposta fora do formato: " + e.Message); }
        }

        // ------------------------------------------------------------------ envio com repetição

        async Task<string> Enviar(string caminho, string corpo, string autorizacao, OperacaoOnline op, bool podeRepetir, CancellationToken cancelar)
        {
            int max = podeRepetir ? Math.Max(1, config.tentativas) : 1;
            for (int tentativa = 1; ; tentativa++)
            {
                cancelar.ThrowIfCancellationRequested();
                var pedido = new PedidoHttp
                {
                    metodo = "POST",
                    url = config.UrlBase + caminho,
                    corpo = corpo,
                    timeoutSegundos = config.timeoutSegundos,
                };
                if (autorizacao != null) pedido.cabecalhos["Authorization"] = autorizacao;   // rota pública: sem Authorization
                pedido.cabecalhos["Accept"] = "application/json";

                RespostaHttp r;
                try { r = await transporte.Enviar(pedido, cancelar); }
                catch (OperationCanceledException) { throw; }
                catch (Exception e) { r = RespostaHttp.FalhaDeRede(e.GetType().Name + ": " + e.Message, false); }
                if (r == null) r = RespostaHttp.FalhaDeRede("transporte devolveu null", false);
                if (r.Sucesso) return r.corpo ?? "";

                var erro = TradutorErros.Traduzir(r, op);
                var onde = CaminhoSemConsulta(caminho);
                if (erro.Transitorio && tentativa < max)
                {
                    var espera = TimeSpan.FromMilliseconds(config.esperaInicialMs * (1 << (tentativa - 1)));
                    Registrar("repete:" + onde, $"{onde}: {erro} — tentativa {tentativa}/{max}, de novo em {espera.TotalMilliseconds:0} ms");
                    await esperar(espera, cancelar);
                    continue;
                }
                if (erro.Transitorio || erro.Tipo == TipoErroOnline.ErroServidor || erro.Tipo == TipoErroOnline.SessaoVencida)
                    Registrar("falha:" + onde, $"{onde}: {erro} (tentativas: {tentativa})");
                throw erro;
            }
        }

        // ------------------------------------------------------------------ ajudantes

        void Definir(SessaoOnline s)
        {
            Sessao = s;
            s.Guardar(armazenamento, chaveSessao);
            SessaoMudou?.Invoke(s);
        }

        void Esquecer(string motivo)
        {
            if (motivo != null) Registrar("esquecer", "sessão apagada: " + motivo);
            bool tinha = Sessao != null;
            Sessao = null;
            SessaoOnline.Apagar(armazenamento, chaveSessao);
            if (tinha) SessaoMudou?.Invoke(null);
        }

        string AutorizacaoBasica()
        {
            return "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(config.serverKey + ":"));
        }

        static JObject LerObjeto(string txt, OperacaoOnline op)
        {
            try
            {
                var j = JObject.Parse(txt ?? "");
                if (string.IsNullOrEmpty((string)j["token"])) throw new JsonException("sem token");
                return j;
            }
            catch (JsonException e)
            {
                throw new ErroOnline(TipoErroOnline.ErroServidor, TradutorErros.MsgInterno, -1, 200, op + ": resposta inesperada (" + e.Message + ")");
            }
        }

        static string CaminhoSemConsulta(string caminho)
        {
            int i = caminho.IndexOf('?');
            return i < 0 ? caminho : caminho.Substring(0, i);
        }

        /// <summary>Registro com limite: a mesma chave no máximo a cada 10 s (rede caída não inunda o log).</summary>
        void Registrar(string chave, string texto)
        {
            var r = Registro;
            if (r == null) return;
            var t = agora();
            if (ultimoRegistro.TryGetValue(chave, out var antes) && (t - antes).TotalSeconds < 10) return;
            ultimoRegistro[chave] = t;
            try { r("[Online] " + texto); } catch (Exception) { }
        }
    }
}
