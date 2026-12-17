using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Voz gravada do Digo (Resources/VozDigo): saudação (alterna entre as duas a
    /// cada início de jogo), chamada para o tutorial ao chegar na praça, corte de
    /// pipa, pipa dele cortada e falas soltas quando o jogador está perto dele na praça.
    /// O som sai da cabeça do Digo (3D).
    /// </summary>
    public class VozDigo : MonoBehaviour
    {
        const string ChaveSaudacao = "voz_digo_saudacao";
        /// <summary>Distância (m) do jogador ao Digo para as falas soltas.</summary>
        public float distanciaPerto = 8f;
        /// <summary>Intervalo (s) entre falas soltas, contado do fim da anterior.</summary>
        public Vector2 intervaloAleatorias = new Vector2(9f, 18f);

        AudioSource fonte;
        AudioClip[] saudacoes, aleatorias;
        AudioClip chamando, corte, cortada;
        int prioridadeAtual, ultimaAleatoria = -1;
        float esperaAleatoria = 4f, checarOuvinte;

        public static VozDigo Em(GameObject digo)
        {
            if (digo == null) return null;
            var v = digo.GetComponent<VozDigo>();
            return v != null ? v : digo.AddComponent<VozDigo>();
        }

        void Awake()
        {
            saudacoes = new[] { Carregar("saudacao_1"), Carregar("saudacao_2") };
            aleatorias = new[] { Carregar("aleatoria_1"), Carregar("aleatoria_2"), Carregar("aleatoria_3"), Carregar("aleatoria_4") };
            chamando = Carregar("chamando_tutorial");
            corte = Carregar("corte_de_pipa");
            cortada = Carregar("pipa_cortada");

            var boca = new GameObject("VozDigo");
            boca.transform.SetParent(transform, false);
            boca.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            fonte = boca.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.spatialBlend = 1f;
            fonte.rolloffMode = AudioRolloffMode.Logarithmic;
            fonte.minDistance = 4f;
            fonte.maxDistance = 50f;
            fonte.dopplerLevel = 0f;
            GarantirOuvinte();
        }

        static AudioClip Carregar(string nome)
        {
            var c = Resources.Load<AudioClip>("VozDigo/" + nome);
            if (c == null) Debug.LogWarning($"[VozDigo] áudio não encontrado: Resources/VozDigo/{nome}");
            return c;
        }

        /// <summary>A cena não tem AudioListener: põe um na câmera principal.</summary>
        static void GarantirOuvinte()
        {
            if (Object.FindAnyObjectByType<AudioListener>() != null) return;
            var cam = Camera.main;
            if (cam != null) cam.gameObject.AddComponent<AudioListener>();
        }

        /// <summary>Toca uma fala; não corta outra de prioridade maior que ainda está tocando.</summary>
        bool Tocar(AudioClip clip, int prioridade)
        {
            if (clip == null || fonte == null) return false;
            if (fonte.isPlaying && prioridade < prioridadeAtual) return false;
            fonte.Stop();
            tocandoFala = false;
            fonte.clip = clip;
            fonte.Play();
            prioridadeAtual = prioridade;
            esperaAleatoria = Random.Range(intervaloAleatorias.x, intervaloAleatorias.y);
            return true;
        }

        public bool Falando => fonte != null && fonte.isPlaying;

        /// <summary>Texto de cada saudação gravada (mesma ordem de saudacao_1, saudacao_2). O Digo nunca diz "E aí, Pipeiro".</summary>
        public static readonly string[] TextoSaudacao = { "E aí, cagonete!", "E aí, ô cara de linguiça!" };

        /// <summary>Uma das duas saudações, alternando a cada início de jogo. Devolve qual tocou (índice de TextoSaudacao).</summary>
        public int Saudacao()
        {
            int i = PlayerPrefs.GetInt(ChaveSaudacao, Random.Range(0, saudacoes.Length)) % saudacoes.Length;
            PlayerPrefs.SetInt(ChaveSaudacao, (i + 1) % saudacoes.Length);
            PlayerPrefs.Save();
            Tocar(saudacoes[i], 3);
            return i;
        }


        // ------------------------------------------------------------ falas do tutorial gravadas pelo Digo
        // 15/10/2026: as 24 falas do roteiro (PipaVerse_Falas_Digo_Gravacao.html) gravadas pelo próprio Digo, em
        // Resources/VozDigo/falas/<código>.wav (tools/voz_digo/converter_gravados.py). Cada fala da caixa de diálogo acha o áudio
        // pelo texto (o fim do texto: a primeira fala abre com a saudação que tocou). Eduardo: "quando o jogador apertar E pra ir
        // pra próxima fala deve mudar de um áudio pra outro pra não ficar um áudio travado" — avançar SEMPRE corta o que toca.
        static readonly (string id, string texto)[] FalasGravadas =
        {
            ("m1_1", "Chegou agora em Reelo City? Eu sou o Digo, o cara das pipas por aqui."),
            ("m1_2", "Tenho umas paradas pra te mostrar pela cidade. Pega aquela BMX vermelha ali e vai até a Arena."),
            ("m1_3", "Me espera embaixo da minha estátua, não tem como errar. Marquei no teu GPS. Já já eu chego lá."),
            ("m2_1", "Chegou antes de mim, hein! Curtiu a estátua? Um dia vai ter uma tua aqui também."),
            ("m2_2", "Agora é o seguinte: tem uma pipa presa lá no alto do Centro, em cima do prédio mais alto."),
            ("m2_3", "Entra na torre, pega o elevador até o topo e resgata ela pra mim. Marquei no teu GPS."),
            ("m3_1", "Aí sim! Resgatou a pipa lá do alto da torre e ainda desceu planando. Tá ficando bom nisso."),
            ("m3_2", "Agora me ajuda com outra: eu tava testando linha na beira do lago e o meu carretel escorregou da mão."),
            ("m3_3", "Ele afundou no lago grande, lá depois da Vila. Marquei no teu GPS. Mergulha até o fundo e traz ele pra mim!"),
            ("m4_1", "Achou o carretel no fundo do lago? Brabo demais! Valeu, era o meu preferido."),
            ("m4_2", "Só falta uma coisa: hoje cedo o vento levou uma rabiola minha e ela caiu em algum canto aqui do Parque Solto."),
            ("m4_3", "Sem rabiola a pipa fica rodando, não dá pra empinar direito. Marquei no teu GPS onde ela caiu. Vai lá buscar!"),
            ("m5_1", "Trouxe a rabiola! Agora sim. Bem-vindo à Praça do Vento: aqui é onde a gente empina de verdade."),
            ("m5_2", "Chegou a hora do treinamento. Vou te ensinar a empinar e a cortar: primeiro a minha pipa, depois a do pessoal."),
            ("tut_1", "Viu o pessoal? Agora é a sua vez. Pega a tua pipa branca e joga ela pro vento."),
            ("tut_2", "A regra é simples: linha esticada ela obedece, linha frouxa ela gira. Vou te mostrar passo a passo."),
            ("tut_3", "Boa! Já pegou o jeito. Agora vamos ver quem corta quem."),
            ("tut_4", "Dá bastante linha, cruza a tua linha na minha e puxa firme: quem corre a linha mais rápido serra a do outro. Se a tua cair, a gente vai buscar."),
            ("morador_1", "Cortou a minha, hein! Agora mostra pro pessoal: escolhe uma pipa aí no céu e vai pra cima dela."),
            ("fim_1", "Cortou a minha e ainda a do pessoal! Tá vendo? Agora você é da Praça do Vento."),
            ("fim_2", "Toma 100 Reelo Coins pelo treinamento. Gasta nas lojas e na barbearia, e volta aqui pra empinar quando quiser."),
            ("fim_3", "Ah, e fica de olho no chão: sempre tem carretel e rabiola caídos por aí."),
        };

        static System.Collections.Generic.List<(string chave, string id)> chaves;
        readonly System.Collections.Generic.Dictionary<string, AudioClip> clipesFala = new System.Collections.Generic.Dictionary<string, AudioClip>();
        AudioClip pendente;   // fala que espera a saudação terminar
        bool tocandoFala;     // o que toca agora é fala da caixa de diálogo (ou saudação/aviso)

        /// <summary>Texto comparável: minúsculo, sem acento nem pontuação ("Reelo" = "Relo", como foi gravado).</summary>
        static string Normalizar(string s)
        {
            var d = s.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder(d.Length);
            foreach (var c in d)
            {
                var cat = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
                if (cat == System.Globalization.UnicodeCategory.NonSpacingMark) continue;
                sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
            }
            return System.Text.RegularExpressions.Regex.Replace(sb.ToString().Replace("reelo", "relo"), @"\s+", " ").Trim();
        }

        /// <summary>Código da fala gravada para este texto (null se a fala não foi gravada).</summary>
        public static string IdDaFala(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return null;
            if (chaves == null)
            {
                chaves = new System.Collections.Generic.List<(string, string)>();
                foreach (var (id, t) in FalasGravadas) chaves.Add((Normalizar(t), id));
            }
            var n = Normalizar(texto);
            foreach (var (chave, id) in chaves) if (n.EndsWith(chave)) return id;
            return null;
        }

        AudioClip ClipeFala(string id)
        {
            if (id == null) return null;
            if (!clipesFala.TryGetValue(id, out var c)) clipesFala[id] = c = Carregar("falas/" + id);
            return c;
        }

        bool TocandoSaudacao => fonte != null && fonte.isPlaying && System.Array.IndexOf(saudacoes, fonte.clip) >= 0;

        /// <summary>
        /// Fala do Digo que a caixa de diálogo acabou de mostrar. <paramref name="avancou"/> = o jogador apertou para passar (E):
        /// corta na hora o que estiver tocando e começa o áudio desta fala (fala sem gravação só cala). Ao abrir o diálogo, a
        /// primeira fala espera a saudação que está tocando terminar.
        /// </summary>
        public void FalaDoDialogo(string texto, bool avancou)
        {
            if (fonte == null) return;
            var clip = ClipeFala(IdDaFala(texto));
            if (!avancou && TocandoSaudacao) { pendente = clip; return; }
            pendente = null;
            if (clip == null) { if (avancou || tocandoFala) PararFala(); return; }
            TocarFala(clip);
        }

        /// <summary>Cala a fala da caixa de diálogo (o jogador fechou ou pulou). Não mexe nos gritos de corte.</summary>
        public void PararFala()
        {
            pendente = null;
            if (fonte != null && fonte.isPlaying && (tocandoFala || TocandoSaudacao)) fonte.Stop();
            tocandoFala = false;
        }

        /// <summary>Avisos gravados durante a caminhada ("aviso_vem", "aviso_praca"); não cortam fala de diálogo.</summary>
        public void Aviso(string id)
        {
            var c = ClipeFala(id);
            if (c == null || (fonte != null && fonte.isPlaying && tocandoFala)) return;
            if (Tocar(c, 2)) tocandoFala = false;
        }

        void TocarFala(AudioClip clip)
        {
            fonte.Stop();
            fonte.clip = clip;
            fonte.Play();
            prioridadeAtual = 4;
            tocandoFala = true;
            esperaAleatoria = Random.Range(intervaloAleatorias.x, intervaloAleatorias.y);
        }

        void Update()
        {
            if (pendente != null && fonte != null && !fonte.isPlaying) { var c = pendente; pendente = null; TocarFala(c); }
            if (tocandoFala && fonte != null && !fonte.isPlaying && pendente == null) tocandoFala = false;
        }

        /// <summary>10/12/2026 (desafio do Digo, JogoDesafioDigo.cs): textos EXATOS dos áudios gravados, para o balão (o texto do balão é o
        /// que ele fala). Falas soltas: só a 2 e a 4 têm o texto confirmado no áudio (a 1 e a 3 têm palavra que não se entende) — null
        /// = sem balão.</summary>
        public const string TextoChamando = "Ô, vem, fi, tá com medo?";
        public const string TextoPipaCortada = "Nossa, mano, tomei!";
        public static readonly string[] TextoAleatorias = { null, "Vai, ô, manda a linha!", null, "Ô, deixa eu mandar mais linha, ô cagonete." };
        static int ultimaConfirmada = -1;
        /// <summary>Uma das falas soltas de texto confirmado (alterna entre elas).</summary>
        public static int FalaSoltaConfirmada()
        {
            ultimaConfirmada = ultimaConfirmada == 1 ? 3 : 1;
            return ultimaConfirmada;
        }
        /// <summary>Toca a fala solta pedida (índice de TextoAleatorias). false = sem áudio.</summary>
        public bool FalaSolta(int i) => aleatorias != null && i >= 0 && i < aleatorias.Length && Tocar(aleatorias[i], 3);

        public void ChamarTutorial() => Tocar(chamando, 3);
        public void CortouPipa() => Tocar(corte, 2);
        public void PipaCortada() => Tocar(cortada, 2);

        /// <summary>Falas soltas: chamar a cada quadro com "pode" = jogador perto do Digo na praça, sem diálogo aberto.</summary>
        public void AtualizarAleatorias(float dt, bool pode)
        {
            checarOuvinte -= dt;
            if (checarOuvinte <= 0f) { checarOuvinte = 3f; GarantirOuvinte(); }
            if (!pode || Falando) return;
            esperaAleatoria -= dt;
            if (esperaAleatoria > 0f) return;
            int i = Random.Range(0, aleatorias.Length);
            if (aleatorias.Length > 1 && i == ultimaAleatoria) i = (i + 1 + Random.Range(0, aleatorias.Length - 1)) % aleatorias.Length;
            if (Tocar(aleatorias[i], 1)) ultimaAleatoria = i;
        }
    }
}
