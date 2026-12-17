# 17/10/2026: aplica no Bicicletaria.cs (cópia de preparo) as peças da BMX, pegs e as cores novas. Python comum.
import io, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
p = "Scripts/Historia/Bicicletaria.cs"
s = io.open("backup/Bicicletaria.cs", encoding="utf-8-sig").read()

def troca(a, b):
    global s
    assert s.count(a) == 1, a
    s = s.replace(a, b)

troca('''        public string corQuadro = "", corPneu = "", adesivo = "";''',
'''        public string corQuadro = "", corPneu = "", adesivo = "";
        /// <summary>17/10/2026 (Reelo Bikes): nível de cada peça na ordem de Bike.Pecas (0 = padrão; pegs 0 = sem pegs).</summary>
        public List<int> pecas = new List<int> { 0, 0, 0, 0, 0, 0, 0 };
        /// <summary>17/10/2026: cores do guidão, do selim e das manoplas ("" = a de fábrica).</summary>
        public string corGuidao = "", corSelim = "", corManoplas = "";''')

troca('''        public static bool Equipada(EstadoBike b, string id) => b.equipadas.Contains(id);''',
'''        public static bool Equipada(EstadoBike b, string id) => b.equipadas.Contains(id);

        // ------------------------------------------------------------ peças (17/10/2026, aprovado pelo Eduardo: aparência + desempenho)
        /// <summary>Peça da BMX: o nível padrão (0) vem na bike; 1–3 custam 300 Coins, 600 Coins e 100 Rubis e dão +5/10/15%.</summary>
        public class Peca { public string id, nome, melhora; public string[] niveis; }
        public static readonly List<Peca> Pecas = new List<Peca>
        {
            P("rodas", "Rodas e pneus", "Velocidade máxima no sprint", "Padrão", "Street", "Pro", "Lendária"),
            P("coroa", "Coroa e pedivela", "Aceleração até o sprint", "Padrão", "Street", "Pro", "Lendária"),
            P("guidao", "Guidão", "Curva (ângulo de esterço)", "Padrão", "Street", "Pro", "Lendário"),
            P("selim", "Selim", "Velocidade sentado, sem Shift", "Padrão", "Street", "Pro", "Lendário"),
            P("manoplas", "Manoplas", "Rapidez dos giros no ar", "Padrão", "Street", "Pro", "Lendárias"),
            P("pedais", "Pedais", "Margem de inclinação no pouso", "Padrão", "Street", "Pro", "Lendários"),
            P("pegs", "Pegs", "Liberam Peg Wheelie, Hang Five, Hitchhiker e Whiplash", "Sem pegs", "Aço", "Alumínio", "Titânio"),
        };
        static Peca P(string id, string nome, string melhora, params string[] niveis) => new Peca { id = id, nome = nome, melhora = melhora, niveis = niveis };
        public static Peca PecaDe(string id) => Pecas.Find(p => p.id == id);
        public const int PRECO_PECA_1 = 300, PRECO_PECA_2 = 600, PRECO_PECA_3_RUBIS = 100;
        /// <summary>Manobras que precisam de pegs (catálogo: "Chão + pegs").</summary>
        public static readonly HashSet<string> DePegs = new HashSet<string> { "peg_wheelie", "hang_five", "hitchhiker", "whiplash" };

        /// <summary>Garante as listas do save antigo (antes das peças) no tamanho certo.</summary>
        public static void Normalizar(EstadoBike b)
        {
            b.pecas ??= new List<int>();
            while (b.pecas.Count < Pecas.Count) b.pecas.Add(0);
            b.corGuidao ??= ""; b.corSelim ??= ""; b.corManoplas ??= "";
        }

        public static int NivelPeca(EstadoBike b, string id) { Normalizar(b); int i = Pecas.FindIndex(p => p.id == id); return i < 0 ? 0 : b.pecas[i]; }
        public static bool TemPegs(EstadoBike b) => NivelPeca(b, "pegs") > 0;
        /// <summary>Multiplicador de desempenho da peça: 1,00 · 1,05 · 1,10 · 1,15 (pegs não mexem em número).</summary>
        public static float Mult(EstadoBike b, string id) => id == "pegs" ? 1f : 1f + 0.05f * NivelPeca(b, id);
        /// <summary>Preço do nível (rubis = true no nível 3).</summary>
        public static int PrecoPeca(int nivel, out bool rubis) { rubis = nivel == 3; return nivel == 1 ? PRECO_PECA_1 : nivel == 2 ? PRECO_PECA_2 : nivel == 3 ? PRECO_PECA_3_RUBIS : 0; }

        /// <summary>O número que a peça mexe, no nível dado (o padrão é o de hoje no Pedalar).</summary>
        public static string Valor(string id, int nivel)
        {
            float k = 1f + 0.05f * nivel;
            switch (id)
            {
                case "rodas": return $"{11f * k:0.0} m/s";
                case "selim": return $"{4.5f * k:0.0} m/s";
                case "pedais": return $"{25f * k:0.#}°";
                case "pegs": return nivel > 0 ? "com pegs" : "sem pegs";
                default: return $"{100f * k:0}%";
            }
        }

        public static bool PodeComprarPeca(EstadoBike b, string id, int nivel, int coins, int rubisSaldo, out string motivo)
        {
            motivo = "";
            int atual = NivelPeca(b, id);
            if (nivel <= atual) { motivo = nivel == atual ? "É a peça da sua bike." : "Sua bike já tem uma peça melhor."; return false; }
            int p = PrecoPeca(nivel, out bool r);
            if (r ? rubisSaldo < p : coins < p) { motivo = r ? $"Faltam {p - rubisSaldo} Rubis." : $"Faltam {p - coins} Reelo Coins."; return false; }
            return true;
        }

        /// <summary>Compra e instala a peça (troca a anterior; não dá para voltar a uma pior).</summary>
        public static bool ComprarPeca(EstadoBike b, string id, int nivel, ref int coins, ref int rubisSaldo, out string msg)
        {
            if (!PodeComprarPeca(b, id, nivel, coins, rubisSaldo, out msg)) return false;
            int p = PrecoPeca(nivel, out bool r);
            if (r) rubisSaldo -= p; else coins -= p;
            var pc = PecaDe(id);
            b.pecas[Pecas.IndexOf(pc)] = nivel;
            msg = id == "pegs" ? $"Pegs de {pc.niveis[nivel].ToLower()} instalados: as manobras de peg já podem ir para as vagas."
                : $"{pc.nome} {pc.niveis[nivel]} instalado: {Valor(id, nivel)}.";
            return true;
        }''')

