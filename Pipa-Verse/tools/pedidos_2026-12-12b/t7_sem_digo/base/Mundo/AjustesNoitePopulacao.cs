using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 12/11/2026 (t15, Eduardo no vídeo "NPCs a noite", Campão da Praça do Vento: "Ficou de noite, essa galera tem que pegar e ir pra
    /// casa, ficar um ou dois só e esvaziar aqui… algum animal só andando por ali"). Números do <see cref="RecolherNoite"/>: os
    /// padrões abaixo valem se não houver o arquivo opcional Resources/noite_populacao.json (mesmos nomes de campo; só os que mudam).
    /// As horas são as do relógio do jogo (<see cref="CicloDiaNoite.Hora"/>), então seguem qualquer duração de dia/noite do ciclo.
    /// </summary>
    [System.Serializable]
    public class AjustesNoitePopulacao
    {
        /// <summary>Hora em que a molecada e quem está parado nas praças começa a ir embora (ainda claro, entardecer).</summary>
        public float saidaInicio = 17.0f;
        /// <summary>Hora em que só sobram os que ficam (<see cref="ficamPorLugar"/>/<see cref="ficamPorRua"/>).</summary>
        public float saidaFim = 18.6f;
        /// <summary>De manhã: começam a voltar / todos de volta.</summary>
        public float voltaInicio = 6.0f, voltaFim = 8.0f;
        /// <summary>Quantos ficam à noite num lugar de gente junta (praça, campo, parque, arena: 4 ou mais pessoas no mesmo lugar).</summary>
        public int ficamPorLugar = 2;
        /// <summary>Quantos ficam à noite num trecho de rua com 1 a 3 pessoas paradas.</summary>
        public int ficamPorRua = 1;
        /// <summary>A partir de quantas pessoas o lugar conta como "lugar de gente junta".</summary>
        public int gentePraLugar = 4;
        /// <summary>Lado (m) do quadrado de cidade que conta como uma área (fora dos lugares de empinar).</summary>
        public float tamanhoArea = 150f;
        /// <summary>Quem está parado a até este raio (m) do centro de um lugar de empinar conta junto com a molecada dali.</summary>
        public float raioLugarEmpinar = 130f;
        /// <summary>Andando para casa (m/s, passo normal de adulto/criança).</summary>
        public float velocidadeAndar = 1.15f;
        /// <summary>Porta de casa mais longe que se procura (m).</summary>
        public float raioCasa = 220f;
        /// <summary>Cada um sai no seu tempo: espera sorteada de 0 até isto (s) depois de "dar a hora" dele.</summary>
        public float esperaSairMax = 25f;
        /// <summary>Só some (ou volta de manhã) fora da vista e a mais desta distância da câmera (m).</summary>
        public float distanciaSumir = 25f;
        /// <summary>Cães/gatos andando à noite em cada lugar de gente junta que esvaziou.</summary>
        public int animaisPorLugar = 2;
        /// <summary>Quem fica sempre (trecho do nome do morador): vigia, vendedor da barraca da noite…</summary>
        public string[] nomesQueFicam = new string[0];
        /// <summary>Objetos da cena que somem junto com a família (fora da vista): toalha do piquenique.</summary>
        public string[] objetosDoLugar = { "Toalha_piquenique" };

        static AjustesNoitePopulacao atual;
        /// <summary>Os ajustes do jogo (carregados uma vez, do Resources).</summary>
        public static AjustesNoitePopulacao Atual => atual ?? (atual = Carregar());

        static AjustesNoitePopulacao Carregar()
        {
            var a = new AjustesNoitePopulacao();
            var ta = Resources.Load<TextAsset>("noite_populacao");
            if (ta != null) { try { JsonUtility.FromJsonOverwrite(ta.text, a); } catch (System.Exception e) { Debug.LogWarning("noite_populacao.json: " + e.Message); } }
            return a;
        }

        /// <summary>0 = todo mundo na rua (dia), 1 = só os que ficam (noite). Sobe na saída e desce na volta, pela hora do jogo.</summary>
        public float FracaoFora(float h)
        {
            float S(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
            if (h >= saidaInicio) return h <= saidaFim ? S(saidaInicio, saidaFim, h) : 1f;
            if (h < voltaInicio) return 1f;
            if (h <= voltaFim) return 1f - S(voltaInicio, voltaFim, h);
            return 0f;
        }
    }
}
