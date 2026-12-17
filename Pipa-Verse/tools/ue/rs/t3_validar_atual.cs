// bash tools/rs.sh t3_validar_atual.cs
// Script.Run também funciona em console, a partir da raiz do repositório.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
#if T3_LOCAL
using Newtonsoft.Json.Linq;
using PipaVerse.Online;
#else
using System.Diagnostics;

public static class Script
{
    static string Trecho(string fonte, string inicio, string fim)
    {
        int i = fonte.IndexOf(inicio, StringComparison.Ordinal);
        int j = i < 0 ? -1 : fonte.IndexOf(fim, i + inicio.Length, StringComparison.Ordinal);
        if (j < 0 || fonte.LastIndexOf(inicio, StringComparison.Ordinal) != i)
            throw new InvalidOperationException("Rever contrato do lobby em " + inicio);
        return fonte.Substring(i, j - i);
    }

    static string Executar(string dotnet, string pasta, string args)
    {
        var info = new ProcessStartInfo(dotnet, args) {
            WorkingDirectory = pasta, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        info.EnvironmentVariables["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        using (var p = Process.Start(info))
        {
            var saida = p.StandardOutput.ReadToEndAsync();
            var erro = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(30000)) { p.Kill(); p.WaitForExit(); throw new TimeoutException("T3"); }
            string texto = (saida.Result + erro.Result).Trim();
            if (p.ExitCode != 0) throw new InvalidOperationException("T3 falhou " + texto);
            return texto;
        }
    }

    public static string Run()
    {
        var raiz = new DirectoryInfo(Directory.GetCurrentDirectory());
        const string teste = "tools/ue/rs/t3_validar_atual.cs";
        while (raiz != null && !File.Exists(Path.Combine(raiz.FullName, teste))) raiz = raiz.Parent;
        if (raiz == null) throw new DirectoryNotFoundException(teste);
        string src = Path.Combine(raiz.FullName, "PipaVerse-Unity63/Assets/PipaVerse/Scripts");
        string lobby = File.ReadAllText(Path.Combine(src, "Lobby/LobbyOnline.cs")).Replace("\r", "");
        // Métodos intactos. Mudanças nos delimitadores devem falhar antes da execução.
        string metodos = Trecho(lobby, "List<JObject> Membros =>", "int Limite =>")
            + Trecho(lobby, "void AplicarGrupo(JObject g)", "readonly List<GameObject> extrasPalco")
            + Trecho(lobby, "bool LocalDaConta(", "string TrocarPagasSemPosse(")
            + Trecho(lobby, "string TrocarPagasSemPosse(", "\n        }\n") + "\n        }\n";
        string codigo = File.ReadAllText(Path.Combine(raiz.FullName, teste))
            .Replace("/*LOBBY" + "*/", metodos);

        // csc direto, sem MSBuild, NuGet, restauração ou escrita no projeto.
        string home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet");
        string sdk = Directory.GetDirectories(Path.Combine(home, "sdk"))
            .Where(d => File.Exists(Path.Combine(d, "Roslyn/bincore/csc.dll")))
            .OrderByDescending(d => new Version(Path.GetFileName(d).Split('-')[0])).First();
        string roslyn = Path.Combine(sdk, "Roslyn/bincore");
        string major = Path.GetFileName(sdk).Split('.')[0];
        string pack = Directory.GetDirectories(Path.Combine(home, "packs/Microsoft.NETCore.App.Ref"),
            major + ".*").OrderByDescending(d => new Version(Path.GetFileName(d))).First();
        string referencias = Path.Combine(pack, "ref/net" + major + ".0");
        string pasta = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t3-" + Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            File.WriteAllText(Path.Combine(pasta, "Teste.cs"), codigo);
            File.Copy(Path.Combine(sdk, "Newtonsoft.Json.dll"), Path.Combine(pasta, "Newtonsoft.Json.dll"));
            File.Copy(Path.Combine(roslyn, "csc.runtimeconfig.json"), Path.Combine(pasta, "Teste.runtimeconfig.json"));
            string dotnet = Path.Combine(home, "dotnet.exe");
            string refs = string.Join(" ", Directory.GetFiles(referencias, "*.dll").Select(f => "-r:\"" + f + "\""));
            Executar(dotnet, pasta, "\"" + roslyn + "/csc.dll\" -nologo -noconfig -nostdlib -define:T3_LOCAL "
                + "-out:Teste.dll -r:Newtonsoft.Json.dll " + refs + " Teste.cs \"" + src + "/Online/ErroOnline.cs\" \""
                + src + "/Online/TransporteHttp.cs\"");
            return Executar(dotnet, pasta, "Teste.dll");
        }
        finally { Directory.Delete(pasta, true); }
    }
}
#endif

