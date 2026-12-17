using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Jobs;

namespace PipaVerse.AvatarProprio
{
    /// <summary>
    /// 05/11/2026 (agente EE, CPU do quadro na build: 28 ms na Alta): repõe as juntas da forma do corpo
    /// (<see cref="FormaCorpoOssos"/>) de todos os personagens num job Burst por transformação, no mesmo ponto do quadro em
    /// que cada personagem fazia isso sozinho (LateUpdate, ordem −1000: depois do Animator, antes dos pés no chão e do resto).
    /// Mesma regra: o osso só é regravado quando a posição local mudou (o Animator mexeu nele) — personagem longe animado a
    /// cada 2–4 quadros continua sem marcar a hierarquia como mudada. Osso destruído é pulado (como o <c>if (o)</c> de antes).
    /// Medido no editor: 112 LateUpdate, 2,2 ms/quadro → ver production/qa/evidence/cpu-2026-11-05.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class FormaCorpoOssosLote : MonoBehaviour
    {
        static FormaCorpoOssosLote atual;
        static readonly List<FormaCorpoOssos> todos = new List<FormaCorpoOssos>();
        static bool sujo = true;

        TransformAccessArray ossos;
        NativeArray<Vector3> alvo;

        /// <summary>Personagem ligado: entra no lote (cria o lote na primeira vez, só em Play).</summary>
        internal static void Registrar(FormaCorpoOssos f)
        {
            if (!Application.isPlaying) return;
            if (!todos.Contains(f)) todos.Add(f);
            sujo = true;
            if (atual == null)
            {
                var go = new GameObject("FormaCorpoOssosLote") { hideFlags = HideFlags.HideAndDontSave };
                DontDestroyOnLoad(go);
                atual = go.AddComponent<FormaCorpoOssosLote>();
            }
        }

        /// <summary>Personagem desligado/destruído: sai do lote.</summary>
        internal static void Tirar(FormaCorpoOssos f)
        {
            if (todos.Remove(f)) sujo = true;
        }

        /// <summary>A lista de ossos de um personagem mudou (<see cref="FormaCorpoOssos.Definir"/>).</summary>
        internal static void Mudou() => sujo = true;

        void Remontar()
        {
            sujo = false;
            Liberar();
            int n = 0;
            for (int i = todos.Count - 1; i >= 0; i--)
            {
                var f = todos[i];
                if (f == null) { todos.RemoveAt(i); continue; }
                foreach (var o in f.Ossos) if (o) n++;   // osso já destruído fica de fora (o if (o) de antes)
            }
            var t = new Transform[n];
            alvo = new NativeArray<Vector3>(n, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            int k = 0;
            foreach (var f in todos)
            {
                var o = f.Ossos; var p = f.Posicoes;
                for (int i = 0; i < o.Count; i++) if (o[i]) { t[k] = o[i]; alvo[k] = p[i]; k++; }
            }
            ossos = new TransformAccessArray(t);   // destruído depois daqui: TransformAccess.isValid = false, o job pula
        }

        void LateUpdate()
        {
            if (sujo) Remontar();
            if (!ossos.isCreated || ossos.length == 0) return;
            new Repor { alvo = alvo }.Schedule(ossos).Complete();
        }

        [BurstCompile]
        struct Repor : IJobParallelForTransform
        {
            [ReadOnly] public NativeArray<Vector3> alvo;
            public void Execute(int i, TransformAccess t)
            {
                if (!t.isValid) return;
                var p = alvo[i];
                if (t.localPosition != p) t.localPosition = p;   // mesmo teste de antes (Vector3 !=, tolerância da Unity)
            }
        }

        void Liberar()
        {
            if (ossos.isCreated) ossos.Dispose();
            if (alvo.IsCreated) alvo.Dispose();
        }

        void OnDestroy()
        {
            Liberar();
            if (atual == this) { atual = null; sujo = true; }
        }
    }
}
