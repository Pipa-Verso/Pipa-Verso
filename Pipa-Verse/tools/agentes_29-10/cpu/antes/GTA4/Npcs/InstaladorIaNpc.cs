using UnityEngine;

namespace PipaVerse.GTA4
{
    // Liga a IA do GTA IV nos moradores SEM editar o NpcsGenies/VidaNpc: a cada 2 s, todo VidaNpc com ficha ganha
    // CerebroNpc + DesvioNpc + AmbienteNpc. Também liga Testemunhas (POL-03) e o fogo como obstáculo (NPC-18).
    // Teclas de teste (só no Editor, com 'teclasDeTeste' ligado): F6 briga, F7 rojão, F8 morador caído, F9 tiro — no ponto à frente do jogador.
    public class InstaladorIaNpc : MonoBehaviour
    {
        public static bool Ativo = true;
        public bool teclasDeTeste = true;
        float prox, proxTestemunhas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (!Ativo || FindFirstObjectByType<InstaladorIaNpc>() != null) return;
            new GameObject("IaNpc_GTA4").AddComponent<InstaladorIaNpc>();
        }

        void Awake() { Testemunhas.Ligar(); DesvioNpc.LigarFogo(); }

        void Update()
        {
            if (!Ativo) return;
            if (Time.time >= proxTestemunhas) { proxTestemunhas = Time.time + 0.5f; Testemunhas.Atualizar(); }
            if (Time.time >= prox)
            {
                prox = Time.time + 2f;
                foreach (var v in FindObjectsByType<VidaNpc>(FindObjectsSortMode.None))
                {
                    if (v.ficha == null || v.GetComponent<CerebroNpc>() != null) continue;
                    v.gameObject.AddComponent<CerebroNpc>();
                    v.gameObject.AddComponent<DesvioNpc>();
                    v.gameObject.AddComponent<AmbienteNpc>();
                }
            }
#if UNITY_EDITOR
            if (teclasDeTeste) Teclas();
#endif
        }

#if UNITY_EDITOR
        void Teclas()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current; if (kb == null) return;
            var j = FindFirstObjectByType<Jogador>(); if (j == null) return;
            var p = j.transform.position + Tri.Frente(j.facing) * 6f;
            if (kb.f6Key.wasPressedThisFrame) EventosUrbanos.Anunciar(TipoEvento.Briga, p, j.gameObject, null);
            if (kb.f7Key.wasPressedThisFrame) EventosUrbanos.Anunciar(TipoEvento.Rojao, p, null, null);
            if (kb.f8Key.wasPressedThisFrame) { CerebroNpc perto = null; float md = 400f; foreach (var c in CerebroNpc.Todos) { float d = (c.transform.position - p).sqrMagnitude; if (d < md) { md = d; perto = c; } } if (perto != null) EventosUrbanos.Anunciar(TipoEvento.Ferido, perto.transform.position, null, perto.gameObject); }
            if (kb.f9Key.wasPressedThisFrame) EventosUrbanos.Anunciar(TipoEvento.Tiro, p, j.gameObject, null);
        }
#endif
    }
}