#if T3_LOCAL
// Somente fronteiras locais. Nenhuma referência ao editor, transporte ativo ou persistência.
class Teste
{
    class EstadoDemo { public string nome = "Teste", contaOnline = "eu", avatarGenies = "online"; }
    static class EntradaOnline { public static string ContaAnterior = ""; }
    enum PublicoPeca { Unissex, Masculino, Feminino }
    class Peca
    {
        public string id, categoria = "camisa";
        public int precoLoja;
        public bool noCatalogo = true;
        public PublicoPeca publico;
    }
    class CatalogoAvatar
    {
        public static readonly CatalogoAvatar Instancia = new CatalogoAvatar();
        public List<Peca> entradas = new List<Peca>();
        public Peca Entrada(string id) => entradas.FirstOrDefault(e => e.id == id);
    }
    class Painel { public bool activeSelf = true; public Painel gameObject => this; public string text; }
    class Espelho { public bool Aberto = false; }
    readonly Espelho espelho = new Espelho();
    readonly Painel camadaJanela = new Painel(), txtApelidoPerfil = new Painel(), txtIdent = new Painel();
    Painel janela, janelaDoConvite;
    string meuId = "eu", meuApelido = "", conviteNaJanela, apelidoNaJanela, titulo, aviso, corpo;
    JObject grupo;
    HashSet<string> membrosAntes = new HashSet<string>(), pendentesAntes = new HashSet<string>();
    readonly HashSet<string> convitesVistos = new HashSet<string>(), minhaBag = new HashSet<string>();
    readonly Dictionary<string, long> venceConvite = new Dictionary<string, long>();
    void Toast(string t) => aviso = t;
    void Janela(string t, Action<Painel> conteudo, Action voltar) { titulo = t; conteudo(janela); }
    void ParagrafoJ(Painel p, string t) => corpo = t;
    void AbrirAmigos() {}
    void AtualizarSocial() {}
    void AtualizarPalco() {}
    void Saldo() {}
    void AbrirConviteRecebido(string dono, string apelido) => throw new Exception("Convite inesperado");

    /*LOBBY*/

    static void Exigir(bool ok, string caso)
    {
        if (!ok) throw new Exception(caso);
    }

    void Convite(long agora, bool aceito, string esperado, string texto)
    {
        janela = janelaDoConvite = new Painel();
        conviteNaJanela = "a";
        apelidoNaJanela = "Ana";
        var membros = new JArray(new JObject { ["id"] = "eu" });
        AplicarGrupo(new JObject { ["agora"] = 1000, ["membros"] = membros,
            ["pendentes"] = new JArray(new JObject { ["id"] = "a", ["vence"] = 61000 }) });
        Exigir(titulo == null && aviso == null && conviteNaJanela == "a" && venceConvite["a"] == 61000, "Pendente");
        if (aceito) membros.Add(new JObject { ["id"] = "a", ["apelido"] = "Ana" });
        var resposta = new JObject { ["agora"] = agora, ["membros"] = membros, ["pendentes"] = new JArray() };
        AplicarGrupo(resposta);
        Exigir(titulo == esperado && corpo == texto && aviso == (aceito ? "Ana entrou no grupo" : esperado)
            && conviteNaJanela == null && !venceConvite.ContainsKey("a"), esperado + " recebeu " + titulo + " / " + aviso);
        titulo = aviso = null;
        AplicarGrupo(resposta);
        Exigir(titulo == null && aviso == null, "Resultado repetido em nova consulta");
    }

    void Avatar()
    {
        var local = new EstadoDemo { avatarGenies = "historia" };
        var online = new EstadoDemo();
        Exigir(LocalDaConta(local, online), "Conta correspondente");
        Exigir(!LocalDaConta(local, null), "Sem snapshot online");
        online.avatarGenies = "";
        Exigir(!LocalDaConta(local, online), "Somente História");
        online.avatarGenies = "online";
        local.contaOnline = "outra";
        EntradaOnline.ContaAnterior = "eu";
        Exigir(!LocalDaConta(local, online), "Outra conta");
        local.contaOnline = "";
        Exigir(LocalDaConta(local, online), "Legado confirmado");
        EntradaOnline.ContaAnterior = "outra";
        Exigir(!LocalDaConta(local, online), "Legado sem prova");

        CatalogoAvatar.Instancia.entradas.AddRange(new[] {
            new Peca { id = "paga", precoLoja = 5, publico = PublicoPeca.Feminino },
            new Peca { id = "unissex" }, new Peca { id = "gratis", publico = PublicoPeca.Feminino },
            new Peca { id = "bag", precoLoja = 8, categoria = "calca" },
            new Peca { id = "sem", precoLoja = 7, categoria = "bone" }
        });
        minhaBag.Add("bag");
        var ficha = new JObject { ["cor"] = "azul", ["equippedAssetIds"] = new JArray("paga", "bag", "sem") };
        string resultado = TrocarPagasSemPosse(ficha.ToString(), out int n);
        ficha["equippedAssetIds"] = new JArray("gratis", "bag");
        Exigir(n == 2 && JToken.DeepEquals(ficha, JObject.Parse(resultado)), "Troca e posse de peças");
        Exigir(TrocarPagasSemPosse(resultado, out n) == resultado && n == 0, "Ficha já válida");
    }

    static void Vaga()
    {
        const string msg = "Nenhuma sala pública tem vaga para o grupo inteiro agora. Tente de novo em instantes.";
        var r = new RespostaHttp { status = 503, corpo = new JObject { ["code"] = 14, ["message"] = msg }.ToString() };
        var e = TradutorErros.Traduzir(r, OperacaoOnline.Rpc);
        Exigir(e.Tipo == TipoErroOnline.Recusado && e.MensagemJogador == msg && !e.Transitorio
            && e.CodigoGrpc == 14 && e.StatusHttp == 503, "RPC sem vaga");
        Exigir(TradutorErros.Traduzir(r, OperacaoOnline.Entrar).Tipo == TipoErroOnline.ServidorFora, "503 fora de RPC");
        r.corpo = "Service unavailable";
        Exigir(TradutorErros.Traduzir(r, OperacaoOnline.Rpc).Tipo == TipoErroOnline.ServidorFora, "503 genérico");
    }

    static void Main()
    {
        new Teste().Convite(60999, false, "Convite recusado", "Ana recusou o convite.");
        new Teste().Convite(61000, false, "Convite vencido", "Ana não respondeu em 60 segundos. O convite venceu.");
        new Teste().Convite(61001, true, "Convite aceito", "Ana entrou no grupo.");
        new Teste().Avatar();
        Vaga();
        Console.WriteLine("T3 OK | convite | avatar | vaga");
    }
}
#endif
