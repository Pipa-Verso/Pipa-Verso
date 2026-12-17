using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Socos com as animações aprovadas no Blender em 05/10/2026: "soco_direto_APROVADA" (jab de esquerda, 19 quadros) e
    /// "soco_cruzado_APROVADA" (cruzado de direita, 22 quadros, sem nenhum membro entrando no corpo). Os clipes são no
    /// lugar e começam e terminam na guarda. Combo: 1º toque = direto; tocar de novo durante o direto ou logo depois = cruzado.
    /// Botão: G no teclado, X no controle. O chute e a reação dos NPCs entram depois, quando forem aprovados.
    /// </summary>
    public class Golpes : MonoBehaviour
    {
        const string DIRETO = "pose_soco_direto", CRUZADO = "pose_soco_cruzado", CHUTE = "pose_chute";
        // quadro do impacto de cada golpe (Blender) e alcance a partir do centro do jogador (m)
        static float Impacto(string c) => c == DIRETO ? 5f : c == CRUZADO ? 6f : 11f;
        static float Alcance(string c) => c == CHUTE ? 1.15f : 0.95f;
        bool acertou;
        const float JANELA_COMBO = 0.45f;   // segundos depois do direto em que o próximo toque ainda vira cruzado
        Jogador j;
        Quaternion rot; float t, fimDireto = -10f, fimCruzado = -10f; string clipe; bool ativo, proximo, proximoChute;
        public bool Ativo => ativo;

        void Awake() { j = GetComponent<Jogador>(); }

        /// <summary>Toque no botão de chute (chute frontal com a perna direita). Ignorado no meio de outro golpe.</summary>
        public bool Chutar()
        {
            if (ativo) return true;
            if (j == null || j.congelado || j.Escalando) return false;
            return Comecar(CHUTE);
        }

        /// <summary>Toque no botão de soco. Começa o direto, ou guarda o cruzado se já estiver socando.</summary>
        public bool Socar()
        {
            if (ativo) { if (clipe == DIRETO) proximo = true; return true; }
            if (j == null || j.congelado || j.Escalando) return false;
            bool cruzado = Time.time - fimDireto < JANELA_COMBO;
            return Comecar(cruzado ? CRUZADO : DIRETO);
        }

        /// <summary>
        /// Clique esquerdo do mouse (06/10/2026, pedido do Eduardo): sequência de luta — 1º clique soco direto, 2º soco
        /// cruzado, 3º chute (casa com a reação dos NPCs: cambaleiam no 1º e no 2º golpe e caem no 3º). Clicar durante um
        /// golpe guarda o próximo; parando de clicar por mais de <see cref="JANELA_COMBO"/> s, recomeça do direto.
        /// </summary>
        public bool Bater()
        {
            if (ativo)
            {
                if (clipe == DIRETO) proximo = true;
                else if (clipe == CRUZADO) proximoChute = true;
                return true;
            }
            if (j == null || j.congelado || j.Escalando) return false;
            if (Time.time - fimCruzado < JANELA_COMBO) return Comecar(CHUTE);
            if (Time.time - fimDireto < JANELA_COMBO) return Comecar(CRUZADO);
            return Comecar(DIRETO);
        }

        bool Comecar(string c)
        {
            if (PoseCalculadaGenies.Quadros(c) == 0) return false;
            clipe = c; t = 0f; ativo = true; proximo = false; proximoChute = false; acertou = false;
            rot = Tri.Rot(j.facing);
            j.congelado = true; j.poseFixa = "idle"; j.PesoCena = 1f;
            j.PoseCena(clipe, 0f, transform.position, rot);
            return true;
        }

        /// <summary>No quadro do impacto: o morador mais perto na frente, ao alcance, reage (ReacaoNpc).</summary>
        void Acertar()
        {
            var frente = Tri.Frente(j.facing); frente.y = 0f; var p = transform.position;
            Morador alvo = null; float melhor = Alcance(clipe);
            foreach (var m in FindObjectsByType<Morador>(FindObjectsSortMode.None))
            {
                var d = m.transform.position - p; d.y = 0f;
                if (Mathf.Abs(m.transform.position.y - p.y) > 1.0f) continue;
                float dist = d.magnitude;
                if (dist > melhor || dist < 0.05f || Vector3.Angle(frente, d) > 50f) continue;
                melhor = dist; alvo = m;
            }
            if (alvo == null) return;
            var r = alvo.GetComponent<ReacaoNpc>() ?? alvo.gameObject.AddComponent<ReacaoNpc>();
            r.Atingir(p);
        }

        void Update()
        {
            if (!ativo) return;
            t += Time.deltaTime;
            int q = PoseCalculadaGenies.Quadros(clipe);
            float quadro = Mathf.Min(t * 30f, q - 1);
            j.PoseCena(clipe, quadro, transform.position, rot);
            if (!acertou && quadro >= Impacto(clipe)) { acertou = true; Acertar(); }
            if (quadro < q - 1) return;
            if (clipe == DIRETO && proximo) { Comecar(CRUZADO); return; }
            if (clipe == CRUZADO && proximoChute) { Comecar(CHUTE); return; }
            fimCruzado = clipe == CRUZADO ? Time.time : -10f;
            if (clipe == DIRETO) fimDireto = Time.time; else fimDireto = -10f;
            if (clipe == CHUTE) fimDireto = -10f;
            ativo = false;
            j.FimPoseCena(); j.PesoCena = 1f; j.poseFixa = null; j.congelado = false;
        }
    }
}
