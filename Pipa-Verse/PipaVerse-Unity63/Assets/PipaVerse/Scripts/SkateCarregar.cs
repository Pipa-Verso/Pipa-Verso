using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Pegar, carregar e largar o skate (16/10/2026, animações APROVADAS no Blender: sk_pegar / sk_carregar / sk_largar,
    /// skate_genies_pegar_aprovado_2026-10-16.blend). Z perto de um skate parado: o corpo se alinha ao shape e toca o pegar
    /// (pisa no tail, o shape sobe, a mão pega o nose por cima). Carregando: anda normal (as pernas são do andar), o tronco e o
    /// braço ficam na pose de carregar e o shape vai preso na mão. Z de novo: toca o largar (tail no chão, o nose tomba e o
    /// shape cai nas rodas) e o shape fica estacionado onde caiu; o E sobe nele como sempre.
    /// O lugar do shape em cada quadro vem de Resources/skate_&lt;clipe&gt;.json (espaço da origem do corpo, eixo do Unity).
    /// </summary>
    [DefaultExecutionOrder(32000)]                       // depois da pose calculada: o shape segue a mão já posada
    public class SkateCarregar : MonoBehaviour
    {
        const float ALCANCE = 1.6f;                     // o mesmo alcance do E para subir
        enum Estado { Nada, Pegando, Carregando, Largando }
        class Clipe
        {
            public string pose; public int n; public Vector3[] pos; public Quaternion[] rot;
            [System.Serializable] class J { public int quadros; public float[] pos; public float[] rot; }
            public static Clipe Ler(string nome)
            {
                var c = new Clipe { pose = "pose_skate_" + nome };
                var ta = Resources.Load<TextAsset>("skate_" + nome); var j = ta != null ? JsonUtility.FromJson<J>(ta.text) : null;
                c.n = j != null ? j.quadros : 1; c.pos = new Vector3[c.n]; c.rot = new Quaternion[c.n];
                for (int i = 0; i < c.n; i++)
                {
                    c.pos[i] = j != null ? new Vector3(j.pos[i * 3], j.pos[i * 3 + 1], j.pos[i * 3 + 2]) : Vector3.zero;
                    c.rot[i] = j != null ? new Quaternion(j.rot[i * 4], j.rot[i * 4 + 1], j.rot[i * 4 + 2], j.rot[i * 4 + 3]) : Quaternion.identity;
                }
                return c;
            }
            public Vector3 Pos(float q) { q = Mathf.Clamp(q, 0f, n - 1); int a = (int)q, b = Mathf.Min(a + 1, n - 1); return Vector3.Lerp(pos[a], pos[b], q - a); }
            public Quaternion Rot(float q) { q = Mathf.Clamp(q, 0f, n - 1); int a = (int)q, b = Mathf.Min(a + 1, n - 1); return Quaternion.Slerp(rot[a], rot[b], q - a); }
        }
        static Clipe cPegar, cCarregar, cLargar;

        Jogador j; CharacterController cc; Skate sk; Skateboard board; Transform mao;
        Estado estado; float tC, yawC; Vector3 origemC; Quaternion rotC; Vector3 maoPos; Quaternion maoRot; bool medirMao;

        /// <summary>
        /// 02/12/2026 (item 14): chamado no fim do clipe de pegar com o skate que subiu. Devolve true se ele foi guardado na bag (o Jogo
        /// esconde o skate do jogador e marca o save); false = segue para a mão (skates públicos).
        /// </summary>
        public static System.Func<Skateboard, bool> GuardarNaBag;

        public bool Carregando => estado == Estado.Carregando;
        public bool Ocupado => estado != Estado.Nada;

        void Awake()
        {
            j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>(); sk = GetComponent<Skate>();
            if (cPegar == null) { cPegar = Clipe.Ler("pegar"); cCarregar = Clipe.Ler("carregar"); cLargar = Clipe.Ler("largar"); }
        }

        /// <summary>Distância até o skate parado mais perto que dá para pegar (infinito se nenhum).</summary>
        public float DistanciaPegar() { if (Ocupado || (sk != null && sk.Ativo) || j == null || j.congelado || !j.grounded) return float.PositiveInfinity; MaisPerto(out float d); return d; }

        /// <summary>Z: pega o skate perto, ou larga o que está na mão. Devolve true se usou a tecla.</summary>
        public bool AlternarPegar()
        {
            if (estado == Estado.Carregando) { ComecarLargar(); return true; }
            if (Ocupado || (sk != null && sk.Ativo) || j == null || j.congelado || !j.grounded) return false;
            var b = MaisPerto(out _); if (b == null) return false;
            board = b; board.Montar(true);
            yawC = Tri.YawDe(Vector3.ProjectOnPlane(b.transform.forward, Vector3.up)); rotC = Tri.Rot(yawC);
            var chao = b.transform.position - b.transform.up * b.AlturaOrigem;
            origemC = chao - rotC * cPegar.Pos(0f);                               // o corpo vai para onde o shape está no 1º quadro
            Mover(origemC); j.facing = yawC; transform.rotation = rotC;
            j.congelado = true; j.PesoCena = 1f; j.PesoPernas = 1f; estado = Estado.Pegando; tC = 0f;
            return true;
        }

        void ComecarLargar()
        {
            yawC = j.facing; rotC = Tri.Rot(yawC); origemC = transform.position;
            j.congelado = true; j.PesoPernas = 1f; estado = Estado.Largando; tC = 0f;
        }

        Skateboard MaisPerto(out float dist)
        {
            Skateboard melhor = null; dist = float.PositiveInfinity;
            foreach (var b in Skateboard.Todos)
            {
                if (b.Montado) continue;
                var d = b.transform.position - transform.position; float y = d.y; d.y = 0f;
                if (d.magnitude < ALCANCE && d.magnitude < dist && Mathf.Abs(y) < 1.0f) { dist = d.magnitude; melhor = b; }
            }
            return melhor;
        }

        void Mover(Vector3 p) { bool on = cc != null && cc.enabled; if (cc) cc.enabled = false; transform.position = p; if (cc) cc.enabled = on; }

        void Update()
        {
            if (estado == Estado.Nada) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f); tC += dt; float q = tC * 30f;
            switch (estado)
            {
                case Estado.Pegando:
                    j.PoseCena(cPegar.pose, Mathf.Min(q, cPegar.n - 1), origemC, rotC);
                    if (q >= cPegar.n - 1)
                    {
                        // 02/12/2026 (item 14, Eduardo: "depois q pega o skate quero q ele fique na bag"): o skate do jogador vai para a
                        // bag no fim do clipe de pegar (aprovado) e o corpo volta ao normal; skate público continua na mão, como antes
                        if (GuardarNaBag != null && GuardarNaBag(board)) { board.Montar(false); board = null; mao = null; j.FimPoseCena(); j.PesoCena = 1f; j.PesoPernas = 1f; j.congelado = false; estado = Estado.Nada; break; }
                        estado = Estado.Carregando; j.congelado = false; medirMao = true;
                    }
                    break;
                case Estado.Carregando:
                    j.PesoPernas = 0f;                                                 // as pernas e o quadril seguem o andar
                    j.PoseCena(cCarregar.pose, 0f, transform.position, Tri.Rot(j.facing));
                    break;
                case Estado.Largando:
                    j.PoseCena(cLargar.pose, Mathf.Min(q, cLargar.n - 1), origemC, rotC);
                    if (q >= cLargar.n - 1) Terminar();
                    break;
            }
        }

        void LateUpdate()
        {
            if (estado == Estado.Nada || board == null) return;
            if (mao == null) foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "RightHand") { mao = t; break; }
            if (estado == Estado.Carregando && mao != null)
            {
                if (medirMao)                                                     // 1º quadro carregando: guarda o shape em relação à mão
                {
                    maoPos = mao.InverseTransformPoint(board.transform.position); maoRot = Quaternion.Inverse(mao.rotation) * board.transform.rotation; medirMao = false;
                }
                board.transform.SetPositionAndRotation(mao.TransformPoint(maoPos), mao.rotation * maoRot);
                return;
            }
            var c = estado == Estado.Pegando ? cPegar : cLargar; float q = Mathf.Min(tC * 30f, c.n - 1);
            var rb = rotC * c.Rot(q);
            board.transform.SetPositionAndRotation(origemC + rotC * c.Pos(q) + rb * Vector3.up * board.AlturaOrigem, rb);
        }

        void Terminar()
        {
            var fwd = Vector3.ProjectOnPlane(board.transform.forward, Vector3.up);
            var chao = board.transform.position - board.transform.up * board.AlturaOrigem;
            board.Estacionar(chao, Tri.YawDe(fwd.sqrMagnitude > 1e-4f ? fwd : Tri.Frente(yawC)));
            board.Montar(false); board = null; mao = null;
            j.FimPoseCena(); j.PesoCena = 1f; j.PesoPernas = 1f; j.congelado = false; estado = Estado.Nada;
        }

        /// <summary>Teleporte/troca de cena com o skate na mão: larga na hora, no chão onde está.</summary>
        public void SoltarNaHora()
        {
            if (estado == Estado.Nada) return;
            if (board != null) { board.Estacionar(transform.position + Tri.Rot(j.facing) * Vector3.right * 0.4f, j.facing); board.Montar(false); board = null; }
            j.FimPoseCena(); j.PesoCena = 1f; j.PesoPernas = 1f; j.congelado = false; estado = Estado.Nada; mao = null;
        }
    }
}
