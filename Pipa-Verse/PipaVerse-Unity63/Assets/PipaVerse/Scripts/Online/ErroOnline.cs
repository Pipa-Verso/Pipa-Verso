using System;
using Newtonsoft.Json.Linq;

namespace PipaVerse.Online
{
    /// <summary>Tipo do erro, para a tela decidir o que fazer (tentar de novo, voltar ao login, só avisar).</summary>
    public enum TipoErroOnline
    {
        /// <summary>Nada voltou do servidor (sem internet, DNS, conexão recusada).</summary>
        SemInternet,
        /// <summary>O servidor não respondeu a tempo.</summary>
        TempoEsgotado,
        /// <summary>Servidor fora do ar ou em manutenção (502/503/504, UNAVAILABLE).</summary>
        ServidorFora,
        /// <summary>E-mail ou senha errados.</summary>
        SenhaErrada,
        /// <summary>Não existe conta com este e-mail.</summary>
        ContaNaoExiste,
        /// <summary>O e-mail já tem conta (ao criar).</summary>
        ContaJaExiste,
        /// <summary>O apelido (username) já é de outra pessoa.</summary>
        ApelidoEmUso,
        /// <summary>Dado digitado inválido (senha curta, e-mail mal escrito...).</summary>
        DadosInvalidos,
        /// <summary>A sessão venceu e não deu para renovar: voltar à tela de login.</summary>
        SessaoVencida,
        /// <summary>Chamou algo que exige login sem estar logado.</summary>
        SemSessao,
        /// <summary>O servidor não deixa (conta bloqueada, responsável não liberou, login não permitido).</summary>
        NaoPermitido,
        /// <summary>A regra do jogo recusou (sem saldo, já tem o item...). A mensagem do servidor já é para o jogador.</summary>
        Recusado,
        /// <summary>Muitas tentativas seguidas.</summary>
        MuitasTentativas,
        /// <summary>Outro pedido mudou os dados ao mesmo tempo (ABORTED); repetir com o MESMO pedidoId é seguro.</summary>
        Conflito,
        /// <summary>Erro interno do servidor.</summary>
        ErroServidor,
        Desconhecido,
    }

    /// <summary>O que o cliente estava fazendo quando o erro veio (o mesmo código quer dizer coisas diferentes).</summary>
    public enum OperacaoOnline { Entrar, CriarConta, EntrarPorDispositivo, RenovarSessao, Sair, Rpc }

    /// <summary>
    /// Erro do online já traduzido. <see cref="Exception.Message"/> é a frase em português para mostrar ao jogador;
    /// o resto (código gRPC, status HTTP, texto original) é para o registro.
    /// </summary>
    public sealed class ErroOnline : Exception
    {
        public TipoErroOnline Tipo { get; }
        /// <summary>Código gRPC que o Nakama mandou (-1 = não veio).</summary>
        public int CodigoGrpc { get; }
        /// <summary>Status HTTP (0 = nenhuma resposta).</summary>
        public int StatusHttp { get; }
        /// <summary>Texto original do servidor (pode estar em inglês; não mostrar ao jogador).</summary>
        public string MensagemServidor { get; }

        /// <summary>Frase para o jogador (o mesmo que Message).</summary>
        public string MensagemJogador => Message;

        /// <summary>Vale repetir sozinho (falha de rede/servidor ou conflito)?</summary>
        public bool Transitorio =>
            Tipo == TipoErroOnline.SemInternet || Tipo == TipoErroOnline.TempoEsgotado ||
            Tipo == TipoErroOnline.ServidorFora || Tipo == TipoErroOnline.Conflito;

        public ErroOnline(TipoErroOnline tipo, string mensagemJogador, int codigoGrpc = -1, int statusHttp = 0, string mensagemServidor = "")
            : base(mensagemJogador)
        {
            Tipo = tipo;
            CodigoGrpc = codigoGrpc;
            StatusHttp = statusHttp;
            MensagemServidor = mensagemServidor ?? "";
        }

        public override string ToString() => $"{Tipo} (grpc {CodigoGrpc}, http {StatusHttp}): {MensagemServidor}";
    }

    /// <summary>Tradução das respostas de erro do Nakama (código gRPC ou status HTTP) para o jogador.</summary>
    public static class TradutorErros
    {
        public const string MsgSemInternet = "Sem conexão com a internet. Confira sua rede e tente de novo.";
        public const string MsgTempo = "O servidor demorou para responder. Tente de novo.";
        public const string MsgFora = "O servidor do Pipa Verse está fora do ar agora. Tente daqui a pouco.";
        public const string MsgSessao = "Sua sessão expirou. Entre de novo com seu e-mail e senha.";
        public const string MsgSemSessao = "Você precisa entrar na sua conta primeiro.";
        public const string MsgInterno = "Deu um erro no servidor. Tente de novo mais tarde.";
        public const string MsgMuitas = "Muitas tentativas seguidas. Espere um pouco e tente de novo.";

