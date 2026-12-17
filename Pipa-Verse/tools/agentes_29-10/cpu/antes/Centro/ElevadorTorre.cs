using System.Collections;
using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse.Centro
{
    /// <summary>
    /// Elevador das torres do Centro (09/10/2026, Eduardo: tirar as escadas de escalar das torres; "entrada igual às lojas mas
    /// para o jogador entrar no prédio e entrar em um elevador que levará até o topo" — cabine fechada, só térreo e topo).
    /// Modelo do elevador do Eduardo (Elevator_t3) nas duas paradas; as folhas correm por trás da parede com o tempo aprovado no
    /// Blender (abre 2,0 s, fecha 2,5 s, curso 0,68 m, aceleração e frenagem suaves = SmoothStep).
    /// Botoeira de fora: "E chamar o elevador". Dentro da cabine: "E subir para o topo" / "E descer para o térreo" → as portas
    /// fecham, a cabine "anda" com elas fechadas e o jogador passa para a cabine da outra parada na mesma posição relativa.
    /// A porta de vidro da entrada abre sozinha quando o jogador chega perto.
    /// </summary>
    public class ElevadorTorre : MonoBehaviour
    {
        public const float T_ABRE = 2.0f, T_FECHA = 2.5f, CURSO = 0.68f;
        const float T_VIAGEM = 2.2f, FECHA_SOZINHA = 5f;

        [System.Serializable]
        public class Parada
        {
            public string nome;
            public Transform portaEsq, portaDir;
            public Vector3 abreEsq, abreDir;          // direção (mundo) em que cada folha abre
            public Vector3 centro, frente, chamar;     // centro do piso da cabine, frente (para fora), botoeira
            [System.NonSerialized] public Vector3 fechadaEsq, fechadaDir;
            [System.NonSerialized] public float t;     // 0 = fechada, 1 = aberta (linear no tempo)
            [System.NonSerialized] public int alvo;    // 0 fechar, 1 abrir
            [System.NonSerialized] public float semNinguem;
            [System.NonSerialized] public Interativo botao, cabine;
        }

        [System.Serializable]
        public class FolhaVidro
        {
            public Transform folha; public Vector3 dobradica, fechada, aberta;
            [System.NonSerialized] public Vector3 pos0; [System.NonSerialized] public Quaternion rot0;
        }

        public string torre;
        public Parada terreo = new Parada(), topo = new Parada();
        public FolhaVidro[] vidro = new FolhaVidro[0];
        public Vector3 entrada;                       // ponto na calçada, em frente à porta de vidro

        Jogador jogador;
        bool viajando;
        float tVidro;

        void Start()
        {
            jogador = FindFirstObjectByType<Jogador>();
            foreach (var p in new[] { terreo, topo })
            {
                if (p.portaEsq) p.fechadaEsq = p.portaEsq.position;
                if (p.portaDir) p.fechadaDir = p.portaDir.position;
                var parada = p;
                p.botao = Interativos.Criar($"elevador_{torre}_{p.nome}_chamar", p.chamar, "chamar o elevador", 1.8f, () => Chamar(parada));   // distância medida nos pés
                p.botao.transform.SetParent(transform, true);
                p.cabine = Interativos.Criar($"elevador_{torre}_{p.nome}_cabine", p.centro,
                    p == terreo ? "subir para o topo" : "descer para o térreo", 1.1f, () => Viajar(parada));
                p.cabine.transform.SetParent(transform, true);
                p.cabine.ativo = false;
            }
            foreach (var v in vidro) if (v.folha) { v.pos0 = v.folha.position; v.rot0 = v.folha.rotation; }
        }

        void Chamar(Parada p)
        {
            if (viajando) return;
            p.alvo = 1; p.semNinguem = 0f;
        }

        void Viajar(Parada de)
        {
            if (viajando || Achar() == null) return;
            StartCoroutine(Viagem(de, de == terreo ? topo : terreo));
        }

        IEnumerator Viagem(Parada de, Parada para)
        {
            viajando = true;
            de.alvo = 0;
            while (de.t > 0f) yield return null;                       // portas fecham (2,5 s)
            var hud = FindFirstObjectByType<UI.HudUI>();
            hud?.Toast(para == topo ? "Subindo…" : "Descendo…", "neutro", T_VIAGEM);
            PipaVerse.Audio.SonsCidade.Elevador(de.centro, T_VIAGEM);
            yield return new WaitForSeconds(T_VIAGEM);
            // mesma posição e direção relativas na cabine da outra parada
            float giro = Vector3.SignedAngle(Plano(de.frente), Plano(para.frente), Vector3.up);
            var q = Quaternion.AngleAxis(giro, Vector3.up);
            var rel = jogador.Posicao - de.centro;
            jogador.Teleportar(para.centro + q * new Vector3(rel.x, 0f, rel.z) + Vector3.up * 0.02f);
            var fwd = q * jogador.transform.forward;
            jogador.facing = Tri.YawDe(Plano(fwd));
            jogador.transform.rotation = Tri.Rot(jogador.facing);
            yield return new WaitForSeconds(0.4f);
            para.alvo = 1; para.semNinguem = 0f;
            while (para.t < 1f) yield return null;                     // portas abrem (2,0 s)
            viajando = false;
        }

        static Vector3 Plano(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }

        void Update()
        {
            float dt = Time.deltaTime;
            if (jogador == null && Time.frameCount % 15 == 0) Achar();
            var pj = jogador ? jogador.Posicao : new Vector3(1e6f, 0, 0);
            foreach (var p in new[] { terreo, topo })
            {
                // tempo linear; a posição usa SmoothStep (mesma curva das tangentes planas do Blender)
                p.t = p.alvo == 1 ? Mathf.Min(1f, p.t + dt / T_ABRE) : Mathf.Max(0f, p.t - dt / T_FECHA);
                float s = Mathf.SmoothStep(0f, 1f, p.t) * CURSO;
                if (p.portaEsq) p.portaEsq.position = p.fechadaEsq + p.abreEsq * s;
                if (p.portaDir) p.portaDir.position = p.fechadaDir + p.abreDir * s;
                bool aberta = p.t >= 0.999f;
                if (p.cabine) p.cabine.ativo = aberta && !viajando && Plano3(pj - p.centro).magnitude < 1.0f && Mathf.Abs(pj.y - p.centro.y) < 1.5f;
                if (p.botao) p.botao.ativo = !viajando && p.alvo == 0;
                // fecha sozinha quando ninguém está perto
                if (p.alvo == 1 && !viajando)
                {
                    bool perto = Plano3(pj - p.centro).magnitude < 3.2f && Mathf.Abs(pj.y - p.centro.y) < 2.5f;
                    p.semNinguem = perto ? 0f : p.semNinguem + dt;
                    if (p.semNinguem > FECHA_SOZINHA) p.alvo = 0;
                }
            }
            // porta de vidro da entrada: abre com o jogador a menos de 3 m da porta
            if (vidro.Length > 0)
            {
                bool perto = Plano3(pj - entrada).magnitude < 4.0f && Mathf.Abs(pj.y - entrada.y) < 3f;
                tVidro = Mathf.Clamp01(tVidro + (perto ? dt : -dt) / 0.9f);
                float a = Mathf.SmoothStep(0f, 1f, tVidro);
                foreach (var v in vidro)
                {
                    if (!v.folha) continue;
                    var giro = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Plano(v.fechada), Plano(v.aberta)), a);
                    v.folha.SetPositionAndRotation(v.dobradica + giro * (v.pos0 - v.dobradica), giro * v.rot0);
                }
            }
        }

        /// <summary>O Jogador nasce depois da cena (tela inicial / criação): procura até achar.</summary>
        Jogador Achar()
        {
            if (jogador == null) jogador = FindFirstObjectByType<Jogador>();
            return jogador;
        }

        static Vector3 Plano3(Vector3 v) { v.y = 0f; return v; }
    }
}
