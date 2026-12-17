# T5: edições pontuais no Inventario.cs (arquivo passado no argumento). Cada trecho precisa existir uma vez só.
import sys
p = sys.argv[1]
s = open(p, encoding="utf-8").read()

def rep(a, b, n=1):
    global s
    assert s.count(a) == n, (a[:90], s.count(a))
    s = s.replace(a, b)

rep('''aba = loja == "pipas" ? "loja" : loja == null''', '''aba = loja == "pipas" ? "pipas" : loja == null''')
rep('''                : loja == "pipas" ? "Peças, linhas e carretéis níveis 1–4 (comércio da Vila). Compra com Reelo Coins ou Reelo Rubi."''',
    '''                : loja == "pipas" ? "Pipas, baús, carretéis, linhas e peças níveis 1–4 (comércio da Vila). Compra com Reelo Coins ou Reelo Rubi."''')
rep('''            string nome = e.tipo == "linha" ? $"Linha nível {e.nivel} · {e.metros:0} m" : e.tipo == "carretel" ? $"Carretel nível {e.nivel}" : e.nome;''',
    '''            string nome = e.tipo == "linha" ? $"Linha nível {e.nivel} · {e.metros:0} m" : e.tipo == "carretel" ? $"{CarreteisQuebrada.Nome(e.nivel)} nível {e.nivel}" : e.nome;   // 18/11 (T5): latinha, PET, lata, carretilha''')
rep('''                    sb.Append($"Capacidade {Equip.Capacidade(e.nivel)} m. ");''',
    '''                    sb.Append($"{CarreteisQuebrada.Nome(e.nivel)}: capacidade {Equip.Capacidade(e.nivel)} m. ");   // 18/11 (T5)''')

a = s.index('''        /// <summary>Reelo Pipas da Vila do Alto (Bíblia P3''')
b = s.index('''        // bicicletaria e loja de skate: InventarioRodas.cs (17/10/2026)''')
novo = open(sys.argv[2], encoding="utf-8").read()
s = s[:a] + novo + s[b:]

rep('''            if (it.oferta == "recuperar")
            {''', '''            if (it.oferta == "gratis")   // 18/11/2026 (T5): pipa básica grátis para quem ficou sem pipa
            {
                bool pode = Equip.SemPipaParaSoltar(Eq);
                estadoSel.text = pode ? "Grátis" : "Você já tem pipa na bag"; estadoSel.color = pode ? Pv.VerdeTexto : Pv.Mudo;
                Botao1(pode ? "Pegar grátis" : "Já tem pipa na bag", pode ? Pv.Verde : Pv.Papel, pode, () => Fazer(() =>
                {
                    var p = Equip.PegarPipaGratis(Eq, out var m);
                    return (p != null, m);
                }));
                return;
            }
            if (it.oferta == "recuperar")
            {''')
rep('''            return (true, $"{Equip.NomeTipo(tipo)} nível {nivel} comprado — está na sua bag." + (rubis ? " Protegido contra captura." : ""));''',
    '''            string oque = tipo == "carretel" ? CarreteisQuebrada.Nome(nivel) : Equip.NomeTipo(tipo);   // 18/11 (T5)
            return (true, $"{oque} nível {nivel} comprado — está na sua bag." + (rubis ? " Protegido contra captura." : ""));''')
open(p, "w", encoding="utf-8").write(s)
print("ok")