        /// <summary>Transforma uma resposta que não deu certo em <see cref="ErroOnline"/>.</summary>
        public static ErroOnline Traduzir(RespostaHttp r, OperacaoOnline op)
        {
            if (r.falhaDeRede)
                return r.tempoEsgotado
                    ? new ErroOnline(TipoErroOnline.TempoEsgotado, MsgTempo, -1, 0, r.detalhe)
                    : new ErroOnline(TipoErroOnline.SemInternet, MsgSemInternet, -1, 0, r.detalhe);

            int codigo = -1;
            string msg = "";
            try
            {
                if (!string.IsNullOrWhiteSpace(r.corpo) && r.corpo.TrimStart().StartsWith("{"))
                {
                    var j = JObject.Parse(r.corpo);
                    codigo = (int?)j["code"] ?? -1;
                    msg = (string)j["message"] ?? (string)j["error"] ?? "";
                }
                // rotas do beta, trava geral e suspensão: o "message" é um TEXTO JSON {"erro","mensagem"} (CONTRATO_BETA.md)
                if (msg.TrimStart().StartsWith("{"))
                {
                    var e = JObject.Parse(msg);
                    var texto = (string)e["mensagem"];
                    if (!string.IsNullOrWhiteSpace(texto))
                    {
                        if (codigo < 0) codigo = CodigoDoStatus(r.status);
                        var tipo = codigo == 8 ? TipoErroOnline.MuitasTentativas : codigo == 7 ? TipoErroOnline.NaoPermitido : TipoErroOnline.Recusado;
                        return new ErroOnline(tipo, texto.Trim(), codigo, r.status, ((string)e["erro"] ?? "") + ": " + msg);
                    }
                }
            }
            catch (Exception) { /* corpo que não é JSON: proxy (Caddy) respondendo no lugar do Nakama */ }
            if (codigo < 0) codigo = CodigoDoStatus(r.status);
            return Traduzir(codigo, r.status, msg, op);
        }

        /// <summary>Tradução pelo código gRPC (público para testes).</summary>
        public static ErroOnline Traduzir(int codigo, int status, string msg, OperacaoOnline op)
        {
            string m = msg ?? "";
            string baixo = m.ToLowerInvariant();
            bool login = op == OperacaoOnline.Entrar || op == OperacaoOnline.CriarConta || op == OperacaoOnline.EntrarPorDispositivo;

            // O Nakama devolve 503/UNAVAILABLE quando todas as salas públicas estão cheias.
            // Nesse caso o servidor está saudável; preserve a mensagem funcional para o jogador.
            if (op == OperacaoOnline.Rpc && status == 503 && baixo.Contains("nenhuma sala") && baixo.Contains("vaga"))
                return Recusado(codigo, status, m);

            // proxy sem Nakama atrás
            if (status == 502 || status == 503 || status == 504 || codigo == 14)
                return new ErroOnline(TipoErroOnline.ServidorFora, MsgFora, codigo, status, m);

            switch (codigo)
            {
                case 4:  // DEADLINE_EXCEEDED
                    return new ErroOnline(TipoErroOnline.TempoEsgotado, MsgTempo, codigo, status, m);
                case 16: // UNAUTHENTICATED
                    if (op == OperacaoOnline.Entrar)
                        return new ErroOnline(TipoErroOnline.SenhaErrada, "E-mail ou senha errados.", codigo, status, m);
                    if (op == OperacaoOnline.CriarConta)
                        return new ErroOnline(TipoErroOnline.ContaJaExiste, "Este e-mail já tem conta. Entre com a senha dele ou use outro e-mail.", codigo, status, m);
                    if (baixo.Contains("server key"))
                        return new ErroOnline(TipoErroOnline.ErroServidor, "O jogo não conseguiu falar com o servidor (configuração). Atualize o jogo.", codigo, status, m);
                    return new ErroOnline(TipoErroOnline.SessaoVencida, MsgSessao, codigo, status, m);
                case 5:  // NOT_FOUND
                    if (login) return new ErroOnline(TipoErroOnline.ContaNaoExiste, "Não existe conta com este e-mail. Crie uma conta nova.", codigo, status, m);
                    if (baixo.Contains("rpc function not found"))
                        return new ErroOnline(TipoErroOnline.ErroServidor, "Esta função ainda não existe no servidor. Atualize o jogo.", codigo, status, m);
                    return Recusado(codigo, status, m);
                case 6:  // ALREADY_EXISTS
                    if (baixo.Contains("username"))
                        return new ErroOnline(TipoErroOnline.ApelidoEmUso, "Este apelido já é de outra pessoa. Escolha outro.", codigo, status, m);
                    if (login) return new ErroOnline(TipoErroOnline.ContaJaExiste, "Este e-mail já tem conta.", codigo, status, m);
                    return Recusado(codigo, status, m);
                case 3:  // INVALID_ARGUMENT
                    if (login || op == OperacaoOnline.RenovarSessao) return new ErroOnline(TipoErroOnline.DadosInvalidos, DadoInvalido(baixo), codigo, status, m);
                    return Recusado(codigo, status, m);
                case 7:  // PERMISSION_DENIED
                    if (baixo.Contains("banned"))
                        return new ErroOnline(TipoErroOnline.NaoPermitido, "Esta conta está bloqueada. Fale com o suporte.", codigo, status, m);
                    if (op == OperacaoOnline.EntrarPorDispositivo)
                        return new ErroOnline(TipoErroOnline.NaoPermitido, "Entrar sem conta não está liberado. Crie uma conta com seu e-mail.", codigo, status, m);
                    return new ErroOnline(TipoErroOnline.NaoPermitido, PortuguesOu(m, "Você não tem permissão para isso."), codigo, status, m);
                case 8:  // RESOURCE_EXHAUSTED
                    return new ErroOnline(TipoErroOnline.MuitasTentativas, MsgMuitas, codigo, status, m);
                case 9:  // FAILED_PRECONDITION
                    return Recusado(codigo, status, m);
                case 10: // ABORTED
                    return new ErroOnline(TipoErroOnline.Conflito, PortuguesOu(m, "Não deu para concluir agora. Tente de novo."), codigo, status, m);
                case 12: // UNIMPLEMENTED
                    return new ErroOnline(TipoErroOnline.ErroServidor, "Esta função ainda não existe no servidor. Atualize o jogo.", codigo, status, m);
                case 13: // INTERNAL
                case 2:  // UNKNOWN
                    return new ErroOnline(TipoErroOnline.ErroServidor, MsgInterno, codigo, status, m);
            }
            if (status == 429) return new ErroOnline(TipoErroOnline.MuitasTentativas, MsgMuitas, codigo, status, m);
            if (status >= 500) return new ErroOnline(TipoErroOnline.ErroServidor, MsgInterno, codigo, status, m);
            return new ErroOnline(TipoErroOnline.Desconhecido, "Algo deu errado com o online. Tente de novo.", codigo, status, m);
        }

