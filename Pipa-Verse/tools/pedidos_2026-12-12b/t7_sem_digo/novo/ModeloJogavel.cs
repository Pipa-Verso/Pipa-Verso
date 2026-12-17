using UnityEngine;

namespace PipaVerse
{
    /// <summary>Modelo jogável (criação de personagem, barbearia, empinadores): prefab + clipes + meta.</summary>
    [System.Serializable]
    public class ModeloJogavel
    {
        public string nome;
        public GameObject prefab;
        public AnimationClip[] clipes;
        public TextAsset meta;
    }
}
