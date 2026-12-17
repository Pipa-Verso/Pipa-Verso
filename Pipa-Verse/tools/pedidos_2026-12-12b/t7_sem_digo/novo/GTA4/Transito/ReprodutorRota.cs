using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// TRA-11: reprodutor de rota gravada, com interpolação Hermite (posição + velocidade de cada quadro), como o GTA IV faz entre
    /// os quadros de 236 ms. Move o transform (carro de missão, ônibus de linha). Fonte: arquivo em persistentDataPath/rotas ou
    /// um TextAsset .bytes em Resources (<see cref="recurso"/>).
    /// </summary>
    public class ReprodutorRota : MonoBehaviour
    {
        public string nome = "rota";
        public TextAsset recurso;
        public bool tocarAoIniciar, repetir;
        public float velocidade = 1f;
        List<GravadorRota.Quadro> q; float t; public bool Tocando { get; private set; }
        public float Duracao => q != null && q.Count > 0 ? q[q.Count - 1].t : 0f;

        void Start() { if (tocarAoIniciar) Tocar(); }

        public bool Carregar()
        {
            byte[] dados = recurso != null ? recurso.bytes : null;
            if (dados == null) { var arq = Path.Combine(Application.persistentDataPath, "rotas", nome + ".rrr"); if (File.Exists(arq)) dados = File.ReadAllBytes(arq); }
            if (dados == null) return false;
            q = GravadorRota.Ler(dados); return q.Count >= 2;
        }

        public void Tocar() { if (q == null && !Carregar()) { Debug.LogWarning($"[GTA4/Rota] sem rota '{nome}'"); return; } t = 0f; Tocando = true; }
        public void Parar() => Tocando = false;

        void Update()
        {
            if (!Tocando || q == null) return;
            t += Time.deltaTime * velocidade;
            if (t >= Duracao) { if (repetir) t = 0f; else { Tocando = false; t = Duracao; } }
            int i = 0; while (i < q.Count - 2 && q[i + 1].t <= t) i++;
            var a = q[i]; var b = q[i + 1]; float h = Mathf.Max(1e-3f, b.t - a.t); float u = Mathf.Clamp01((t - a.t) / h);
            // Hermite cúbico com as velocidades gravadas como tangentes
            float u2 = u * u, u3 = u2 * u;
            var pos = (2 * u3 - 3 * u2 + 1) * a.pos + (u3 - 2 * u2 + u) * h * a.vel + (-2 * u3 + 3 * u2) * b.pos + (u3 - u2) * h * b.vel;
            var ra = Rot(a); var rb = Rot(b);
            transform.SetPositionAndRotation(pos, Quaternion.Slerp(ra, rb, u));
        }

        static Quaternion Rot(GravadorRota.Quadro f)
        {
            var frente = Vector3.Cross(f.direita, f.topo);
            return frente.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(frente.normalized, f.topo.normalized) : Quaternion.identity;
        }
    }
}
