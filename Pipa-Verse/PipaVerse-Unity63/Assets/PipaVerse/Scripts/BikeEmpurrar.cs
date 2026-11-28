using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Empurrar a BMX pelo guidão com as duas mãos (16/10/2026, APROVADO no Blender: pegar_guidao_bmx / empurrar_bmx,
    /// bike_genies_empurrar_aprovado_2026-10-16.blend). Z perto de uma bike parada: o corpo se alinha ao lado ESQUERDO dela
    /// e toca o pegar o guidão; andando, as pernas são do andar normal, o tronco e os braços ficam na pose de empurrar e a bike
    /// vai ao lado (no lugar do Blender: 30 cm à direita, 35 cm atrás, inclinada 4° para ele), com as rodas girando pela
    /// distância andada (roda livre: os pedais ficam parados). Z de novo: solta (o pegar ao contrário) e a bike fica estacionada.
    /// </summary>
    public class BikeEmpurrar : MonoBehaviour
    {
        const string POSE_PEGAR = "pose_bmx_pegar_guidao", POSE_EMPURRAR = "pose_bmx_empurrar";
        const float ALCANCE = 1.6f, QUADROS_PEGAR = 15f;
        enum Estado { Nada, Pegando, Empurrando, Soltando }
        [System.Serializable] class Rel { public float[] pos; public float[] rot; }
        static Vector3 bikePos = new Vector3(0.3f, 0f, -0.353f); static Quaternion bikeRot = Quaternion.identity; static bool lido;

        Jogador j; CharacterController cc; Pedalar ped; Bicicleta bike;
        Estado estado; float tC, yawC, roda, theta0; Vector3 origemC, ultimaPos;

        public bool Empurrando => estado == Estado.Empurrando;
        public bool Ocupado => estado != Estado.Nada;

        void Awake()
        {
            j = GetComponent<Jogador>(); cc = GetComponent<CharacterController>(); ped = GetComponent<Pedalar>();
            if (!lido)
            {
                lido = true; var ta = Resources.Load<TextAsset>("bmx_empurrar_bike");
                if (ta != null) { var r = JsonUtility.FromJson<Rel>(ta.text); bikePos = new Vector3(r.pos[0], r.pos[1], r.pos[2]); bikeRot = new Quaternion(r.rot[0], r.rot[1], r.rot[2], r.rot[3]); }
            }
        }

        /// <summary>Distância até a bike parada mais perto que dá para empurrar (infinito se nenhuma).</summary>
        public float DistanciaEmpurrar() { if (Ocupado || (ped != null && ped.Ativo) || j == null || j.congelado || !j.grounded) return float.PositiveInfinity; MaisPerto(out float d); return d; }

        /// <summary>Z: pega o guidão da bike perto, ou solta a que está empurrando. Devolve true se usou a tecla.</summary>
        public bool AlternarEmpurrar()
        {
            if (estado == Estado.Empurrando) { yawC = j.facing; origemC = transform.position; j.congelado = true; j.PesoPernas = 1f; estado = Estado.Soltando; tC = 0f; return true; }
            if (Ocupado || (ped != null && ped.Ativo) || j == null || j.congelado || !j.grounded) return false;
            var b = MaisPerto(out _); if (b == null) return false;
            bike = b; bike.Montar(true); theta0 = b.Theta; roda = 0f;
            yawC = Tri.YawDe(Vector3.ProjectOnPlane(b.transform.forward, Vector3.up)); var rot = Tri.Rot(yawC);
            origemC = b.transform.position - rot * bikePos;                       // o corpo vai para o lado esquerdo da bike
            Mover(origemC); j.facing = yawC; transform.rotation = rot; ultimaPos = transform.position;
            j.congelado = true; j.PesoCena = 1f; j.PesoPernas = 1f; estado = Estado.Pegando; tC = 0f;
            return true;
        }

        Bicicleta MaisPerto(out float dist)
        {
            Bicicleta melhor = null; dist = float.PositiveInfinity;
            foreach (var b in Bicicleta.Todos)
            {
                if (b.Montada) continue;
                var d = b.transform.position - transform.position; float y = d.y; d.y = 0f;
                if (d.magnitude < ALCANCE && d.magnitude < dist && Mathf.Abs(y) < 1.2f) { dist = d.magnitude; melhor = b; }
            }
            return melhor;
        }

        void Mover(Vector3 p) { bool on = cc != null && cc.enabled; if (cc) cc.enabled = false; transform.position = p; if (cc) cc.enabled = on; }

        void Update()
        {
            if (estado == Estado.Nada || bike == null) return;
            // 03/11/2026 (Eduardo: "não dá para fazer nada enquanto sobe/desce"): o pegar/soltar aprovado (15 q) tocado em
            // AjustesBike.tempoPegarEmpurrar (0,25 s; era 0,5 s a 30 q/s) — o jogador fica congelado só esse tanto
            float dt = Mathf.Min(Time.deltaTime, 0.1f); tC += dt; float q = tC * QUADROS_PEGAR / Mathf.Max(0.05f, AjustesBike.Carregar().tempoPegarEmpurrar);
            switch (estado)
            {
                case Estado.Pegando:
                    j.PoseCena(POSE_PEGAR, Mathf.Min(q, QUADROS_PEGAR), origemC, Tri.Rot(yawC));
                    if (q >= QUADROS_PEGAR) { estado = Estado.Empurrando; j.congelado = false; ultimaPos = transform.position; }
                    break;
                case Estado.Empurrando:
                {
                    j.PesoPernas = 0f;                                                 // pernas e quadril seguem o andar
                    var rot = Tri.Rot(j.facing);
                    j.PoseCena(POSE_EMPURRAR, 0f, transform.position, rot);
                    var desl = transform.position - ultimaPos; desl.y = 0f; ultimaPos = transform.position;
                    roda += Vector3.Dot(desl, rot * Vector3.forward) / Bicicleta.RAIO_RODA;   // rodas pela distância andada
                    var p = bike.NoChao(transform.position + rot * bikePos, rot, out var rc);
                    bike.transform.SetPositionAndRotation(p, rc * bikeRot);
                    bike.Girar(theta0, roda);                                          // roda livre: pedais parados
                    break;
                }
                case Estado.Soltando:
                    j.PoseCena(POSE_PEGAR, Mathf.Max(0f, QUADROS_PEGAR - q), origemC, Tri.Rot(yawC));
                    if (q >= QUADROS_PEGAR) Terminar();
                    break;
            }
        }

        void Terminar()
        {
            bike.Estacionar(bike.transform.position, Tri.YawDe(Vector3.ProjectOnPlane(bike.transform.forward, Vector3.up)));
            bike.Montar(false); bike = null;
            j.FimPoseCena(); j.PesoCena = 1f; j.PesoPernas = 1f; j.congelado = false; estado = Estado.Nada;
        }

        /// <summary>Teleporte/troca de cena empurrando: solta na hora.</summary>
        public void SoltarNaHora()
        {
            if (estado == Estado.Nada) return;
            if (bike != null) Terminar(); else { j.FimPoseCena(); j.PesoCena = 1f; j.PesoPernas = 1f; j.congelado = false; estado = Estado.Nada; }
        }
    }
}
