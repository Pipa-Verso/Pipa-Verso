using UnityEngine;
using UnityEngine.SceneManagement;
using PipaVerse.Historia;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Chuva — ETAPA 4 de 5 (19/10/2026): pessoas, trânsito e bichos reagem à chuva (comportamento do GTA IV: Ambient.dat
    /// guarda-chuva 50 % / jornal na cabeça, WaitForDryWeather/GoToShelterAndWait, faróis e direção mais cuidadosa na chuva).
    /// Só lê ClimaHorario.Chuva (0–1) — quem manda no clima é o ChuvaClima (etapas 1–3). Cria sozinho, na ReeloCity, o objeto
    /// "Chuva_Etapa4" com: AbrigosChuva (pontos de abrigo sob marquises e toldos), ChuvaPedestres (guarda-chuva / gola / passo
    /// apressado e menos gente na rua), ChuvaTransito (faróis, velocidade, distância, spray das rodas) e ChuvaAnimais (bichos
    /// somem aos poucos fora da vista). Os empinadores da Missao e o Digo leem <see cref="EmpinadoresRecolhem"/>.
    /// Nada muda em missão ou cena (<see cref="Bloqueado"/>): lá o próprio ChuvaClima já para a chuva em ~20 s.
    /// </summary>
    public static class ChuvaPopulacao
    {
        /// <summary>Desliga a etapa 4 inteira (teste).</summary>
        public static bool Ativo = true;

        // ---------------------------------------------------------------- números (todos aqui, num lugar só)
        /// <summary>Chuva acima disto conta como "chovendo" para pessoas e bichos (o mesmo limiar do ConfigChuva.limiarChovendoNpc).</summary>
        public const float LIMIAR_CHOVENDO = 0.12f;
        /// <summary>Abaixo disto (por <see cref="SECO_SEGUNDOS"/>) a rua volta ao normal.</summary>
        public const float LIMIAR_SECO = 0.05f;
        public const float SECO_SEGUNDOS = 6f;
        /// <summary>Tempestade: os pontos de abrigo (marquise, toldo) passam a puxar quem anda.</summary>
        public const float LIMIAR_TEMPESTADE = 0.72f;

        /// <summary>Intensidade da chuva agora (0–1).</summary>
        public static float Chuva => ClimaHorario.Chuva;

        /// <summary>
        /// Fração da população de pedestres que fica na rua (multiplica a curva do PopCiclo no DiretorPopulacao): garoa quase não
        /// muda, chuva tira ~25 %, tempestade deixa ~35 % na rua. Quem sai é recolhido FORA DA VISTA e a mais de 77 m (POP-12).
        /// </summary>
        public static float FatorRua
        {
            get
            {
                if (!Ativo) return 1f;
                float c = Chuva;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.55f, c));
                float b = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.60f, 0.95f, c));
                return Mathf.Clamp01(1f - 0.25f * a - 0.40f * b);
            }
        }

        static Jogo jogo; static float proximaBuscaJogo;
        /// <summary>Missão, cena, prólogo, menu ou missão da demo: ninguém muda de comportamento por causa da chuva.</summary>
        public static bool Bloqueado
        {
            get
            {
                if (MotorHistoria.EmMissao) return true;
                if (jogo == null && Time.unscaledTime >= proximaBuscaJogo) { proximaBuscaJogo = Time.unscaledTime + 2f; jogo = Object.FindFirstObjectByType<Jogo>(); }
                return jogo != null && jogo.BloqueiaChuva;
            }
        }

        static float secoDesde = -1f;
        /// <summary>Chovendo para a população (acima do limiar e fora de missão).</summary>
        public static bool Chovendo => Ativo && Chuva > LIMIAR_CHOVENDO && !Bloqueado;
        /// <summary>Seco há alguns segundos (ou missão): quem se escondeu pode voltar.</summary>
        public static bool Seco
        {
            get
            {
                if (!Ativo || Bloqueado) return true;
                if (Chuva > LIMIAR_SECO) { secoDesde = -1f; return false; }
                if (secoDesde < 0f) secoDesde = Time.time;
                return Time.time - secoDesde >= SECO_SEGUNDOS;
            }
        }

        /// <summary>Os empinadores (Missao) e o Digo fora de missão recolhem a pipa e vão para o abrigo.</summary>
        public static bool EmpinadoresRecolhem => Chovendo;

        /// <summary>Número estável 0–1 por objeto (quem usa guarda-chuva, que bicho some primeiro…) — sem Random, sem piscar.</summary>
        public static float Sorteio(int id, int sal)
        {
            unchecked
            {
                uint h = (uint)id * 2654435761u ^ (uint)sal * 2246822519u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("ChuvaPopulacao.Criar", CriarNaCarga);
        static void CriarNaCarga()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity" || Object.FindFirstObjectByType<ChuvaPedestres>() != null) return;
            var go = new GameObject("Chuva_Etapa4");
            go.AddComponent<AbrigosChuva>();
            go.AddComponent<ChuvaPedestres>();
            go.AddComponent<ChuvaTransito>();
            go.AddComponent<ChuvaAnimais>();
        }
    }
}
