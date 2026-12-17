using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Skate do jogador (17/10/2026, Reelo Skate — aprovado pelo Eduardo no doc "Reelo Bikes e Reelo Skate — peças, manobras e
    /// personalização"): mesma regra da bicicletaria. Coleção de manobras ilimitada, só na loja de skate, fora da bag/baú;
    /// quatro vagas (Manual gratuito já equipado; o Ollie é o pulo fixo, fora das vagas); peças com aparência e desempenho;
    /// estampa e cores; onde o skate está (retirada grátis na Reelo Skate mais perto).
    /// </summary>
    [Serializable]
    public class EstadoSkate
    {
        public List<string> colecao = new List<string> { "manual" };
        /// <summary>Quatro vagas; "" = vazia.</summary>
        public List<string> equipadas = new List<string> { "manual", "", "", "" };
        public int lendariasCompradas;
        /// <summary>Nível de cada peça na ordem de SkateLoja.Pecas (0 = padrão).</summary>
        public List<int> pecas = new List<int> { 0, 0, 0, 0, 0 };
        /// <summary>Estampa do shape (0–10, as 11 do pacote SkateBoard; −1 = a de fábrica) e cores ("" = de fábrica).</summary>
        public int estampa = -1;
        public string corRodas = "", corTrucks = "", corLixa = "";
        /// <summary>casa · rua (deixado na cidade) · loja</summary>
        public string onde = "casa";
        public float x, y, z, yaw;
        public bool criado;
    }

    /// <summary>Regras da loja de skate (preços, liberação, vagas, peças, visual). Sem Unity: testável por script.</summary>
    public static class SkateLoja
    {
        public const int VAGAS = 4, PRECO_BASICA = 300, PRECO_AVANCADA = 600, LENDARIA_PRIMEIRA = 100, LENDARIA_PASSO = 20;
        public const int PRECO_ESTAMPA = 100, PRECO_COR = 50;

        /// <summary>Catálogo aprovado em 17/10/2026: Manual gratuito + 10 básicas + 10 avançadas + 10 lendárias (Ollie fica fora: pulo fixo).</summary>
        public static readonly List<Manobra> Catalogo = new List<Manobra>
        {
            M("manual", "Manual", "Equilíbrio no tail", "gratuita", "Chão", "Rola só nas rodas de trás, sem o tail encostar.", "sk_trick_manual"),
            M("nose_manual", "Nose Manual", "Equilíbrio no nose", "basica", "Chão", "Rola só nas rodas da frente.", "sk_trick_nose_manual"),
            M("fakie", "Fakie", "Andar de costas", "basica", "Chão", "Anda para trás sem trocar a base.", "sk_trick_fakie"),
            M("nollie", "Nollie", "Ollie de nose", "basica", "Salto", "Pula batendo o nose em vez do tail.", "sk_trick_nollie"),
            M("pop_shove_it", "Pop Shove-it", "Giro do shape", "basica", "Salto", "O shape gira 180° sob os pés; o corpo fica de frente.", "sk_trick_pop_shove_it"),
            M("fs_180", "Frontside 180", "Meia volta de frente", "basica", "Salto", "Corpo e skate giram 180° para o lado do peito.", "sk_trick_fs_180"),
            M("bs_180", "Backside 180", "Meia volta de costas", "basica", "Salto", "Corpo e skate giram 180° para o lado das costas.", "sk_trick_bs_180"),
            M("kickflip", "Kickflip", "Flip", "basica", "Salto", "O pé da frente chuta a borda e o shape gira no comprimento.", "sk_trick_kickflip"),
            M("heelflip", "Heelflip", "Flip de calcanhar", "basica", "Salto", "Igual ao kickflip, girando para o outro lado com o calcanhar.", "sk_trick_heelflip"),
            M("grind_50_50", "50-50 Grind", "Grind nos dois trucks", "basica", "Borda ou corrimão", "Desliza com os dois trucks em cima da borda.", "sk_trick_50_50"),
            M("boardslide", "Boardslide", "Deslize no meio do shape", "basica", "Corrimão", "Desliza atravessado, com o meio do shape no corrimão.", "sk_trick_boardslide"),
            M("shove_360", "360 Shove-it", "Giro completo do shape", "avancada", "Salto", "O shape gira 360° sob os pés.", "sk_trick_360_shove_it"),
            M("varial_kickflip", "Varial Kickflip", "Flip com giro", "avancada", "Salto", "Kickflip somado a um shove-it de 180°.", "sk_trick_varial_kickflip"),
            M("varial_heelflip", "Varial Heelflip", "Heelflip com giro", "avancada", "Salto", "Heelflip somado a um shove-it de 180° para a frente.", "sk_trick_varial_heelflip"),
            M("hardflip", "Hardflip", "Flip na vertical", "avancada", "Salto", "Kickflip com frontside shove-it; o shape passa entre as pernas.", "sk_trick_hardflip"),
            M("inward_heelflip", "Inward Heelflip", "Heelflip para dentro", "avancada", "Salto", "Heelflip com backside shove-it.", "sk_trick_inward_heelflip"),
            M("bigspin", "Bigspin", "Shape 360°, corpo 180°", "avancada", "Salto", "O shape faz 360° e o corpo 180° no mesmo sentido.", "sk_trick_bigspin"),
            M("grind_5_0", "5-0 Grind", "Grind no truck de trás", "avancada", "Borda", "Desliza só no truck de trás, nose no ar.", "sk_trick_5_0"),
            M("nosegrind", "Nosegrind", "Grind no truck da frente", "avancada", "Borda", "Desliza só no truck da frente, tail no ar.", "sk_trick_nosegrind"),
            M("lipslide", "Lipslide", "Boardslide por cima", "avancada", "Corrimão", "Entra no corrimão passando o tail por cima dele.", "sk_trick_lipslide"),
            M("tailslide", "Tailslide", "Deslize no tail", "avancada", "Borda", "Desliza apoiado na ponta de trás do shape.", "sk_trick_tailslide"),
            M("tre_flip", "360 Flip", "Tre flip", "lendaria", "Salto", "Kickflip com 360° shove-it no mesmo pulo.", "sk_trick_360_flip"),
            M("laser_flip", "Laser Flip", "Tre de calcanhar", "lendaria", "Salto", "Heelflip com 360° frontside shove-it.", "sk_trick_laser_flip"),
            M("impossible", "Impossible", "Shape em volta do pé", "lendaria", "Salto", "O shape dá uma volta inteira em torno do pé de trás.", "sk_trick_impossible"),
            M("double_kickflip", "Double Kickflip", "Flip duplo", "lendaria", "Salto com espaço de ar", "O shape gira duas vezes no comprimento.", "sk_trick_double_kickflip"),
            M("casper", "Casper", "Shape de ponta-cabeça", "lendaria", "Chão", "Equilibra com o shape virado, um pé no tail e o outro embaixo.", "sk_trick_casper"),
            M("darkslide", "Darkslide", "Deslize de ponta-cabeça", "lendaria", "Corrimão", "Vira o shape no ar e desliza com a lixa no corrimão.", "sk_trick_darkslide"),
            M("smith", "Smith Grind", "Grind torto de trás", "lendaria", "Borda", "Truck de trás na borda, nose inclinado para baixo e para fora.", "sk_trick_smith"),
            M("feeble", "Feeble Grind", "Grind cruzado", "lendaria", "Corrimão", "Truck de trás no corrimão, nose cruzando por cima dele.", "sk_trick_feeble"),
            M("crooked", "Crooked Grind", "Nosegrind torto", "lendaria", "Borda", "Truck da frente na borda, shape em diagonal.", "sk_trick_crooked"),
            M("kickflip_boardslide", "Kickflip Boardslide", "Flip direto no corrimão", "lendaria", "Corrimão", "Kickflip que já pousa em boardslide.", "sk_trick_kickflip_boardslide"),
        };

        static Manobra M(string id, string nome, string apelido, string cat, string terreno, string desc, string anim) =>
            new Manobra { id = id, nome = nome, apelido = apelido, categoria = cat, terreno = terreno, descricao = desc, animacao = anim };

        public static Manobra De(string id) => Catalogo.Find(m => m.id == id);
        /// <summary>Manobras com animação aprovada e comando no jogo (as outras ficam na coleção até a animação ficar pronta).</summary>
        public static readonly HashSet<string> Executaveis = new HashSet<string>();

        // ------------------------------------------------------------ peças (aparência + desempenho; +5/10/15%)
        public static readonly List<Bike.Peca> Pecas = new List<Bike.Peca>
        {
            P("shape", "Shape", "Altura do ollie (pop)", "Padrão", "Street", "Pro", "Lendário"),
            P("rolamentos", "Rolamentos", "Velocidade máxima na remada", "Padrão", "ABEC 7", "Cerâmica", "Lendários"),
            P("rodas", "Rodas", "Aderência na curva antes de derrapar", "Padrão", "Street", "Pro", "Lendárias"),
            P("trucks", "Trucks", "Curva (quanto o skate vira inclinando)", "Padrão", "Street", "Pro", "Lendários"),
            P("lixa", "Lixa", "Rapidez dos flips e giros no ar", "Padrão", "Street", "Pro", "Lendária"),
        };
        static Bike.Peca P(string id, string nome, string melhora, params string[] niveis) => new Bike.Peca { id = id, nome = nome, melhora = melhora, niveis = niveis };
        public static Bike.Peca PecaDe(string id) => Pecas.Find(p => p.id == id);

        public static readonly List<Bike.Opcao> CoresTrucks = new List<Bike.Opcao>
        {
            O("prata", "Prata", new Color(0.75f, 0.76f, 0.78f)), O("preto", "Preto", new Color(0.05f, 0.05f, 0.06f)),
            O("roxo", "Roxo", new Color(0.3f, 0.12f, 0.7f)), O("dourado", "Dourado", new Color(0.83f, 0.62f, 0.2f)),
        };
        public static readonly List<Bike.Opcao> CoresLixa = new List<Bike.Opcao>
        {
            O("preta", "Preta", new Color(0.06f, 0.06f, 0.07f)), O("roxa", "Roxa", new Color(0.32f, 0.16f, 0.62f)),
            O("rosa", "Rosa", new Color(0.95f, 0.36f, 0.62f)), O("transparente", "Transparente", new Color(0.85f, 0.75f, 0.58f)),
        };
        static Bike.Opcao O(string id, string nome, Color c) => new Bike.Opcao { id = id, nome = nome, cor = c };
        public static Bike.Opcao Trucks(string id) => CoresTrucks.Find(o => o.id == id);
        public static Bike.Opcao Lixa(string id) => CoresLixa.Find(o => o.id == id);
        /// <summary>Rodas usam as mesmas 6 cores dos pneus da bike.</summary>
        public static Bike.Opcao Rodas(string id) => Bike.Pneu(id);
        /// <summary>As 11 estampas do pacote SkateBoard, na ordem das texturas (Resources/Skate/estampa_0..10).</summary>
        public static string NomeEstampa(int i) => i < 0 ? "De fábrica" : $"Estampa {i + 1}";
        public const int ESTAMPAS = 11;

        // ------------------------------------------------------------ regras (iguais às da bicicletaria)
        public static void Normalizar(EstadoSkate s)
        {
            s.colecao ??= new List<string> { "manual" };
            s.equipadas ??= new List<string> { "manual", "", "", "" };
            while (s.equipadas.Count < VAGAS) s.equipadas.Add("");
            s.pecas ??= new List<int>();
            while (s.pecas.Count < Pecas.Count) s.pecas.Add(0);
            s.corRodas ??= ""; s.corTrucks ??= ""; s.corLixa ??= ""; s.onde ??= "casa";
        }

        public static int BasicasCompradas(EstadoSkate s)
        {
            int n = 0;
            foreach (var id in s.colecao) { var m = De(id); if (m != null && m.categoria == "basica") n++; }
            return n;
        }
        public static bool AvancadasLiberadas(EstadoSkate s) => BasicasCompradas(s) >= 10;
        public static bool Tem(EstadoSkate s, string id) => s.colecao.Contains(id);
        public static bool Equipada(EstadoSkate s, string id) => s.equipadas.Contains(id);

        /// <summary>Preço que vale na loja: 0 enquanto ManobrasGratis.Gratis (12/11/2026); senão o original.</summary>
        public static int Preco(EstadoSkate s, Manobra m, out bool rubis) => ManobrasGratis.Aplicar(PrecoOriginal(s, m, out rubis), ref rubis);

        /// <summary>Preço original da manobra (guardado para quando voltar a cobrar).</summary>
        public static int PrecoOriginal(EstadoSkate s, Manobra m, out bool rubis)
        {
            rubis = m.categoria == "lendaria";
            switch (m.categoria)
            {
                case "basica": return PRECO_BASICA;
                case "avancada": return PRECO_AVANCADA;
                case "lendaria": return LENDARIA_PRIMEIRA + LENDARIA_PASSO * s.lendariasCompradas;
                default: return 0;
            }
        }

        public static bool PodeComprar(EstadoSkate s, Manobra m, int coins, int rubisSaldo, out string motivo)
        {
            motivo = "";
            if (m == null || m.categoria == "gratuita") { motivo = "O Manual já é seu, de graça."; return false; }
            if (Tem(s, m.id)) { motivo = "Já está na sua coleção."; return false; }
            if (m.categoria != "basica" && !AvancadasLiberadas(s)) { motivo = $"Libera depois das dez básicas ({BasicasCompradas(s)}/10)."; return false; }
            int p = Preco(s, m, out bool r);
            if (r ? rubisSaldo < p : coins < p) { motivo = r ? $"Faltam {p - rubisSaldo} Rubis." : $"Faltam {p - coins} Reelo Coins."; return false; }
            return true;
        }

        public static bool Comprar(EstadoSkate s, Manobra m, ref int coins, ref int rubisSaldo, out string msg)
        {
            if (!PodeComprar(s, m, coins, rubisSaldo, out msg)) return false;
            int p = Preco(s, m, out bool r);
            if (r) { rubisSaldo -= p; s.lendariasCompradas++; } else coins -= p;
            s.colecao.Add(m.id);
            int vaga = s.equipadas.IndexOf("");
            if (vaga >= 0) s.equipadas[vaga] = m.id;
            msg = $"{m.nome} comprada" + (vaga >= 0 ? " e equipada." : ". Troque nas vagas para usar.");
            return true;
        }

        public static bool Equipar(EstadoSkate s, string id, int vaga, out string msg)
        {
            msg = "";
            if (!Tem(s, id)) { msg = "Compre a manobra antes de equipar."; return false; }
            if (vaga < 0 || vaga >= VAGAS) { msg = "Vaga inválida."; return false; }
            int ja = s.equipadas.IndexOf(id);
            if (ja >= 0) s.equipadas[ja] = "";
            var antes = s.equipadas[vaga];
            s.equipadas[vaga] = id;
            msg = $"{De(id).nome} na vaga {vaga + 1}" + (string.IsNullOrEmpty(antes) || antes == id ? "." : $" (saiu {De(antes)?.nome}, que continua na coleção).");
            return true;
        }

        public static bool Desequipar(EstadoSkate s, string id, out string msg)
        {
            int i = s.equipadas.IndexOf(id);
            if (i < 0) { msg = "Não está equipada."; return false; }
            s.equipadas[i] = "";
            msg = $"{De(id).nome} saiu da vaga {i + 1} (continua na coleção).";
            return true;
        }

        // ------------------------------------------------------------ peças
        public static int NivelPeca(EstadoSkate s, string id) { Normalizar(s); int i = Pecas.FindIndex(p => p.id == id); return i < 0 ? 0 : s.pecas[i]; }
        public static float Mult(EstadoSkate s, string id) => 1f + 0.05f * NivelPeca(s, id);

        /// <summary>O número que a peça mexe, no nível dado (o padrão é o de hoje no Skate.cs).</summary>
        public static string Valor(string id, int nivel)
        {
            float k = 1f + 0.05f * nivel;
            switch (id)
            {
                case "shape": return $"{0.35f * k:0.00#} m";
                case "rolamentos": return $"{8f * k:0.0} m/s";
                case "rodas": return $"{0.8f * k:0.00} g";
                default: return $"{100f * k:0}%";
            }
        }

        public static bool PodeComprarPeca(EstadoSkate s, string id, int nivel, int coins, int rubisSaldo, out string motivo)
        {
            motivo = "";
            int atual = NivelPeca(s, id);
            if (nivel <= atual) { motivo = nivel == atual ? "É a peça do seu skate." : "Seu skate já tem uma peça melhor."; return false; }
            int p = Bike.PrecoPeca(nivel, out bool r);
            if (r ? rubisSaldo < p : coins < p) { motivo = r ? $"Faltam {p - rubisSaldo} Rubis." : $"Faltam {p - coins} Reelo Coins."; return false; }
            return true;
        }

        public static bool ComprarPeca(EstadoSkate s, string id, int nivel, ref int coins, ref int rubisSaldo, out string msg)
        {
            if (!PodeComprarPeca(s, id, nivel, coins, rubisSaldo, out msg)) return false;
            int p = Bike.PrecoPeca(nivel, out bool r);
            if (r) rubisSaldo -= p; else coins -= p;
            var pc = PecaDe(id);
            s.pecas[Pecas.IndexOf(pc)] = nivel;
            msg = $"{pc.nome} {pc.niveis[nivel]} instalado: {Valor(id, nivel)}.";
            return true;
        }

        // ------------------------------------------------------------ visual (prévia grátis; cobra a cada alteração)
        public static bool Servico(EstadoSkate s, string tipo, string valor, ref int coins, out string msg)
        {
            Normalizar(s);
            int preco = tipo == "estampa" ? PRECO_ESTAMPA : PRECO_COR;
            string atual = tipo == "estampa" ? s.estampa.ToString() : tipo == "rodas" ? s.corRodas : tipo == "trucks" ? s.corTrucks : s.corLixa;
            if (atual == valor) { msg = "O skate já está assim."; return false; }
            if (coins < preco) { msg = $"Faltam {preco - coins} Reelo Coins."; return false; }
            coins -= preco;
            switch (tipo)
            {
                case "estampa": s.estampa = int.Parse(valor); msg = $"Estampa nova: {NomeEstampa(s.estampa)}."; break;
                case "rodas": s.corRodas = valor; msg = $"Rodas trocadas: {Rodas(valor)?.nome}."; break;
                case "trucks": s.corTrucks = valor; msg = $"Trucks pintados: {Trucks(valor)?.nome}."; break;
                default: s.corLixa = valor; msg = $"Lixa nova: {Lixa(valor)?.nome}."; break;
            }
            return true;
        }
    }
}
