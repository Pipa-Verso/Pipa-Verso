namespace PipaVerse
{
    /// <summary>
    /// 07/12/2026 (Eduardo, reformulação do combate de pipa, item 3): o Espaço com a pipa no ar tem duas funções.
    /// <list type="bullet">
    /// <item>SEGURAR (mais de <see cref="Parametros.tSegurar"/> s) = recolher no carretel (substitui o F segurado);</item>
    /// <item>TOQUES RÁPIDOS (dois toques curtos em até <see cref="Parametros.janelaDoisToques"/> s) = puxada de combate: o
    /// personagem larga o carretel no chão e puxa a linha com as duas mãos; cada toque seguinte é um puxão.</item>
    /// </list>
    /// Só conta a DESCIDA da tecla (Keyboard.spaceKey.wasPressedThisFrame): a repetição automática do Windows não gera descida
    /// no Input System, então segurar nunca vira vários toques. Classe pura (sem UnityEngine): testada em
    /// tools/pedidos_2026-12-07/combate_pipa/testes. Referência medida no vídeo 06.36.52: movimento das mãos ~1,1–1,4 por segundo.
    /// </summary>
    public sealed class ControleEspacoPipa
    {
        public enum Modo
        {
            /// <summary>Carretel na mão, sem recolher.</summary>
            Livre,
            /// <summary>Espaço segurado: girando o carretel, a linha enrola.</summary>
            Recolhendo,
            /// <summary>Puxada de combate: carretel no chão, as duas mãos puxando a linha.</summary>
            Puxada,
            /// <summary>Ainda na puxada (carretel no chão), mas sem toque há <see cref="Parametros.tOcioPuxada"/> s: segura a linha.</summary>
            SegurandoLinha,
            /// <summary>Abaixando para pegar o carretel do chão (transição de volta).</summary>
            PegandoCarretel,
        }

        /// <summary>Tempos (s) e limites, configuráveis (vêm de <see cref="AjustesCorteLinha"/>).</summary>
        public struct Parametros
        {
            /// <summary>Apertado por mais que isto sem soltar = segurar (recolher / pegar o carretel).</summary>
            public float tSegurar;
            /// <summary>Apertou e soltou em até isto = toque.</summary>
            public float tToqueMax;
            /// <summary>Do fim do 1º toque à descida do 2º: até isto = entra na puxada.</summary>
            public float janelaDoisToques;
            /// <summary>Puxada sem toque por isto = segurando a linha (pose parada, carretel continua no chão).</summary>
            public float tOcioPuxada;
            /// <summary>Puxada sem toque por isto = pega o carretel sozinho e volta ao normal. ≤ 0 = nunca.</summary>
            public float tVoltarSozinho;
            /// <summary>Duração da pose de abaixar e pegar o carretel.</summary>
            public float tPegarCarretel;
            /// <summary>Teto de puxões por segundo (anti-autoclicker): toques mais rápidos que 1/fMax não contam.</summary>
            public float fMaxPuxoes;
            /// <summary>Janela (s) da frequência medida dos puxões (<see cref="Frequencia"/>).</summary>
            public float janelaFrequencia;

            public static Parametros Padrao => new Parametros
            {
                tSegurar = 0.25f, tToqueMax = 0.2f, janelaDoisToques = 1.0f, tOcioPuxada = 1.2f, tVoltarSozinho = 3f,
                tPegarCarretel = 0.9f, fMaxPuxoes = 10f, janelaFrequencia = 1.5f,   // 08/12/2026: teto 5 → 10 toques/s
            };
        }

        public Parametros P;
        public Modo Estado { get; private set; } = Modo.Livre;
        /// <summary>Neste quadro houve um puxão válido (já filtrado pelo teto de frequência).</summary>
        public bool PuxaoAgora { get; private set; }
        /// <summary>Puxões válidos desde que entrou na puxada.</summary>
        public int Puxoes { get; private set; }
        /// <summary>Recolher no carretel agora (Espaço segurado, carretel na mão).</summary>
        public bool Recolher => Estado == Modo.Recolhendo;
        /// <summary>Carretel fora da mão (no chão ou sendo pego).</summary>
        public bool CarretelNoChao => Estado == Modo.Puxada || Estado == Modo.SegurandoLinha || Estado == Modo.PegandoCarretel;
        /// <summary>Tempo (s) no estado atual.</summary>
        public float TempoNoEstado => agora - desdeEstado;

        float agora, desdeEstado;
        bool apertado; float apertouEm;
        float fimUltimoToque = -999f;
        float ultimoPuxao = -999f;
        readonly float[] historico = new float[16]; int nHist, iHist;

        public ControleEspacoPipa() { P = Parametros.Padrao; }
        public ControleEspacoPipa(Parametros p) { P = p; }

        /// <summary>Volta ao normal na hora (pipa guardada/cortada, saiu do empinar). O carretel volta para a mão.</summary>
        public void Reiniciar()
        {
            Mudar(Modo.Livre); apertado = false; fimUltimoToque = -999f; Puxoes = 0; nHist = 0; PuxaoAgora = false;
        }

        /// <summary>Um quadro. <paramref name="desceu"/> = a tecla desceu neste quadro; <paramref name="segurado"/> = está apertada.</summary>
        public void Atualizar(float dt, bool desceu, bool segurado)
        {
            agora += dt < 0f ? 0f : dt;
            PuxaoAgora = false;
            bool soltou = apertado && !segurado;
            if (desceu) { apertado = true; apertouEm = agora; }
            // 07/12/2026 (Play): tecla já apertada quando a pipa ficou no ar (sem a descida neste controle) também conta como segurar
            else if (segurado && !apertado) { apertado = true; apertouEm = agora; }
            float seguraPor = apertado ? agora - apertouEm : 0f;

            switch (Estado)
            {
                case Modo.Livre:
                    if (desceu && agora - fimUltimoToque <= P.janelaDoisToques)
                    {
                        // 2º toque dentro da janela: larga o carretel e este já é o 1º puxão
                        Mudar(Modo.Puxada); Puxoes = 0; nHist = 0; ultimoPuxao = -999f; Puxar();
                        fimUltimoToque = -999f;
                    }
                    else if (apertado && segurado && seguraPor >= P.tSegurar) Mudar(Modo.Recolhendo);
                    break;
                case Modo.Recolhendo:
                    if (!segurado) Mudar(Modo.Livre);
                    break;
                case Modo.Puxada:
                case Modo.SegurandoLinha:
                    if (desceu) { if (Estado == Modo.SegurandoLinha) Mudar(Modo.Puxada); Puxar(); }
                    else if (apertado && segurado && seguraPor >= P.tSegurar) Mudar(Modo.PegandoCarretel);
                    else if (Estado == Modo.Puxada && agora - ultimoPuxao >= P.tOcioPuxada) Mudar(Modo.SegurandoLinha);
                    else if (P.tVoltarSozinho > 0f && agora - ultimoPuxao >= P.tVoltarSozinho) Mudar(Modo.PegandoCarretel);
                    break;
                case Modo.PegandoCarretel:
                    if (TempoNoEstado >= P.tPegarCarretel) Mudar(segurado ? Modo.Recolhendo : Modo.Livre);
                    break;
            }

            if (soltou)
            {
                // um toque curto no modo Livre arma a janela do 2º toque
                if (Estado == Modo.Livre && agora - apertouEm <= P.tToqueMax) fimUltimoToque = agora;
                apertado = false;
            }
        }

        void Puxar()
        {
            float minIntervalo = P.fMaxPuxoes > 0f ? 1f / P.fMaxPuxoes : 0f;
            if (agora - ultimoPuxao < minIntervalo - 1e-4f) return;   // mais rápido que o teto: não conta (autoclicker)
            ultimoPuxao = agora;
            PuxaoAgora = true;
            Puxoes++;
            historico[iHist] = agora; iHist = (iHist + 1) % historico.Length; if (nHist < historico.Length) nHist++;
        }

        /// <summary>Puxões válidos por segundo na última <see cref="Parametros.janelaFrequencia"/> (0 fora da puxada).</summary>
        public float Frequencia
        {
            get
            {
                if (!(Estado == Modo.Puxada || Estado == Modo.SegurandoLinha) || nHist == 0) return 0f;
                float jan = P.janelaFrequencia > 0.1f ? P.janelaFrequencia : 0.1f;
                int c = 0;
                for (int i = 0; i < nHist; i++) if (agora - historico[i] <= jan) c++;
                return c / jan;
            }
        }

        void Mudar(Modo m) { if (Estado == m) return; Estado = m; desdeEstado = agora; }
    }
}
