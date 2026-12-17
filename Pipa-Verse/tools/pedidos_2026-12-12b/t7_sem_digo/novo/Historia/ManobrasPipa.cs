using System;
using System.Collections.Generic;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Manobras de pipa do jogador (17/10/2026, pedido do Eduardo: a Reelo Pipas também vende manobras). Mesma regra da
    /// bicicletaria e da loja de skate: coleção ilimitada (só na loja de pipas, fora da bag/baú), quatro vagas, Desbicar
    /// gratuito já equipado.
    /// </summary>
    [Serializable]
    public class EstadoPipaManobras
    {
        public List<string> colecao = new List<string> { "desbicar" };
        /// <summary>Quatro vagas; "" = vazia.</summary>
        public List<string> equipadas = new List<string> { "desbicar", "", "", "" };
        public int lendariasCompradas;
    }

    /// <summary>
    /// Um trecho do comando de uma manobra de pipa: o que a mão do pipeiro faz durante <see cref="s"/> segundos, ou até o bico
    /// girar <see cref="giro"/> radianos (curvas fechadas: a duração vem da velocidade de virada da pipa naquela hora).
    /// steer é relativo ao lado da manobra (+1 = para o lado em que a mão da linha está).
    /// </summary>
    public class PassoManobra
    {
        public float s, giro, steer;
        public bool baixar, soltar, recolher;
        /// <summary>Puxada para baixo: para antes se a pipa ficar a menos disto (m) acima da mão (não bater no telhado).</summary>
        public float alturaMin = 5f;
    }

    /// <summary>Regras da loja de pipas para manobras (preços, liberação, vagas) e o roteiro de cada uma. Sem Unity: testável por script.</summary>
    public static class PipaManobras
    {
        public const int VAGAS = 4, PRECO_BASICA = 300, PRECO_AVANCADA = 600, LENDARIA_PRIMEIRA = 100, LENDARIA_PASSO = 20;
        /// <summary>Avançadas e lendárias liberam depois de todas as básicas.</summary>
        public const int BASICAS_PARA_LIBERAR = 5;

        /// <summary>
        /// Catálogo (17/10/2026). Nomes e movimentos do vocabulário dos pipeiros (glossários do Morcegão Pipas, Bê-a-bá das Pipas,
        /// Agência Mural, Domínio Pipas): desbicar/debicar = puxões sucessivos que fazem a pipa mergulhar e mudar de lado; retão =
        /// puxar a linha para baixo e descer reto; tenteio = puxa e solta; manda linha = soltar linha (a pipa gira); dar tapa =
        /// puxões com a mão que fazem a pipa subir; braçadas = puxadas de braço que trazem a pipa; cabeçada = círculos grandes;
        /// fintar/driblar; dar rasantes; arrastar na mão = debicar com muita linha na pipa da frente.
        /// </summary>
        public static readonly List<Manobra> Catalogo = new List<Manobra>
        {
            M("desbicar", "Desbicar", "Puxões seguidos", "gratuita", "Linha esticada", "Puxões curtos e seguidos: a pipa mergulha de bico e balança de um lado para o outro."),
            M("retao", "Retão", "Puxada reta para baixo", "basica", "Linha esticada", "Uma puxada longa: a pipa desce reto, rápida, para onde o bico aponta. É a entrada do corte por baixo."),
            M("tenteio", "Tenteio", "Puxa e solta", "basica", "Linha esticada", "Vira o bico para um lado e para o outro com toques curtos: a pipa balança no lugar, esperando o adversário."),
            M("manda_linha", "Manda Linha", "Soltar linha girando", "basica", "Qualquer", "Solta linha de uma vez: a pipa gira no próprio eixo e se afasta. Um toque no fim firma a pipa de novo."),
            M("dar_tapa", "Dar Tapa", "Subida no puxão", "basica", "Linha esticada", "Puxões rápidos com a mão, com o bico para cima: a pipa ganha altura."),
            M("bracada", "Braçada", "Puxadas de braço", "basica", "Linha esticada", "Três puxadas longas de braço, recolhendo linha: a pipa vem para perto e sobe."),
            M("cabecada", "Cabeçada", "Círculo no céu", "avancada", "Linha esticada", "Vira o bico sem parar com a linha esticada: a pipa faz um círculo completo e volta de bico para cima."),
            M("finta", "Finta", "Drible no ar", "avancada", "Linha esticada", "Ameaça ir para um lado e sai para o outro: duas puxadas curtas com o bico trocando de lado."),
            M("rasante", "Rasante", "Mergulho e saída de lado", "avancada", "Pipa alta", "Mergulha de bico, deita a pipa de lado perto dos telhados e sobe de novo."),
            M("piao", "Pião", "Giro no lugar", "avancada", "Qualquer", "Linha frouxa por mais tempo: a pipa roda várias vezes no lugar e sai firme com uma puxada."),
            M("arrastar", "Arrastar na Mão", "Mergulho de lado com muita linha", "avancada", "Pipa alta", "Dá linha e puxa para o lado: a pipa atravessa o céu de lado, varrendo a linha da frente."),
            M("oito", "Oito", "Dois círculos trocados", "lendaria", "Linha esticada", "Um círculo para cada lado, emendados: a pipa desenha um 8 no céu."),
            M("cabecada_dupla", "Cabeçada Dupla", "Dois círculos seguidos", "lendaria", "Linha esticada", "Dois círculos completos sem parar, com a linha esticada o tempo todo."),
            M("queda_de_bico", "Queda de Bico", "Mergulho longo", "lendaria", "Pipa alta", "Afrouxa a linha, a pipa cai de bico uns 20 m e sai do mergulho puxando linha, com o bico voltando para cima."),
        };

        static Manobra M(string id, string nome, string apelido, string cat, string terreno, string desc) =>
            new Manobra { id = id, nome = nome, apelido = apelido, categoria = cat, terreno = terreno, descricao = desc, animacao = "pipa_" + id };

        public static Manobra De(string id) => Catalogo.Find(m => m.id == id);

        // ------------------------------------------------------------ roteiros (o comando de cada manobra)
        static PassoManobra T(float s, float steer = 0f, bool baixar = false, bool soltar = false, bool recolher = false, float alturaMin = 5f) =>
            new PassoManobra { s = s, steer = steer, baixar = baixar, soltar = soltar, recolher = recolher, alturaMin = alturaMin };
        /// <summary>Curva fechada: o bico gira <paramref name="giro"/> rad (recolher = puxando linha ao mesmo tempo, para sair do mergulho).</summary>
        static PassoManobra G(float giro, float steer, bool recolher = false) => new PassoManobra { giro = giro, steer = steer, recolher = recolher };
        const float VOLTA = 2f * (float)Math.PI;

        static List<PassoManobra> L(params PassoManobra[] p) => new List<PassoManobra>(p);
        static PassoManobra[] Repetir(int n, params PassoManobra[] p)
        {
            var l = new List<PassoManobra>();
            for (int i = 0; i < n; i++) l.AddRange(p);
            return l.ToArray();
        }

        public static readonly Dictionary<string, List<PassoManobra>> Roteiros = new Dictionary<string, List<PassoManobra>>
        {
            { "desbicar", L(T(0.14f, 0.35f, baixar: true), T(0.18f, 0.35f), T(0.14f, -0.35f, baixar: true), T(0.18f, -0.35f),
                            T(0.14f, 0.35f, baixar: true), T(0.18f, 0.35f), T(0.14f, -0.35f, baixar: true), T(0.25f)) },
            { "retao", L(T(1.2f, baixar: true), T(0.3f)) },
            { "tenteio", L(Repetir(3, T(0.28f, 0.6f), T(0.1f, baixar: true), T(0.28f, -0.6f), T(0.1f, baixar: true))) },
            { "manda_linha", L(T(1.6f, soltar: true), T(0.25f, baixar: true), T(0.3f)) },
            { "dar_tapa", L(Repetir(5, T(0.12f, recolher: true), T(0.12f))) },
            { "bracada", L(Repetir(3, T(0.4f, recolher: true), T(0.15f))) },
            { "cabecada", L(G(VOLTA, 0.8f), T(0.2f)) },
            { "finta", L(T(0.3f, 1f), T(0.4f, 1f, baixar: true), T(0.6f, -1f), T(0.4f, -1f, baixar: true), T(0.3f, 1f), T(0.3f)) },
            { "rasante", L(T(1f, baixar: true, alturaMin: 12f), G(VOLTA * 0.25f, 0.8f), T(0.6f), T(0.3f, recolher: true)) },
            { "piao", L(T(2.6f, soltar: true), T(0.3f, baixar: true), T(0.3f)) },
            { "arrastar", L(T(0.6f, soltar: true), T(1.4f, 1f, baixar: true, alturaMin: 12f), G(VOLTA * 0.25f, -0.8f), T(0.3f)) },
            { "oito", L(G(VOLTA, 0.8f), G(VOLTA, -0.8f), T(0.2f)) },
            { "cabecada_dupla", L(G(2f * VOLTA, 0.8f), T(0.2f)) },
            { "queda_de_bico", L(T(0.8f, soltar: true), T(1.6f, baixar: true, alturaMin: 20f), G(VOLTA * 0.5f, 0.8f, recolher: true), T(0.6f, recolher: true), T(0.6f)) },
        };

        /// <summary>Todas têm roteiro: são comandos da própria física da pipa (não dependem de animação do corpo).</summary>
        public static bool Executavel(string id) => Roteiros.ContainsKey(id);

        // ------------------------------------------------------------ regras (iguais às da bicicletaria)
        public static void Normalizar(EstadoPipaManobras s)
        {
            s.colecao ??= new List<string> { "desbicar" };
            s.equipadas ??= new List<string> { "desbicar", "", "", "" };
            while (s.equipadas.Count < VAGAS) s.equipadas.Add("");
        }

        public static int BasicasCompradas(EstadoPipaManobras s)
        {
            int n = 0;
            foreach (var id in s.colecao) { var m = De(id); if (m != null && m.categoria == "basica") n++; }
            return n;
        }
        public static bool AvancadasLiberadas(EstadoPipaManobras s) => BasicasCompradas(s) >= BASICAS_PARA_LIBERAR;
        public static bool Tem(EstadoPipaManobras s, string id) => s.colecao.Contains(id);
        public static bool Equipada(EstadoPipaManobras s, string id) => s.equipadas.Contains(id);

        /// <summary>Preço que vale na loja: 0 enquanto ManobrasGratis.Gratis (12/11/2026); senão o original.</summary>
        public static int Preco(EstadoPipaManobras s, Manobra m, out bool rubis) => ManobrasGratis.Aplicar(PrecoOriginal(s, m, out rubis), ref rubis);

        /// <summary>Preço original da manobra (guardado para quando voltar a cobrar).</summary>
        public static int PrecoOriginal(EstadoPipaManobras s, Manobra m, out bool rubis)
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

        public static bool PodeComprar(EstadoPipaManobras s, Manobra m, int coins, int rubisSaldo, out string motivo)
        {
            motivo = "";
            if (m == null || m.categoria == "gratuita") { motivo = "O Desbicar já é seu, de graça."; return false; }
            if (Tem(s, m.id)) { motivo = "Já está na sua coleção."; return false; }
            if (m.categoria != "basica" && !AvancadasLiberadas(s))
            { motivo = $"Libera depois das {BASICAS_PARA_LIBERAR} básicas ({BasicasCompradas(s)}/{BASICAS_PARA_LIBERAR})."; return false; }
            int p = Preco(s, m, out bool r);
            if (r ? rubisSaldo < p : coins < p) { motivo = r ? $"Faltam {p - rubisSaldo} Rubis." : $"Faltam {p - coins} Reelo Coins."; return false; }
            return true;
        }

        public static bool Comprar(EstadoPipaManobras s, Manobra m, ref int coins, ref int rubisSaldo, out string msg)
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

        public static bool Equipar(EstadoPipaManobras s, string id, int vaga, out string msg)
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

        public static bool Desequipar(EstadoPipaManobras s, string id, out string msg)
        {
            int i = s.equipadas.IndexOf(id);
            if (i < 0) { msg = "Não está equipada."; return false; }
            s.equipadas[i] = "";
            msg = $"{De(id).nome} saiu da vaga {i + 1} (continua na coleção).";
            return true;
        }
    }
}
