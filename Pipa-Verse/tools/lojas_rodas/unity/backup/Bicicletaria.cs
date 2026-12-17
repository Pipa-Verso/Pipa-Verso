using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>Manobra do catálogo aprovado (Bíblia Mestra P1, "Catálogo completo: 30 manobras compráveis + empinar gratuito").</summary>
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
            M("x_up", "X-Up", "Braços em X", "basica", "Salto", "Gira o guidão 180° sem soltar as mãos, cruzando os braços, e desfaz o giro.", "bike_trick_x_up"),
            M("hop_360", "Bunny Hop 360", "Giro completo", "avancada", "Salto", "Ciclista e bicicleta completam uma volta de 360° no salto.", "bike_trick_hop_360"),
            M("hop_barspin", "Bunny Hop Barspin", "Giro de guidão no salto", "avancada", "Salto", "Durante o salto, o guidão gira 360° e é recuperado pelas mãos.", "bike_trick_hop_barspin"),
            M("nose_manual", "Nose Manual", "Equilíbrio frontal em movimento", "avancada", "Chão", "Rola equilibrado na roda dianteira, sem a traseira tocar o chão.", "bike_trick_nose_manual"),
            M("footjam", "Footjam", "Trava com o pé", "avancada", "Chão", "Apoia o pé contra a roda dianteira para travá-la e erguer a traseira.", "bike_trick_footjam"),
            M("footjam_tailwhip", "Footjam Tailwhip", "Giro do quadro com apoio no pé", "avancada", "Chão", "Com apoio na dianteira, gira o quadro 360° ao redor da direção.", "bike_trick_footjam_tailwhip"),
            M("toboggan", "Toboggan", "Banco e guidão de lado", "avancada", "Salto com espaço de ar", "Uma mão segura o banco enquanto o guidão vira 90° e a bike é projetada à frente.", "bike_trick_toboggan"),
            M("no_footer", "No-Footer", "Sem os pés", "avancada", "Salto", "Retira os dois pés dos pedais e abre as pernas durante o salto.", "bike_trick_no_footer"),
            M("seat_grab", "Seat Grab", "Segurar o banco", "avancada", "Salto", "Retira uma mão do guidão para tocar ou segurar o banco no ar.", "bike_trick_seat_grab"),
            M("can_can", "Can-Can", "Perna cruzada", "avancada", "Salto", "Cruza uma perna por cima do quadro para o outro lado durante o salto.", "bike_trick_can_can"),
            M("tabletop", "Tabletop", "Bike deitada no ar", "avancada", "Salto com espaço de ar", "Inclina a bicicleta lateralmente até apresentar uma pose próxima da horizontal.", "bike_trick_tabletop"),
            M("hop_tailwhip", "Bunny Hop Tailwhip", "Giro aéreo do quadro", "lendaria", "Salto com espaço de ar", "No salto, os pés saem e o quadro completa 360° ao redor da direção.", "bike_trick_hop_tailwhip"),
            M("double_barspin", "Double Barspin", "Guidão em dobro", "lendaria", "Salto com espaço de ar", "O guidão completa dois giros de 360° durante um mesmo salto.", "bike_trick_double_barspin"),
            M("truckdriver", "Truckdriver", "360° com giro de guidão", "lendaria", "Salto com espaço de ar", "Combina giro de 360° do ciclista e bike com um Barspin de 360°.", "bike_trick_truckdriver"),
            M("tailwhip_360", "360 Tailwhip", "360° com giro de quadro", "lendaria", "Salto com espaço de ar", "Combina giro conjunto de 360° com o giro do quadro de um Tailwhip.", "bike_trick_360_tailwhip"),
            M("backflip", "Backflip", "Mortal para trás", "lendaria", "Rampa", "Ciclista e bicicleta completam uma rotação para trás no ar.", "bike_trick_backflip"),
            M("superman_seat_grab", "Superman Seat Grab", "Superman segurando o banco", "lendaria", "Rampa", "Estende o corpo atrás da bike, tira os pés e segura o banco com uma mão.", "bike_trick_superman_seat_grab"),
            M("hang_five", "Hang Five", "Equilíbrio frontal com um pé", "lendaria", "Chão + pegs", "Rola na dianteira com um pé no peg frontal e a outra perna equilibrando o corpo.", "bike_trick_hang_five"),
            M("hitchhiker", "Hitchhiker", "Bike erguida à frente", "lendaria", "Chão + pegs", "Rola na dianteira, com os pés nos pegs frontais e a bike inclinada à frente.", "bike_trick_hitchhiker"),
            M("whiplash", "Whiplash", "Giro de quadro rolando", "lendaria", "Chão + pegs", "Enquanto rola apoiado na dianteira, faz o quadro girar ao redor da direção.", "bike_trick_whiplash"),
            M("decade", "Decade (Flatland)", "Volta do corpo sobre a bike", "lendaria", "Chão", "Com a bike apoiada na traseira, o ciclista passa o corpo ao redor da direção e volta ao quadro.", "bike_trick_decade"),
        };

        static Manobra M(string id, string nome, string apelido, string cat, string terreno, string desc, string anim) =>
            new Manobra { id = id, nome = nome, apelido = apelido, categoria = cat, terreno = terreno, descricao = desc, animacao = anim };

        public static Manobra De(string id) => Catalogo.Find(m => m.id == id);

        /// <summary>Manobras com animação aprovada e comando no jogo (as outras ficam na coleção até a animação ficar pronta).</summary>
        public static readonly HashSet<string> Executaveis = new HashSet<string> { "wheelie" };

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

        /// <summary>Avançadas e lendárias liberam juntas depois das dez básicas compráveis (empinar não conta).</summary>
        public static bool AvancadasLiberadas(EstadoBike b) => BasicasCompradas(b) >= 10;

        public static bool Tem(EstadoBike b, string id) => b.colecao.Contains(id);

        /// <summary>Preço da manobra; rubis = true quando é lendária (100 +20 por lendária já adquirida).</summary>
        public static int Preco(EstadoBike b, Manobra m, out bool rubis)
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
            { motivo = $"Libera depois das dez básicas ({BasicasCompradas(b)}/10)."; return false; }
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
            int vaga = b.equipadas.IndexOf("");
            if (vaga >= 0) b.equipadas[vaga] = m.id;
            msg = $"{m.nome} comprada" + (vaga >= 0 ? " e equipada." : ". Troque nas vagas para usar.");
            return true;
        }

        public static bool Equipada(EstadoBike b, string id) => b.equipadas.Contains(id);

        /// <summary>Equipa numa vaga (0–3), trocando o que estava lá (a anterior continua na coleção). Grátis.</summary>
        public static bool Equipar(EstadoBike b, string id, int vaga, out string msg)
        {
            msg = "";
            if (!Tem(b, id)) { msg = "Compre a manobra antes de equipar."; return false; }
            if (vaga < 0 || vaga >= VAGAS) { msg = "Vaga inválida."; return false; }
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
            int preco = tipo == "quadro" ? PRECO_COR_QUADRO : tipo == "pneu" ? PRECO_COR_PNEU : PRECO_ADESIVO;
            string atual = tipo == "quadro" ? b.corQuadro : tipo == "pneu" ? b.corPneu : b.adesivo;
            if (atual == valor) { msg = "A bike já está assim."; return false; }
            if (coins < preco) { msg = $"Faltam {preco - coins} Reelo Coins."; return false; }
            coins -= preco;
            if (tipo == "quadro") b.corQuadro = valor; else if (tipo == "pneu") b.corPneu = valor; else b.adesivo = valor;
            msg = tipo == "quadro" ? $"Quadro pintado: {Quadro(valor)?.nome}." : tipo == "pneu" ? $"Pneus trocados: {Pneu(valor)?.nome}." : "Adesivo aplicado.";
            return true;
        }
    }
}
