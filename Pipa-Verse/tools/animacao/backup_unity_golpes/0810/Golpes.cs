using UnityEngine;
using UnityEngine.InputSystem;

namespace PipaVerse
{
    /// <summary>
    /// Luta (07/10/2026), golpes APROVADOS no Blender pelo Eduardo (golpes_genies.blend, kb_*_APROVADA; exportados por
    /// tools/animacao/kb/exportar_kb_unity.py com dedos e torção do antebraço):
    /// clique ESQUERDO = socos em sequência: jab (mão da frente) → direto → gancho → uppercut;
    /// clique DIREITO = chutes em sequência: chute circular → teep → joelhada.
    /// Clicar durante um golpe guarda o próximo da sequência; parando de clicar por mais de <see cref="JANELA_COMBO"/> s,
    /// a sequência recomeça. Todo golpe começa e termina na guarda; entre os golpes o lutador fica em guarda viva
    /// (pose_kb_guarda em laço) por <see cref="GUARDA_S"/> s ou até andar. A entrada e a saída da pose são misturadas
    /// com a animação normal em <see cref="MISTURA_S"/> s (sem pulo de pose).
    /// </summary>
    public class Golpes : MonoBehaviour
    {
        static readonly string[] SOCOS = { "pose_kb_jab", "pose_kb_direto", "pose_kb_gancho", "pose_kb_uppercut" };
        static readonly string[] CHUTES = { "pose_kb_circular", "pose_kb_teep", "pose_kb_joelhada" };
        const string GUARDA = "pose_kb_guarda";
        const float JANELA_COMBO = 0.6f;   // s depois do fim de um golpe em que o próximo clique continua a sequência
        const float GUARDA_S = 1.5f;       // s de guarda viva depois do último golpe
        const float MISTURA_S = 0.12f;     // s de mistura na entrada e na saída da pose de luta

        // quadro do impacto de cada golpe (Blender, 30 q/s) e alcance a partir do centro do jogador (m)
        static float Impacto(string c) => c switch
        {
            "pose_kb_jab" => 6f, "pose_kb_direto" => 6f, "pose_kb_gancho" => 6f, "pose_kb_uppercut" => 7f,
            "pose_kb_circular" => 10f, "pose_kb_teep" => 9f, "pose_kb_joelhada" => 9f, _ => 6f
        };
        static float Alcance(string c) => c switch
        {
            "pose_kb_circular" => 1.2f, "pose_kb_teep" => 1.2f, "pose_kb_joelhada" => 0.8f, _ => 0.95f
        };

        Jogador j;
        Quaternion rot; Vector3 origem;
        string clipe; float t; bool ativo, acertou, emGuarda, entrando;
        float tGuarda, fimGolpe = -10f, peso;
        int idxSoco, idxChute; string filaClipe;
        public bool Ativo => ativo;

        void Awake() { j = GetComponent<Jogador>(); }

        /// <summary>Clique esquerdo: próximo soco da sequência (jab → direto → gancho → uppercut).</summary>
        public bool Bater() => Proximo(true);

        /// <summary>Clique direito: próximo chute da sequência (circular → teep → joelhada).</summary>
        public bool Chutar() => Proximo(false);

        /// <summary>Tecla/botão de soco (G / X do controle): o mesmo que o clique esquerdo.</summary>
        public bool Socar() => Proximo(true);

        bool Proximo(bool soco)
        {
            if (ativo && !emGuarda)
            {
                if (filaClipe == null) filaClipe = ProximoClipe(soco);
                return true;
            }
            if (!ativo && (j == null || j.congelado || j.Escalando)) return false;
            return Comecar(ProximoClipe(soco));
        }

        /// <summary>Escolhe o golpe: continua a sequência se o último terminou há pouco (ou ainda está em guarda).</summary>
        string ProximoClipe(bool soco)
        {
            bool continua = emGuarda || ativo || Time.time - fimGolpe < JANELA_COMBO;
            if (soco)
            {
                if (!continua) idxSoco = 0;
                var c = SOCOS[idxSoco % SOCOS.Length]; idxSoco++; idxChute = 0; return c;
            }
            else
            {
                if (!continua) idxChute = 0;
                var c = CHUTES[idxChute % CHUTES.Length]; idxChute++; idxSoco = 0; return c;
            }
        }

        bool Comecar(string c)
        {
            if (string.IsNullOrEmpty(c) || PoseCalculadaGenies.Quadros(c) == 0) return false;
            entrando = !ativo;                 // vindo da animação normal: mistura a entrada
            if (!ativo) { origem = transform.position; rot = Tri.Rot(j.facing); peso = 0f; }
            clipe = c; t = 0f; ativo = true; emGuarda = false; acertou = false; filaClipe = null;
            j.congelado = true; j.poseFixa = "idle";
            j.PesoCena = peso;
            j.PoseCena(clipe, 0f, origem, rot);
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

        /// <summary>Andar (WASD, setas ou analógico) tira da guarda.</summary>
        static bool QuerAndar()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed ||
                               kb.upArrowKey.isPressed || kb.downArrowKey.isPressed || kb.leftArrowKey.isPressed || kb.rightArrowKey.isPressed ||
                               kb.spaceKey.isPressed)) return true;
            var pad = Gamepad.current;
            return pad != null && pad.leftStick.ReadValue().sqrMagnitude > 0.09f;
        }

        void Terminar()
        {
            ativo = false; emGuarda = false; filaClipe = null;
            j.FimPoseCena(); j.PesoCena = 1f; j.poseFixa = null; j.congelado = false;
        }

        void Update()
        {
            if (!ativo) return;
            float dt = Time.deltaTime;
            if (emGuarda)
            {
                // guarda viva em laço; sai andando ou depois de GUARDA_S (a saída mistura de volta à animação normal)
                tGuarda += dt;
                bool sair = QuerAndar() || tGuarda > GUARDA_S;
                peso = sair ? Mathf.MoveTowards(peso, 0f, dt / MISTURA_S) : 1f;
                j.PesoCena = peso;
                int qg = PoseCalculadaGenies.Quadros(GUARDA);
                j.PoseCena(GUARDA, Mathf.Repeat(tGuarda * 30f, qg), origem, rot);
                if (sair && peso <= 0.001f) Terminar();
                else if (sair && QuerAndar() && peso < 0.5f) Terminar();
                return;
            }
            t += dt;
            if (entrando) { peso = Mathf.MoveTowards(peso, 1f, dt / MISTURA_S); if (peso >= 1f) entrando = false; }
            else peso = 1f;
            j.PesoCena = peso;
            int q = PoseCalculadaGenies.Quadros(clipe);
            float quadro = Mathf.Min(t * 30f, q - 1);
            j.PoseCena(clipe, quadro, origem, rot);
            if (!acertou && quadro >= Impacto(clipe)) { acertou = true; Acertar(); }
            if (quadro < q - 1) return;
            fimGolpe = Time.time;
            if (filaClipe != null) { var c = filaClipe; Comecar(c); return; }
            // golpe terminou na guarda: fica em guarda viva (a guarda em laço começa no mesmo quadro 0)
            emGuarda = true; tGuarda = 0f; peso = 1f;
        }
    }
}