troca('''            if (vaga < 0 || vaga >= VAGAS) { msg = "Vaga inválida."; return false; }''',
'''            if (vaga < 0 || vaga >= VAGAS) { msg = "Vaga inválida."; return false; }
            if (DePegs.Contains(id) && !TemPegs(b)) { msg = "Essa manobra precisa de pegs: compre na aba Peças."; return false; }''')

troca('''            int vaga = b.equipadas.IndexOf("");
            if (vaga >= 0) b.equipadas[vaga] = m.id;''',
'''            int vaga = DePegs.Contains(m.id) && !TemPegs(b) ? -1 : b.equipadas.IndexOf("");
            if (vaga >= 0) b.equipadas[vaga] = m.id;''')

troca('''            int preco = tipo == "quadro" ? PRECO_COR_QUADRO : tipo == "pneu" ? PRECO_COR_PNEU : PRECO_ADESIVO;
            string atual = tipo == "quadro" ? b.corQuadro : tipo == "pneu" ? b.corPneu : b.adesivo;''',
'''            Normalizar(b);
            int preco = tipo == "adesivo" ? PRECO_ADESIVO : PRECO_COR_QUADRO;   // toda cor custa 50 (quadro, pneu, guidão, selim, manoplas)
            string atual = tipo == "quadro" ? b.corQuadro : tipo == "pneu" ? b.corPneu : tipo == "guidao" ? b.corGuidao
                : tipo == "selim" ? b.corSelim : tipo == "manoplas" ? b.corManoplas : b.adesivo;''')

troca('''            if (tipo == "quadro") b.corQuadro = valor; else if (tipo == "pneu") b.corPneu = valor; else b.adesivo = valor;
            msg = tipo == "quadro" ? $"Quadro pintado: {Quadro(valor)?.nome}." : tipo == "pneu" ? $"Pneus trocados: {Pneu(valor)?.nome}." : "Adesivo aplicado.";''',
'''            switch (tipo)
            {
                case "quadro": b.corQuadro = valor; break;
                case "pneu": b.corPneu = valor; break;
                case "guidao": b.corGuidao = valor; break;
                case "selim": b.corSelim = valor; break;
                case "manoplas": b.corManoplas = valor; break;
                default: b.adesivo = valor; break;
            }
            msg = tipo == "quadro" ? $"Quadro pintado: {Quadro(valor)?.nome}." : tipo == "pneu" ? $"Pneus trocados: {Pneu(valor)?.nome}."
                : tipo == "guidao" ? $"Guidão pintado: {Quadro(valor)?.nome}." : tipo == "selim" ? $"Selim trocado: {Quadro(valor)?.nome}."
                : tipo == "manoplas" ? $"Manoplas trocadas: {Quadro(valor)?.nome}." : "Adesivo aplicado.";''')

io.open(p, "w", encoding="utf-8").write(s)
print("ok", p)