        /// <summary>Código gRPC equivalente ao status HTTP (quando o corpo não trouxe código).</summary>
        public static int CodigoDoStatus(int status)
        {
            switch (status)
            {
                case 400: return 3;
                case 401: return 16;
                case 403: return 7;
                case 404: return 5;
                case 409: return 6;
                case 429: return 8;
                case 501: return 12;
                case 503: return 14;
                case 504: return 4;
                default: return status >= 500 ? 13 : 2;
            }
        }

        /// <summary>Recusa de regra do jogo: o módulo do Pipa Verse já escreve em português para o jogador.</summary>
        static ErroOnline Recusado(int codigo, int status, string m)
        {
            return new ErroOnline(TipoErroOnline.Recusado, PortuguesOu(m, "O servidor recusou o pedido."), codigo, status, m);
        }

        static string DadoInvalido(string baixo)
        {
            if (baixo.Contains("password")) return "A senha precisa ter pelo menos 8 caracteres.";
            if (baixo.Contains("email")) return "E-mail inválido. Confira o que você digitou.";
            if (baixo.Contains("username")) return "Apelido inválido: use só letras e números, sem espaços.";
            if (baixo.Contains("device")) return "Não foi possível identificar este aparelho.";
            if (baixo.Contains("refresh")) return MsgSessao;
            return "Algum dado está inválido. Confira e tente de novo.";
        }

        /// <summary>
        /// As mensagens do módulo do Pipa Verse são em português; as do próprio Nakama, em inglês. Texto que parece
        /// inglês (ou vazio) vira a frase padrão. Primeira letra maiúscula.
        /// </summary>
        static string PortuguesOu(string m, string padrao)
        {
            if (string.IsNullOrWhiteSpace(m) || PareceIngles(m)) return padrao;
            m = m.Trim();
            return char.ToUpperInvariant(m[0]) + m.Substring(1);
        }

        static bool PareceIngles(string m)
        {
            string b = " " + m.ToLowerInvariant() + " ";
            string[] marcas = { " the ", " is ", " not ", " invalid", " required", " must ", " found", " error", " failed", " already ", " user " };
            foreach (var x in marcas) if (b.Contains(x)) return true;
            return false;
        }
    }
}
