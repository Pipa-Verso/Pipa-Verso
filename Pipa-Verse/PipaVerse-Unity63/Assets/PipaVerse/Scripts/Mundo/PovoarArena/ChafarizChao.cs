using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>Chafariz de chão (jatos que sobem do piso): partículas só perto da câmera; PC fraco com metade das gotas.</summary>
    public class ChafarizChao : MonoBehaviour
    {
        public float raio = 70f;
        ParticleSystem[] jatos; float[] taxa; bool ligado = true; float proximo;

        void Start()
        {
            jatos = GetComponentsInChildren<ParticleSystem>(true);
            taxa = new float[jatos.Length];
            float k = Demo.MenuInicial.MaquinaFraca ? 0.5f : 1f;
            for (int i = 0; i < jatos.Length; i++) { var e = jatos[i].emission; taxa[i] = e.rateOverTimeMultiplier * k; e.rateOverTimeMultiplier = taxa[i]; }
        }

        void Update()
        {
            if (Time.time < proximo) return;
            proximo = Time.time + 0.5f;
            var cam = Camera.main; if (cam == null) return;
            bool perto = (cam.transform.position - transform.position).sqrMagnitude < raio * raio;
            if (perto == ligado) return;
            ligado = perto;
            foreach (var j in jatos) { if (perto) j.Play(true); else j.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
        }
    }
}
