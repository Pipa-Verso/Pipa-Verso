using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Escalada de laje de um andar (2,4 a 3,2 m) com a animação aprovada no Blender em 05/10/2026
    /// ("escalar_laje_APROVADA" → Resources/pose_escalar_laje.json): agacha, salta, pé direito pisa na parede, agarra a
    /// quina, puxa, apoia as mãos na laje, joelho em cima, levanta. Referencial do clipe: origem nos pés no começo,
    /// frente = para a parede, parede a 0,85 m, piso da laje a 2,80 m. Para a laje real, a diferença de altura entra aos
    /// poucos enquanto o corpo está no ar (0 com os pés no chão no começo, inteira desde a pegada na quina).
    /// </summary>
    public class EscaladaLaje : MonoBehaviour
    {
        const string CLIPE = "pose_escalar_laje";
        const float PAREDE_CLIPE = 0.85f, ALTURA_CLIPE = 2.80f, QUADRIL_EM_PE = 0.745f;
        const float Q_SALTO = 12f, Q_PEGA = 26f;          // quadros: sai do chão / mãos na quina
        public const float MIN = 2.4f, MAX = 3.25f;
        // 01/12/2026 (vídeo: subir na laje levava 4,0 s, 121 quadros a 30 q/s): 2× → ~2,0 s; segurando Shift mais 1,4× (~1,4 s).
        // Só o relógio muda: o ajuste de altura e os contatos são pelo quadro.
        const float FPS = 30f * 2f, FATOR_SHIFT = 1.4f;
        Jogador j; CharacterController cc;
        Vector3 origem; Quaternion rot; float dif, quadroT, topo; bool ativo;
        public bool Ativo => ativo;

        void Awake() { j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>(); }

        /// <summary>Começa a escalada: 'borda' = ponto da parede (x, z) na altura do topo; 'paraDentro' = horizontal, para a parede.</summary>
        public bool Comecar(Vector3 pes, Vector3 borda, Vector3 paraDentro, float topoY)
        {
            if (ativo || PoseCalculadaGenies.Quadros(CLIPE) == 0) return false;
            var w = new Vector3(paraDentro.x, 0f, paraDentro.z).normalized;
            rot = Quaternion.LookRotation(w, Vector3.up);
            var p = new Vector3(borda.x, pes.y, borda.z) - w * PAREDE_CLIPE;
            origem = p; topo = topoY; dif = (topoY - pes.y) - ALTURA_CLIPE; quadroT = 0f; ativo = true;
            j.congelado = true; j.poseFixa = "idle"; j.PesoCena = 1f;
            if (cc != null) cc.enabled = false;
            j.facing = Tri.YawDe(w); j.transform.rotation = Tri.Rot(j.facing);
            Aplicar(0f);
            return true;
        }

        void Update()
        {
            if (!ativo) return;
            var it = j.UltimaIntencao;
            quadroT += Time.deltaTime * FPS * (it != null && it.run ? FATOR_SHIFT : 1f);
            int q = PoseCalculadaGenies.Quadros(CLIPE);
            float quadro = Mathf.Min(quadroT, q - 1);
            Aplicar(quadro);
            if (quadro >= q - 1) Terminar();
        }

        void Aplicar(float quadro)
        {
            float u = Mathf.Clamp01((quadro - Q_SALTO) / (Q_PEGA - Q_SALTO));
            var o = origem + Vector3.up * (dif * u * u * (3f - 2f * u));
            j.PoseCena(CLIPE, quadro, o, rot);
            var h = PoseCalculadaGenies.QuadrilEm(CLIPE, quadro);
            j.transform.position = o + rot * new Vector3(h.x, 0f, h.z) + Vector3.up * (h.y - QUADRIL_EM_PE);
        }

        void Terminar()
        {
            int q = PoseCalculadaGenies.Quadros(CLIPE);
            var h = PoseCalculadaGenies.QuadrilEm(CLIPE, q - 1);
            var pes = origem + rot * new Vector3(h.x, 0f, h.z); pes.y = topo + 0.02f;
            ativo = false;
            if (cc != null) cc.enabled = true;
            j.Teleportar(pes);
            j.FimPoseCena(); j.PesoCena = 1f;
            j.poseFixa = null; j.congelado = false;
        }
    }
}
