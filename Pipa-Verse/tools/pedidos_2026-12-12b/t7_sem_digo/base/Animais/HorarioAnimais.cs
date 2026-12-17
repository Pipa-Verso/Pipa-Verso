namespace PipaVerse
{
    /// <summary>
    /// Horário de atividade de cada bicho do jogo (28/10/2026, T28 — Eduardo: "botou onça aparecendo nas praças e de dia, botou
    /// animais que só aparecem à noite aparecendo em todo lugar de dia como os gambás"). Cada espécie tem a SUA curva pela hora do
    /// <see cref="CicloDiaNoite.Hora"/> (0–24), em vez do "Noite" único de antes. Valor 0–1 = fração do máximo daquela espécie que
    /// está fora da toca/poleiro naquela hora. 24 valores por hora cheia, interpolados em linha reta (23h → 0h emenda).
    /// Referência do ciclo: sol nasce ~6h, põe ~18h (CicloDiaNoite: amanhecer 5h–7h30, entardecer 16h30–19h).
    /// Fontes (pesquisa de 28/10, ver tools/agentes_21-10/T28_animais/FONTES.txt):
    /// - Gambá-de-orelha-branca (Didelphis albiventris): crepuscular-noturno, sinantrópico (anda em cidade arborizada à noite);
    ///   capturas de 22h à meia-noite descendo das árvores para comer. De dia dorme escondido: 0 das 6h às 17h.
    /// - Tatu-galinha (Dasypus novemcinctus): majoritariamente noturno, forrageia ao anoitecer e ao amanhecer; dia = toca.
    /// - Capivara (Hydrochoerus hydrochaeris) em área urbana: crepuscular-noturna com dois picos (amanhecer e fim de tarde);
    ///   de dia fica em mata e corpo d'água (descansa), evita área urbana em todos os horários (UFMS).
    /// - Quati (Nasua nasua): diurno, passa a noite em cima das árvores (não anda no chão à noite).
    /// - Onça-pintada (Panthera onca): crepuscular e noturna (ICMBio: evitar a noite e o amanhecer); no jogo só no fundo da
    ///   mata e rara (ver FaunaMata: nem toda noite).
    /// - Cães soltos urbanos: ativos junto com as pessoas, picos ao amanhecer e ao anoitecer (curva dos cães A MAIS da noite).
    /// - Gatos soltos: crepusculares/noturnos, picos ~21h e ~5h (curva dos gatos A MAIS da noite).
    /// - Galinhas: diurnas, sobem no poleiro com a luz caindo (antes do pôr do sol) e descem ao clarear.
    /// - Pássaros: diurnos, começam antes do sol (coro do amanhecer) e dormem no poleiro à noite.
    /// - Borboletas: só voam com sol (precisam aquecer o tórax): ~8h às 16h.
    /// Puro C# (sem UnityEngine) para poder ser testado fora do Unity.
    /// </summary>
    public static class HorarioAnimais
    {
        public enum Bicho { Capivara, Quati, Tatu, Gamba, GambaCidade, Onca, CaoNoite, GatoNoite, Galinha, Passaro, Borboleta }

        //                                         0h   1    2    3    4    5    6    7    8    9   10   11   12   13   14   15   16   17   18   19   20   21   22   23
        static readonly float[] CAPIVARA     = { .7f, .6f, .6f, .6f, .8f, 1f,  1f,  .8f, .5f, .3f, .25f,.25f,.25f,.25f,.3f, .4f, .7f, 1f,  1f,  1f,  .9f, .8f, .7f, .7f };
        static readonly float[] QUATI        = { 0f,  0f,  0f,  0f,  0f,  0f,  0f,   .9f, 1f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  .7f, .2f, 0f,  0f,  0f,  0f,  0f  };
        static readonly float[] TATU         = { .8f, .7f, .7f, .7f, .8f, .7f, .3f, 0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  .2f, .8f, 1f,  1f,  1f,  .9f, .9f };
        static readonly float[] GAMBA        = { 1f,  1f,  1f,  .9f, .6f, .15f,0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f, .1f, .7f, 1f,  1f,  1f,  1f  };
        static readonly float[] GAMBA_CIDADE = { 1f,  1f,  .9f, .7f, .3f, 0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  .3f, .8f, 1f,  1f,  1f  };
        static readonly float[] ONCA         = { 1f,  1f,  1f,  1f,  1f,  1f,  .6f, 0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  .2f, .8f, 1f,  1f,  1f,  1f,  1f  };
        static readonly float[] CAO_NOITE    = { .4f, .3f, .3f, .3f, .4f, .8f, 1f,  .6f, 0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  .5f, 1f,  1f,  .9f, .8f, .6f, .5f };
        static readonly float[] GATO_NOITE   = { .7f, .6f, .6f, .6f, .9f, 1f,  .8f, .3f, 0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  0f,  .3f, .7f, 1f,  1f,  1f,  .9f, .8f };
        static readonly float[] GALINHA      = { 0f,  0f,  0f,  0f,  0f,  0f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  .2f, 0f,  0f,  0f,  0f,  0f  };
        static readonly float[] PASSARO      = { 0f,  0f,  0f,  0f,  0f,  .6f, 1f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  1f,  .5f, 0f,  0f,  0f,  0f,  0f  };
        static readonly float[] BORBOLETA    = { 0f,  0f,  0f,  0f,  0f,  0f,  0f,  .2f, .7f, 1f,  1f,  1f,  1f,  1f,  1f,  1f,  .7f, .2f, 0f,  0f,  0f,  0f,  0f,  0f  };

        static float[] Curva(Bicho b)
        {
            switch (b)
            {
                case Bicho.Capivara: return CAPIVARA;
                case Bicho.Quati: return QUATI;
                case Bicho.Tatu: return TATU;
                case Bicho.Gamba: return GAMBA;
                case Bicho.GambaCidade: return GAMBA_CIDADE;
                case Bicho.Onca: return ONCA;
                case Bicho.CaoNoite: return CAO_NOITE;
                case Bicho.GatoNoite: return GATO_NOITE;
                case Bicho.Galinha: return GALINHA;
                case Bicho.Passaro: return PASSARO;
                default: return BORBOLETA;
            }
        }

        /// <summary>Atividade 0–1 da espécie na hora <paramref name="hora"/> (0–24, aceita fora da faixa).</summary>
        public static float Atividade(Bicho b, float hora)
        {
            var c = Curva(b);
            float h = hora % 24f; if (h < 0f) h += 24f;
            int i = (int)h; if (i > 23) i = 23;
            float t = h - i;
            return c[i] + (c[(i + 1) % 24] - c[i]) * t;
        }

        /// <summary>Quantos de um máximo estão fora àquela hora (arredonda para o inteiro mais perto).</summary>
        public static int Quantos(Bicho b, float hora, int maximo) => (int)System.Math.Round(maximo * Atividade(b, hora), System.MidpointRounding.AwayFromZero);

        /// <summary>
        /// Onça é rara: só em parte das noites ela passa pelo fundo da mata. <paramref name="noite"/> = número da noite do jogo
        /// (conta a cada meio-dia). Sorteio fixo por noite (mesma noite = mesma resposta), ~1 em cada 2 noites.
        /// </summary>
        public static bool NoiteComOnca(int noite)
        {
            unchecked
            {
                uint h = (uint)noite * 2654435761u + 0x9E3779B9u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (h & 0xFFFF) < 0x8000;
            }
        }
    }
}
