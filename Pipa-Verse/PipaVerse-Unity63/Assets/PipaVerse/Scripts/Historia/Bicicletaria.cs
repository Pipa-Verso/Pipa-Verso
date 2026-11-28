using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>Manobra do catálogo aprovado (Bíblia Mestra P1, "Catálogo completo: 30 manobras compráveis + empinar gratuito"; 18/10/2026: o Eduardo
    /// tirou as 9 cuja animação não passou nas leis; ficam 21 + empinar, todas com animação aprovada).</summary>
    public class Manobra
    {
        public string id, nome, apelido, terreno, descricao, animacao;
        /// <summary>gratuita · basica · avancada · lendaria</summary>
        public string categoria;
    }

    /// <summary>
    /// Bike do jogador (16/10/2026, Bíblia Mestra P1 "Bicicleta inicial, manobras e personalização", P2 "recuperação gratuita"):
    /// coleção de manobras (ilimitada, só na bicicletaria, fora da bag/baú), quatro vagas equipadas (empinar gratuito já
    /// equipado), aparência (cor do quadro, cor dos pneus, adesivo) e onde a bike está.
    /// </summary>
    [Serializable]
    public class EstadoBike
    {
        public List<string> colecao = new List<string> { "wheelie" };
        /// <summary>Quatro vagas; "" = vazia.</summary>
        public List<string> equipadas = new List<string> { "wheelie", "", "", "" };
        public string corQuadro = "", corPneu = "", adesivo = "";
        /// <summary>17/10/2026 (Reelo Bikes): nível de cada peça na ordem de Bike.Pecas (0 = padrão; pegs 0 = sem pegs).</summary>
        public List<int> pecas = new List<int> { 0, 0, 0, 0, 0, 0, 0 };
        /// <summary>17/10/2026: cores do guidão, do selim e das manoplas ("" = a de fábrica).</summary>
        public string corGuidao = "", corSelim = "", corManoplas = "";
        /// <summary>Quantas lendárias já foram compradas (o preço sobe 20 Rubis a cada uma).</summary>
        public int lendariasCompradas;
        /// <summary>garagem · rua (deixada na cidade) · bicicletaria</summary>
        public string onde = "garagem";
        public float x, y, z, yaw;
        public bool criada;
    }

    /// <summary>Regras da bicicletaria (preços, liberação, vagas, serviços visuais). Sem Unity: testável por script.</summary>
    public static class Bike
    {
        public const int VAGAS = 4, PRECO_BASICA = 300, PRECO_AVANCADA = 600, LENDARIA_PRIMEIRA = 100, LENDARIA_PASSO = 20;
        public const int PRECO_COR_QUADRO = 50, PRECO_COR_PNEU = 50, PRECO_ADESIVO = 100;

        public static readonly List<Manobra> Catalogo = new List<Manobra>
        {
            M("wheelie", "Wheelie", "Empinar", "gratuita", "Chão", "Avança pedalando com a roda dianteira levantada.", "bike_trick_wheelie"),
            M("manual", "Manual", "Equilíbrio na traseira", "basica", "Chão", "Rola na roda traseira sem pedalar.", "bike_trick_manual"),
            M("fakie", "Fakie", "Rolar de costas", "basica", "Chão", "A bicicleta rola para trás, mantendo o ciclista voltado para a frente da bike.", "bike_trick_fakie"),
            M("track_stand", "Track Stand", "Equilíbrio parado", "basica", "Chão", "Mantém a bicicleta equilibrada quase parada, com os pés fora do chão.", "bike_trick_track_stand"),
            M("endo", "Endo", "Equilíbrio na dianteira", "basica", "Chão", "Ergue a roda traseira e equilibra brevemente a bicicleta na dianteira.", "bike_trick_endo"),
            M("peg_wheelie", "Peg Wheelie", "Empinar nas pedaleiras", "basica", "Chão + pegs", "Rola na roda traseira com apoio nas pedaleiras do eixo traseiro.", "bike_trick_peg_wheelie"),
            M("hop_180", "Bunny Hop 180", "Giro de 180°", "basica", "Salto", "Ciclista e bicicleta giram meia volta no salto e aterrissam em fakie.", "bike_trick_hop_180"),
            M("half_cab", "Half Cab", "Saída de costas com giro", "basica", "Fakie + salto", "Parte do fakie e gira 180° para voltar a andar de frente.", "bike_trick_half_cab"),
            M("one_hander", "One-Hander", "Uma mão no ar", "basica", "Salto", "Retira uma mão do guidão durante o salto e volta a segurá-lo.", "bike_trick_one_hander"),
            M("one_footer", "One-Footer", "Um pé no ar", "basica", "Salto", "Retira um pé do pedal e estende a perna durante o salto.", "bike_trick_one_footer"),
            M("hop_360", "Bunny Hop 360", "Giro completo", "avancada", "Salto", "Ciclista e bicicleta completam uma volta de 360° no salto.", "bike_trick_hop_360"),
            M("hop_barspin", "Bunny Hop Barspin", "Giro de guidão no salto", "avancada", "Salto", "Durante o salto, o guidão gira 360° e é recuperado pelas mãos.", "bike_trick_hop_barspin"),
            M("nose_manual", "Nose Manual", "Equilíbrio frontal em movimento", "avancada", "Chão", "Rola equilibrado na roda dianteira, sem a traseira tocar o chão.", "bike_trick_nose_manual"),
            M("no_footer", "No-Footer", "Sem os pés", "avancada", "Salto", "Retira os dois pés dos pedais e abre as pernas durante o salto.", "bike_trick_no_footer"),
            M("seat_grab", "Seat Grab", "Segurar o banco", "avancada", "Salto", "Retira uma mão do guidão para tocar ou segurar o banco no ar.", "bike_trick_seat_grab"),
            M("tabletop", "Tabletop", "Bike deitada no ar", "avancada", "Salto com espaço de ar", "Inclina a bicicleta lateralmente até apresentar uma pose próxima da horizontal.", "bike_trick_tabletop"),
            M("double_barspin", "Double Barspin", "Guidão em dobro", "lendaria", "Salto com espaço de ar", "O guidão completa dois giros de 360° durante um mesmo salto.", "bike_trick_double_barspin"),
            M("truckdriver", "Truckdriver", "360° com giro de guidão", "lendaria", "Salto com espaço de ar", "Combina giro de 360° do ciclista e bike com um Barspin de 360°.", "bike_trick_truckdriver"),
            M("backflip", "Backflip", "Mortal para trás", "lendaria", "Rampa", "Ciclista e bicicleta completam uma rotação para trás no ar.", "bike_trick_backflip"),
            M("superman_seat_grab", "Superman Seat Grab", "Superman segurando o banco", "lendaria", "Rampa", "Estende o corpo atrás da bike, tira os pés e segura o banco com uma mão.", "bike_trick_superman_seat_grab"),
            M("hang_five", "Hang Five", "Equilíbrio frontal com um pé", "lendaria", "Chão + pegs", "Rola na dianteira com um pé no peg frontal e a outra perna equilibrando o corpo.", "bike_trick_hang_five"),
            M("hitchhiker", "Hitchhiker", "Bike erguida à frente", "lendaria", "Chão + pegs", "Rola na dianteira, com os pés nos pegs frontais e a bike inclinada à frente.", "bike_trick_hitchhiker"),
        };

        static Manobra M(string id, string nome, string apelido, string cat, string terreno, string desc, string anim) =>
            new Manobra { id = id, nome = nome, apelido = apelido, categoria = cat, terreno = terreno, descricao = desc, animacao = anim };

        public static Manobra De(string id) => Catalogo.Find(m => m.id == id);

        /// <summary>Manobras com animação aprovada e comando no jogo (as outras ficam na coleção até a animação ficar pronta).</summary>
        /// <summary>18/10/2026: as 22 com animação aprovada no Blender e tocando no jogo (Resources/BMX, <see cref="PipaVerse.ManobraBmx"/>).</summary>
        public static readonly HashSet<string> Executaveis = new HashSet<string>
        {
            "wheelie", "manual", "fakie", "track_stand", "endo", "peg_wheelie", "hop_180", "half_cab", "one_hander", "one_footer",
            "hop_360", "hop_barspin", "nose_manual", "no_footer", "seat_grab", "tabletop", "double_barspin", "truckdriver", "backflip",
            "superman_seat_grab", "hang_five", "hitchhiker",
        };

        public static string NomeCategoria(string c) => c == "gratuita" ? "Gratuita" : c == "basica" ? "Básica" : c == "avancada" ? "Avançada" : "Lendária";

        // ------------------------------------------------------------ cores e adesivos (prévia grátis; cobra a cada alteração)
        public class Opcao { public string id, nome; public Color cor; }
        /// <summary>Cores do quadro: as quatro das BMX do mapa e mais algumas (aço pintado).</summary>
        public static readonly List<Opcao> CoresQuadro = new List<Opcao>
        {
            O("azul", "Azul", new Color(0.0001f, 0.1093f, 0.3506f)), O("vermelho", "Vermelho", new Color(0.4672f, 0f, 0.0024f)),
            O("lilas", "Lilás", new Color(0.2462f, 0f, 0.1813f)), O("preto", "Preto", new Color(0.0237f, 0.0237f, 0.0237f)),
            O("verde", "Verde", new Color(0.02f, 0.25f, 0.06f)), O("laranja", "Laranja", new Color(0.8f, 0.22f, 0.02f)),
            O("amarelo", "Amarelo", new Color(0.85f, 0.62f, 0.02f)), O("branco", "Branco", new Color(0.82f, 0.82f, 0.8f)),
            O("cromado", "Cromado", new Color(0.75f, 0.75f, 0.78f)),
        };
        /// <summary>Cores dos pneus (valem para os dois): tingem a textura da borracha.</summary>
        public static readonly List<Opcao> CoresPneu = new List<Opcao>
        {
            O("preto", "Preto", new Color(0.18f, 0.18f, 0.18f)), O("branco", "Branco", new Color(1f, 1f, 1f)),
            O("bege", "Bege (gumwall)", new Color(0.78f, 0.6f, 0.38f)), O("vermelho", "Vermelho", new Color(0.7f, 0.08f, 0.06f)),
            O("azul", "Azul", new Color(0.1f, 0.3f, 0.75f)), O("amarelo", "Amarelo", new Color(0.9f, 0.72f, 0.1f)),
        };
        static Opcao O(string id, string nome, Color c) => new Opcao { id = id, nome = nome, cor = c };
        public static Opcao Quadro(string id) => CoresQuadro.Find(o => o.id == id);
        public static Opcao Pneu(string id) => CoresPneu.Find(o => o.id == id);

        // ------------------------------------------------------------ regras
        public static int BasicasCompradas(EstadoBike b)
        {
            int n = 0;
            foreach (var id in b.colecao) { var m = De(id); if (m != null && m.categoria == "basica") n++; }
            return n;
        }

        /// <summary>Quantas básicas compráveis o catálogo tem (9 desde 18/10/2026).</summary>
        public static int TotalBasicas => Catalogo.FindAll(m => m.categoria == "basica").Count;

        /// <summary>Avançadas e lendárias liberam juntas depois de todas as básicas compráveis (empinar não conta).</summary>
        public static bool AvancadasLiberadas(EstadoBike b) => BasicasCompradas(b) >= TotalBasicas;

        public static bool Tem(EstadoBike b, string id) => b.colecao.Contains(id);

        /// <summary>Preço da manobra; rubis = true quando é lendária (100 +20 por lendária já adquirida).</summary>
        /// <summary>Preço que vale na loja: 0 enquanto ManobrasGratis.Gratis (12/11/2026); senão o original.</summary>
        public static int Preco(EstadoBike b, Manobra m, out bool rubis) => ManobrasGratis.Aplicar(PrecoOriginal(b, m, out rubis), ref rubis);

        /// <summary>Preço original da manobra (guardado para quando voltar a cobrar).</summary>
        public static int PrecoOriginal(EstadoBike b, Manobra m, out bool rubis)
        {
            rubis = m.categoria == "lendaria";
            switch (m.categoria)
            {
                case "basica": return PRECO_BASICA;
                case "avancada": return PRECO_AVANCADA;
                case "lendaria": return LENDARIA_PRIMEIRA + LENDARIA_PASSO * b.lendariasCompradas;
                default: return 0;
            }
        }

        public static bool PodeComprar(EstadoBike b, Manobra m, int coins, int rubisSaldo, out string motivo)
        {
            motivo = "";
            if (m == null || m.categoria == "gratuita") { motivo = "Empinar já é seu, de graça."; return false; }
            if (Tem(b, m.id)) { motivo = "Já está na sua coleção."; return false; }
            if (m.categoria != "basica" && !AvancadasLiberadas(b))
            { motivo = $"Libera depois das {TotalBasicas} básicas ({BasicasCompradas(b)}/{TotalBasicas})."; return false; }
            int p = Preco(b, m, out bool r);
            if (r ? rubisSaldo < p : coins < p) { motivo = r ? $"Faltam {p - rubisSaldo} Rubis." : $"Faltam {p - coins} Reelo Coins."; return false; }
            return true;
        }

        /// <summary>Compra (desconta o saldo por ref). A manobra entra na coleção; se houver vaga livre, já fica equipada.</summary>
        public static bool Comprar(EstadoBike b, Manobra m, ref int coins, ref int rubisSaldo, out string msg)
        {
            if (!PodeComprar(b, m, coins, rubisSaldo, out msg)) return false;
            int p = Preco(b, m, out bool r);
            if (r) { rubisSaldo -= p; b.lendariasCompradas++; } else coins -= p;
            b.colecao.Add(m.id);
            int vaga = DePegs.Contains(m.id) && !TemPegs(b) ? -1 : b.equipadas.IndexOf("");
            if (vaga >= 0) b.equipadas[vaga] = m.id;
            msg = $"{m.nome} comprada" + (vaga >= 0 ? " e equipada." : ". Troque nas vagas para usar.");
            return true;
        }

        public static bool Equipada(EstadoBike b, string id) => b.equipadas.Contains(id);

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
            P("pegs", "Pegs", "Liberam Peg Wheelie, Hang Five e Hitchhiker", "Sem pegs", "Aço", "Alumínio", "Titânio"),
        };
        static Peca P(string id, string nome, string melhora, params string[] niveis) => new Peca { id = id, nome = nome, melhora = melhora, niveis = niveis };
        public static Peca PecaDe(string id) => Pecas.Find(p => p.id == id);
        public const int PRECO_PECA_1 = 300, PRECO_PECA_2 = 600, PRECO_PECA_3_RUBIS = 100;
        /// <summary>Manobras que precisam de pegs (catálogo: "Chão + pegs").</summary>
        public static readonly HashSet<string> DePegs = new HashSet<string> { "peg_wheelie", "hang_five", "hitchhiker" };

        /// <summary>Garante as listas do save antigo (antes das peças) no tamanho certo.</summary>
        public static void Normalizar(EstadoBike b)
        {
            b.pecas ??= new List<int>();
            while (b.pecas.Count < Pecas.Count) b.pecas.Add(0);
            b.corGuidao ??= ""; b.corSelim ??= ""; b.corManoplas ??= "";
            // 18/10/2026: manobras tiradas do catálogo saem do save (coleção e vagas)
            b.colecao?.RemoveAll(id => De(id) == null);
            if (b.equipadas != null) for (int i = 0; i < b.equipadas.Count; i++) if (b.equipadas[i] != "" && De(b.equipadas[i]) == null) b.equipadas[i] = "";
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
            int antes = b.pecas[Pecas.IndexOf(pc)];
            b.pecas[Pecas.IndexOf(pc)] = nivel;
            msg = id == "pegs" ? $"Pegs de {pc.niveis[nivel].ToLower()} instalados: as manobras de peg já podem ir para as vagas."
                : $"{pc.nome} {pc.niveis[nivel]} instalado: {Valor(id, nivel)}.";
            // 03/11/2026 (Eduardo: "comprei, está na coleção, mas não deixa equipar"): no primeiro par de pegs, as manobras de
            // peg que já estavam na coleção vão para as vagas livres — o mesmo que a compra faz com qualquer manobra
            if (id == "pegs" && antes == 0)
            {
                var foram = new List<string>();
                foreach (var m in b.colecao)
                {
                    if (!DePegs.Contains(m) || b.equipadas.Contains(m)) continue;
                    int vaga = b.equipadas.IndexOf("");
                    if (vaga < 0) break;
                    b.equipadas[vaga] = m;
                    foram.Add(De(m)?.nome ?? m);
                }
                if (foram.Count > 0) msg += $" {string.Join(", ", foram)} já {(foram.Count > 1 ? "foram" : "foi")} para as vagas.";
            }
            return true;
        }

        /// <summary>Equipa numa vaga (0–3), trocando o que estava lá (a anterior continua na coleção). Grátis.</summary>
        public static bool Equipar(EstadoBike b, string id, int vaga, out string msg)
        {
            msg = "";
            if (!Tem(b, id)) { msg = "Compre a manobra antes de equipar."; return false; }
            if (vaga < 0 || vaga >= VAGAS) { msg = "Vaga inválida."; return false; }
            if (DePegs.Contains(id) && !TemPegs(b)) { msg = "Essa manobra precisa de pegs: compre na aba Peças."; return false; }
            int ja = b.equipadas.IndexOf(id);
            if (ja >= 0) b.equipadas[ja] = "";
            var antes = b.equipadas[vaga];
            b.equipadas[vaga] = id;
            msg = $"{De(id).nome} na vaga {vaga + 1}" + (string.IsNullOrEmpty(antes) || antes == id ? "." : $" (saiu {De(antes)?.nome}, que continua na coleção).");
            return true;
        }

        public static bool Desequipar(EstadoBike b, string id, out string msg)
        {
            int i = b.equipadas.IndexOf(id);
            if (i < 0) { msg = "Não está equipada."; return false; }
            b.equipadas[i] = "";
            msg = $"{De(id).nome} saiu da vaga {i + 1} (continua na coleção).";
            return true;
        }

        /// <summary>
        /// Serviço visual: cobra a cada alteração confirmada (voltar a uma cor anterior paga de novo); a prévia é grátis e
        /// confirmar a mesma aparência que já está na bike não é alteração.
        /// </summary>
        public static bool Servico(EstadoBike b, string tipo, string valor, ref int coins, out string msg)
        {
            Normalizar(b);
            int preco = tipo == "adesivo" ? PRECO_ADESIVO : PRECO_COR_QUADRO;   // toda cor custa 50 (quadro, pneu, guidão, selim, manoplas)
            string atual = tipo == "quadro" ? b.corQuadro : tipo == "pneu" ? b.corPneu : tipo == "guidao" ? b.corGuidao
                : tipo == "selim" ? b.corSelim : tipo == "manoplas" ? b.corManoplas : b.adesivo;
            if (atual == valor) { msg = "A bike já está assim."; return false; }
            if (coins < preco) { msg = $"Faltam {preco - coins} Reelo Coins."; return false; }
            coins -= preco;
            switch (tipo)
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
                : tipo == "manoplas" ? $"Manoplas trocadas: {Quadro(valor)?.nome}." : "Adesivo aplicado.";
            return true;
        }
    }
}
