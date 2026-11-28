using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Fila do acabamento de tecido (TingirRoupas), 04/11/2026 (agente E, picos): as texturas novas são feitas por partes, em
    /// vários quadros, num objeto que não morre com o avatar — se o NPC some no meio, o resultado termina do mesmo jeito e fica
    /// no cache para os outros. No máximo <see cref="MaxAoMesmoTempo"/> trabalhos de cada vez (cada um segura ~10 MB de pixels).
    /// Se a fila for destruída (troca de sessão), os trabalhos pendentes avisam quem esperava, que tenta de novo depois.
    /// </summary>
    public class TingirFila : MonoBehaviour
    {
        const int MaxAoMesmoTempo = 3;

        class Trabalho { public IEnumerator rotina; public System.Action aoInterromper; public Transform dono; public bool jogador; public int ordem; }

        static TingirFila inst;
        // 05/11/2026 (agente GG): lista com prioridade (era Queue, por ordem de chegada): o jogador primeiro, depois quem está perto
        // e na tela; fora da tela conta como 2x mais longe (+50 m). Empate: quem chegou antes.
        readonly List<Trabalho> fila = new List<Trabalho>();
        int contador;
        readonly HashSet<Trabalho> ativos = new HashSet<Trabalho>();

        /// <summary>Põe um trabalho na fila. <paramref name="aoInterromper"/> roda se a fila morrer antes de ele terminar.</summary>
        /// <param name="dono">Avatar que pediu (prioridade pela distância/visibilidade; null = fim da fila).</param>
        /// <param name="jogador">Do avatar do jogador: passa na frente de todos.</param>
        public static void Rodar(IEnumerator rotina, System.Action aoInterromper, Transform dono = null, bool jogador = false)
        {
            if (inst == null)
            {
                var g = new GameObject("TingirFila");
                DontDestroyOnLoad(g);
                inst = g.AddComponent<TingirFila>();
            }
            inst.fila.Add(new Trabalho { rotina = rotina, aoInterromper = aoInterromper, dono = dono, jogador = jogador, ordem = inst.contador++ });
            inst.Puxar();
        }

        /// <summary>A cidade saiu (agente F, 04/11/2026): para todos os trabalhos (quem esperava é avisado) e some com a fila.</summary>
        public static void Parar()
        {
            if (inst == null) return;
            var g = inst.gameObject;
            inst.StopAllCoroutines();
            inst.OnDestroy();
            inst = null;
            if (Application.isPlaying) Destroy(g);
        }

        float ociosoDesde = -1f;
        void Update()
        {
            Puxar();
            // 120 s sem trabalho: solta os vetores reaproveitados do TingirRoupas (05/11/2026, agente U: com 10 s o pool era
            // refeito a cada leva do percurso e o heap do IL2CPP, que não devolve memória ao Windows, crescia +176 MB)
            if (ativos.Count > 0 || fila.Count > 0) ociosoDesde = -1f;
            else if (ociosoDesde < 0f) ociosoDesde = Time.unscaledTime;
            else if (Time.unscaledTime - ociosoDesde > 120f) { TingirRoupas.LimparPool(); ociosoDesde = float.MaxValue; }
        }

        void Puxar()
        {
            while (ativos.Count < MaxAoMesmoTempo && fila.Count > 0)
            {
                int i = Melhor();
                var t = fila[i];
                fila.RemoveAt(i);
                ativos.Add(t);
                StartCoroutine(Envolver(t));
            }
        }

        /// <summary>Índice do trabalho mais urgente da fila (menor nota).</summary>
        int Melhor()
        {
            if (fila.Count == 1) return 0;
            var cam = Camera.main;
            Vector3 olho = cam != null ? cam.transform.position : Vector3.zero;
            int melhor = 0; float nm = float.MaxValue; int om = int.MaxValue;
            for (int i = 0; i < fila.Count; i++)
            {
                var t = fila[i];
                float nota;
                if (t.jogador) nota = -1f;
                else if (t.dono == null || cam == null) nota = float.MaxValue * 0.5f;
                else
                {
                    var p = t.dono.position + Vector3.up;
                    nota = (p - olho).sqrMagnitude;
                    var v = cam.WorldToViewportPoint(p);
                    if (v.z <= 0f || v.x < -0.15f || v.x > 1.15f || v.y < -0.15f || v.y > 1.15f) nota = nota * 4f + 2500f;
                }
                if (nota < nm || (nota == nm && t.ordem < om)) { nm = nota; om = t.ordem; melhor = i; }
            }
            return melhor;
        }

        // MoveNext à mão: uma exceção no trabalho não pode segurar a vaga para sempre (quem esperava é avisado)
        IEnumerator Envolver(Trabalho t)
        {
            while (true)
            {
                object atual;
                try
                {
                    if (!t.rotina.MoveNext()) break;
                    atual = t.rotina.Current;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("Tecido: trabalho falhou (" + e.GetBaseException().Message + ")");
                    t.aoInterromper?.Invoke();
                    break;
                }
                yield return atual;
            }
            ativos.Remove(t);
            Puxar();
        }

        void OnDestroy()
        {
            foreach (var t in ativos) t.aoInterromper?.Invoke();
            foreach (var t in fila) t.aoInterromper?.Invoke();
            ativos.Clear(); fila.Clear();
            TingirDxt.SoltarTudo();   // 05/11/2026 (agente GG): jobs de compressão dos trabalhos interrompidos
            if (inst == this) inst = null;
        }
    }
}
