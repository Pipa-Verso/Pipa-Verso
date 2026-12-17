using UnityEngine;

namespace PipaVerse.Audio
{
    /// <summary>
    /// Sons da cidade (13/10/2026, pacotes grátis da Asset Store que o Eduardo importou). Montado pelo Editor/BancoSonsGerar
    /// (Resources/BancoSons.asset): só o que está aqui entra no build, o resto dos pacotes fica de fora.
    /// </summary>
    public class BancoSons : ScriptableObject
    {
        [System.Serializable]
        public class Passos
        {
            public string chao;
            public AudioClip[] andar, correr, pular;
        }

        /// <summary>Voz de gente (Voices - Essentials, 13/10): uma para homem, outra para mulher.</summary>
        [System.Serializable]
        public class Voz
        {
            public AudioClip[] ataque, apanhar, dor, pular, pousar, folego, susto, risada, suspiro, tosse, pigarro;
        }

        [Header("Ambiente (2D, em laço)")]
        public AudioClip ambienteDia, passarosDia, ambienteNoite, grilosNoite, vento;
        [Header("Lugares (3D, em laço)")]
        public AudioClip criancasBrincando;
        [Header("Trânsito")]
        public AudioClip motorParado, motorAndando, onibusAndando;
        public AudioClip[] buzina;
        [Header("Luta")]
        public AudioClip[] socoAr, chuteAr, acertoRosto, acertoCorpo;
        [Header("Animais")]
        public AudioClip[] cao, gato, galinha, pombo;
        [Header("Água")]
        public AudioClip[] cairNaAgua, sairDaAgua;
        public AudioClip mergulhar, embaixoDagua;
        [Header("Chuva (18/10/2026, etapa 2)")]
        [Tooltip("Laços 2D: chuva fraca, chuva forte, chuva no telhado de metal, trovoada de fundo (tempestade).")]
        public AudioClip chuvaFraca, chuvaForte, chuvaTelhadoMetal, trovoada;
        [Tooltip("Trovões de uma vez (sem chuva/vento no fundo).")]
        public AudioClip[] trovoes;
        [Header("Outros")]
        public AudioClip elevador;
        public AudioClip[] moedas;
        public Passos[] passos;
        [Header("Vozes")]
        public Voz vozHomem, vozMulher;

        static BancoSons atual;
        public static BancoSons Atual => atual != null ? atual : (atual = Resources.Load<BancoSons>("BancoSons"));

        public static AudioClip Um(AudioClip[] l) => l == null || l.Length == 0 ? null : l[Random.Range(0, l.Length)];
    }
}
