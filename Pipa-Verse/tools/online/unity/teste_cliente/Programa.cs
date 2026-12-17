using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace PipaVerse.Online.Teste
{
    /// <summary>
    /// Teste de ponta a ponta do cliente online (mesmos .cs do jogo) contra o servidor de verdade.
    /// Uso: dotnet run -- [caminho do servidor.json] [caminho do catalogo.json]
    /// Cria uma conta nova cliente.&lt;carimbo&gt;@teste.pv a cada rodada. Não imprime token, senha nem chave.
    /// </summary>
    public static class Programa
    {
        const string Senha = "senha-de-teste-123";
        static int falhas, total;
        static TimeSpan avanco = TimeSpan.Zero;
        static DateTimeOffset Relogio() => DateTimeOffset.UtcNow + avanco;
        static Task SemEspera(TimeSpan t, CancellationToken c) => Task.CompletedTask;

        static void Conferir(string nome, bool cond, object extra = null)
        {
            total++;
            if (cond) Console.WriteLine("  ok    " + nome);
            else { falhas++; Console.WriteLine("  FALHA " + nome + (extra != null ? "  -> " + extra : "")); }
        }

        static async Task<ErroOnline> Erro(Func<Task> f)
        {
            try { await f(); return null; }
            catch (ErroOnline e) { return e; }
        }

        public static async Task<int> Main(string[] args)
        {
            var aqui = AppContext.BaseDirectory;
            string Raiz(string rel) => Path.GetFullPath(Path.Combine(aqui, "..", "..", "..", rel));
            var caminhoCfg = args.Length > 0 ? args[0] : Raiz("../Assets/PipaVerse/Resources/Online/servidor.json");
            var caminhoCat = args.Length > 1 ? args[1] : Raiz("../../servidor/modulo/dados/catalogo.json");
            var cfg = ConfigServidor.DeJson(File.ReadAllText(caminhoCfg));
            Console.WriteLine("servidor: " + cfg.UrlBase);

            // dois itens baratos do catálogo (Coins, não de graça)
            var cat = JObject.Parse(File.ReadAllText(caminhoCat))["itens"]
                .Where(i => !(bool)i["gratis"] && (int)i["coins"] > 0 && (int)i["coins"] <= 500)
                .OrderBy(i => (int)i["coins"]).Take(2).ToList();
            string item1 = (string)cat[0]["id"], item2 = (string)cat[1]["id"];
            int preco1 = (int)cat[0]["coins"], preco2 = (int)cat[1]["coins"];
            Console.WriteLine($"itens do teste: {item1} ({preco1} Coins), {item2} ({preco2} Coins)");

            var guarda = new ArmazenamentoNaMemoria();
            var http = new TransporteHttpClient();
            var perde = new TransportePerdeResposta(http);
            var registros = 0;
            var cliente = new ClienteServidor(cfg, perde, guarda, Relogio, SemEspera);
            cliente.Registro = m => { registros++; Console.WriteLine("        registro: " + m); };
            var conta = new ContaOnline(cliente);

            long carimbo = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var email = $"cliente.{carimbo}@teste.pv";
            Console.WriteLine("conta de teste: " + email);

            Console.WriteLine("== criar conta");
            var login = await conta.CriarConta(email, Senha, "cli" + carimbo);
            Conferir("CriarConta cria a conta (contaNova = true)", login.contaNova);
            Conferir("sessão tem userId e vence no futuro", conta.UserId.Length > 0 && login.sessao.expira > Relogio().ToUnixTimeSeconds());
            Conferir("sessão guardada na chave pipaverse.online.sessao", guarda.Ler(SessaoOnline.ChavePadrao) != null);

            Console.WriteLine("== conta_estado");
            var est = await conta.Estado();
            Conferir("saldo inicial 2000 Coins / 300 Rubis", est.saldo.coins == 2000 && est.saldo.rubis == 300, $"{est.saldo.coins}/{est.saldo.rubis}");
            Conferir("itens de graça (pipa_branca, linha_50)", est.Tem("pipa_branca") && est.Tem("linha_50"));
            Conferir("equipamento inicial tipado (8 peças, pipa eq1)", est.equip.itens.Count == 8 && est.equip.pipa == "eq1", est.equip.itens.Count);
            Conferir("sem nascimento: não entra na cidade", !est.nascimentoInformado && !est.PodeEntrarNaCidade, est.bloqueio);

            Console.WriteLine("== conta_nascimento");
            var nasc = await conta.InformarNascimento(1990, 1, 1);
            Conferir("1990-01-01 -> faixa 18mais, sem bloqueio", nasc.faixa == "18mais" && nasc.bloqueio == "", nasc.faixa + " / " + nasc.bloqueio);
            var e1 = await Erro(() => conta.InformarNascimento(2010, 5, 5));
            Conferir("informar de novo é recusado em português", e1 != null && e1.Tipo == TipoErroOnline.Recusado && e1.Message.StartsWith("A data"), e1?.Message);
            est = await conta.Estado();
            Conferir("estado: nascimento informado, pode entrar, pode gastar Rubis", est.nascimentoInformado && est.PodeEntrarNaCidade && est.gastarRubis && est.faixa == "18mais");

            Console.WriteLine("== loja_comprar");
            var pedido = ContaOnline.NovoPedidoId();
            var c1 = await conta.ComprarItem(item1, MoedaOnline.Coins, pedido);
            int coins = 2000 - preco1;
            Conferir($"compra {item1}: cobrou {preco1}", c1.comprado && c1.saldo.coins == coins && c1.itens.Contains(item1), $"{c1.comprado} {c1.saldo.coins}");
            var c2 = await conta.ComprarItem(item1, MoedaOnline.Coins, pedido);
            Conferir("mesmo pedidoId repetido não cobra de novo", !c2.comprado && c2.saldo.coins == coins, $"{c2.comprado} {c2.saldo.coins}");
            var e2 = await Erro(() => conta.ComprarItem(item1, MoedaOnline.Coins, ContaOnline.NovoPedidoId()));
            Conferir("pedidoId novo para item que já tem: recusado em português", e2 != null && e2.Tipo == TipoErroOnline.Recusado && e2.Message == "Você já tem este item", e2?.Message);
            var e3 = await Erro(() => conta.ComprarItem("nao_existe", MoedaOnline.Coins, ContaOnline.NovoPedidoId()));
            Conferir("item inexistente: recusado", e3 != null && e3.Tipo == TipoErroOnline.Recusado, e3?.Message);

            Console.WriteLine("== resposta perdida na volta (a compra chegou, a rede caiu)");
            var antes = http.Enviados;
            perde.PerderQuandoUrlTiver = "loja_comprar";
            var c3 = await conta.ComprarItem(item2, MoedaOnline.Coins, ContaOnline.NovoPedidoId());
            coins -= preco2;
            Conferir("cliente repetiu sozinho com o mesmo pedidoId (2 envios)", perde.Perdidas == 1 && http.Enviados - antes == 2, http.Enviados - antes);
            Conferir($"cobrou {item2} uma vez só", !c3.comprado && c3.saldo.coins == coins && c3.itens.Contains(item2), $"{c3.comprado} {c3.saldo.coins}");

            Console.WriteLine("== rubi_para_coin");
            var pc = ContaOnline.NovoPedidoId();
            var r1 = await conta.RubiParaCoin(5, pc);
            coins += 5 * est.coinsPorRubi;
            Conferir("5 Rubis viram " + 5 * est.coinsPorRubi + " Coins", r1.convertido && r1.saldo.rubis == 295 && r1.saldo.coins == coins, $"{r1.saldo.coins}/{r1.saldo.rubis}");
            var r2 = await conta.RubiParaCoin(5, pc);
            Conferir("mesmo pedidoId não converte de novo", !r2.convertido && r2.saldo.rubis == 295 && r2.saldo.coins == coins);

            Console.WriteLine("== renovar sessão");
            var tokenAntes = cliente.Sessao.token;
            await Task.Delay(1100);   // o token novo precisa de outro segundo para ser diferente
            var nova = await cliente.RenovarSessao();
            Conferir("RenovarSessao troca o token", nova.token != tokenAntes && cliente.Sessao == nova);
            Conferir("token novo foi guardado", SessaoOnline.Carregar(guarda).token == nova.token);
            avanco = TimeSpan.FromSeconds(nova.expira - DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 60);   // faltando 1 min
            await Task.Delay(1100);
            tokenAntes = cliente.Sessao.token;
            est = await conta.Estado();
            Conferir("perto de vencer: Estado() renova sozinho antes de chamar", cliente.Sessao.token != tokenAntes && est.saldo.coins == coins);
            avanco = TimeSpan.Zero;

            Console.WriteLine("== abrir o jogo de novo (sessão guardada)");
            var conta2 = new ContaOnline(new ClienteServidor(cfg, http, guarda, Relogio, SemEspera));
            Conferir("RetomarSessao acha a sessão", conta2.RetomarSessao() && conta2.UserId == conta.UserId);
            est = await conta2.Estado();
            Conferir("estado com a sessão retomada", est.saldo.coins == coins && est.saldo.rubis == 295);

            Console.WriteLine("== sair");
            var copiaSessao = guarda.Ler(SessaoOnline.ChavePadrao);
            await conta2.Sair();
            Conferir("Sair apaga a sessão guardada", !conta2.Logado && guarda.Ler(SessaoOnline.ChavePadrao) == null);
            var e4 = await Erro(() => conta2.Estado());
            Conferir("depois de sair: SemSessao", e4 != null && e4.Tipo == TipoErroOnline.SemSessao, e4?.Tipo);
            var velho = new ArmazenamentoNaMemoria();
            velho.Gravar(SessaoOnline.ChavePadrao, copiaSessao);
            var cliVelho = new ClienteServidor(cfg, http, velho, Relogio, SemEspera);
            cliVelho.CarregarSessaoGuardada();
            var e5 = await Erro(() => cliVelho.RenovarSessao());
            Conferir("refresh token de quem saiu é recusado (SessaoVencida) e apagado", e5 != null && e5.Tipo == TipoErroOnline.SessaoVencida && velho.Ler(SessaoOnline.ChavePadrao) == null, e5?.ToString());

            Console.WriteLine("== entrar de novo");
            var conta3 = new ContaOnline(new ClienteServidor(cfg, http, new ArmazenamentoNaMemoria(), Relogio, SemEspera));
            var l3 = await conta3.Entrar(email, Senha);
            Conferir("Entrar na conta existente (contaNova = false)", !l3.contaNova && conta3.UserId == conta.UserId);
            est = await conta3.Estado();
            Conferir("saldo e itens continuam lá", est.saldo.coins == coins && est.saldo.rubis == 295 && est.Tem(item1) && est.Tem(item2), $"{est.saldo.coins}/{est.saldo.rubis}");
            var l4 = await conta3.CriarConta(email, Senha);
            Conferir("CriarConta com e-mail e senha que já existem só entra (contaNova = false)", !l4.contaNova);

            Console.WriteLine("== erros traduzidos");
            var c4 = new ContaOnline(new ClienteServidor(cfg, http, new ArmazenamentoNaMemoria(), Relogio, SemEspera));
            var e6 = await Erro(() => c4.Entrar(email, "senha-errada-999"));
            Conferir("senha errada -> SenhaErrada", e6 != null && e6.Tipo == TipoErroOnline.SenhaErrada, e6?.ToString());
            Console.WriteLine("        jogador vê: " + e6?.Message);
            var e7 = await Erro(() => c4.Entrar("ninguem." + carimbo + "@teste.pv", Senha));
            Conferir("e-mail sem conta -> ContaNaoExiste", e7 != null && e7.Tipo == TipoErroOnline.ContaNaoExiste, e7?.ToString());
            Console.WriteLine("        jogador vê: " + e7?.Message);
            var e8 = await Erro(() => c4.CriarConta(email, "outra-senha-123"));
            Conferir("criar com e-mail que já tem conta (senha diferente) -> ContaJaExiste", e8 != null && e8.Tipo == TipoErroOnline.ContaJaExiste, e8?.ToString());
            var e9 = await Erro(() => c4.CriarConta("x" + carimbo + "@teste.pv", Senha, "cli" + carimbo));
            Conferir("apelido já usado -> ApelidoEmUso", e9 != null && e9.Tipo == TipoErroOnline.ApelidoEmUso, e9?.ToString());
            var e10 = await Erro(() => c4.Entrar(email, "curta"));
            Conferir("senha curta -> DadosInvalidos sem ir ao servidor", e10 != null && e10.Tipo == TipoErroOnline.DadosInvalidos);
            var e11 = await Erro(() => c4.Cliente.AutenticarDispositivo("aparelho-" + carimbo));
            Conferir("login por dispositivo: servidor recusa -> NaoPermitido", e11 != null && e11.Tipo == TipoErroOnline.NaoPermitido, e11?.ToString());
            Console.WriteLine("        jogador vê: " + e11?.Message);

            Console.WriteLine("== sem internet (porta fechada) e repetição");
            var cfgFora = ConfigServidor.DeJson("{\"url\":\"https://127.0.0.1:9\",\"serverKey\":\"x\",\"timeoutSegundos\":3,\"tentativas\":3}");
            var httpFora = new TransporteHttpClient();
            var cFora = new ContaOnline(new ClienteServidor(cfgFora, httpFora, new ArmazenamentoNaMemoria(), Relogio, SemEspera));
            var e12 = await Erro(() => cFora.Entrar(email, Senha));
            Conferir("sem resposta -> SemInternet depois de 3 tentativas", e12 != null && e12.Tipo == TipoErroOnline.SemInternet && httpFora.Enviados == 3, $"{e12?.Tipo} {httpFora.Enviados}");
            Console.WriteLine("        jogador vê: " + e12?.Message);
            var e13 = TradutorErros.Traduzir(new RespostaHttp { status = 502, corpo = "Bad Gateway" }, OperacaoOnline.Rpc);
            Conferir("502 do proxy -> ServidorFora (transitório)", e13.Tipo == TipoErroOnline.ServidorFora && e13.Transitorio);

            Console.WriteLine($"\nRESULTADO: {total - falhas}/{total} ok, {falhas} falhas (registros de anomalia: {registros})");
            return falhas == 0 ? 0 : 1;
        }
    }
}
