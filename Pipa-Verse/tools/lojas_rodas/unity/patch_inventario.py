# 17/10/2026: Inventario.cs vira partial; a bicicletaria antiga sai daqui (agora em InventarioRodas.cs, com abas, peças e skate).
import io, os, re
os.chdir(os.path.dirname(os.path.abspath(__file__)))
s = io.open("backup/Inventario.cs", encoding="utf-8").read()

def troca(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a)
    s = s.replace(a, b)

troca("    public class Inventario : MonoBehaviour", "    public partial class Inventario : MonoBehaviour")

# bloco antigo da bicicletaria (Vagas, OfertasBike, ultimaMsg, DetalheBike) -> InventarioRodas.cs
i = s.index("        // ------------------------------------------------------------ bicicletaria (16/10/2026, Bíblia P1)")
j = s.index("        List<Equip.OfertaBau> ofertasBau;")
s = s[:i] + "        // bicicletaria e loja de skate: InventarioRodas.cs (17/10/2026)\n\n" + s[j:]

troca('''            mensagem = Pv.Texto(painel, "msg", "", 13, Pv.Mudo);''',
'''            CriarAbas();   // 17/10/2026: abas da bicicletaria e da loja de skate (InventarioRodas.cs)
            mensagem = Pv.Texto(painel, "msg", "", 13, Pv.Mudo);''')

troca('''        public void Abrir(string loja = null)
        {
            modoLoja = loja;''',
'''        public void Abrir(string loja = null)
        {
            if (loja != modoLoja) aba = "manobras";
            modoLoja = loja;''')
troca('''loja == "bicicletaria" ? "Bicicletaria · manobras e visual" : "Barbearia da Quebrada";''',
'''loja == "bicicletaria" ? "Reelo Bikes · manobras, peças e visual" : loja == "skate" ? "Reelo Skate · manobras, peças e visual" : "Barbearia da Quebrada";''')
troca('''                : loja == "bicicletaria" ? Vagas()''',
'''                : loja == "bicicletaria" ? Vagas()
                : loja == "skate" ? VagasSkate()''')

troca('''            if (modoLoja == "bicicletaria") { itens.AddRange(OfertasBike()); return itens; }''',
'''            if (modoLoja == "bicicletaria") { itens.AddRange(OfertasBike()); return itens; }
            if (modoLoja == "skate") { itens.AddRange(OfertasSkate()); return itens; }''')

troca('''            float topoLista = cena ? -76f : -66f;''',
'''            float topoLista = cena ? -76f : -66f;
            topoLista -= PosicionarAbas(topoLista);   // abas das lojas de bike/skate entre o título e a grade''')

troca('''            fundosCartao.Clear();
            saldo.text''', '''            fundosCartao.Clear();
            AtualizarAbas();
            saldo.text''')

troca('''            if (modoLoja == "bicicletaria") { DetalheBike(it); return; }''',
'''            if (modoLoja == "bicicletaria") { DetalheBike(it); return; }
            if (modoLoja == "skate") { DetalheSkate(it); return; }''')

troca('''            if (it.oferta == "manobra") return Bike.Equipada(Bk, it.uid);
            if (it.oferta == "cor_quadro") return Bk.corQuadro == it.uid || (Bk.corQuadro == "" && it.uid == "azul");
            if (it.oferta == "cor_pneu") return Bk.corPneu == it.uid || (Bk.corPneu == "" && it.uid == "preto");''',
'''            var er = EquipadoRodas(it); if (er.HasValue) return er.Value;   // bicicletaria e loja de skate''')

troca('''            if (it.oferta == "retirar") return "grátis";
            if (it.oferta == "manobra")
            {
                int v = Bk.equipadas.IndexOf(it.uid);
                if (v >= 0) return $"vaga {v + 1}";
                if (Bike.Tem(Bk, it.uid)) return "na coleção";
                if (it.nivel >= 2 && !Bike.AvancadasLiberadas(Bk)) return "bloqueada";
            }
            if ((it.oferta == "cor_quadro" || it.oferta == "cor_pneu") && equipado) return "atual";''',
'''            var etRodas = LojaRodas ? EtiquetaRodas(it, equipado) : null;   // bicicletaria e loja de skate
            if (etRodas != null) return etRodas;''')

io.open("Scripts/Demo/Inventario.cs", "w", encoding="utf-8").write(s)
print("ok", len(s))
