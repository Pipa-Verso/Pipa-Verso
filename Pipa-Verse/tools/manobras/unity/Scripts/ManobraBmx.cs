using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Manobras da BMX aprovadas no Blender (18/10/2026, bike_genies.blend, ações bmx_&lt;id&gt;_APROVADA: lotes 1, 2 e 3 = 22
    /// manobras). Cada manobra tem dois arquivos em Resources/BMX: bmx_&lt;id&gt;.json (corpo, mesmo formato e referencial das
    /// pose_*.json: origem = chão sob o pedivela da bike no repouso, x direita, y cima, z frente) e bmx_&lt;id&gt;_bike.json
    /// (a bike no MESMO referencial por quadro: posição, rotação, pedivela, rodas e as peças que giram, como o guidão no
    /// barspin). O <see cref="Pedalar"/> toca o clipe com a bike e o corpo juntos, sem física nova.
    /// </summary>
    public static class ManobraBmx
    {
        [System.Serializable] class Dados
        {
            public int quadros, fps, decola = -1, pousa = -1; public bool laco, rampa, pegs;
            public float[] pos, rot, theta, roda, roda_frente; public float avanco_m, giro_final_graus; public DadosPeca[] pecas;
        }
        [System.Serializable] class DadosPeca { public string nome; public float[] pos, rot; }

        /// <summary>Uma manobra carregada.</summary>
        public class Clipe
        {
            public string id, pose; public int quadros; public float fps = 30f; public bool laco, rampa, pegs;
            public int decola, pousa; public float avanco, giroFinal;
            internal Vector3[] pos; internal Quaternion[] rot; internal float[] theta, roda, rodaFrente;
            internal string[] nomesPecas; internal Vector3[][] posPecas; internal Quaternion[][] rotPecas;

            /// <summary>Quadro válido: no laço dá a volta, senão fica entre o primeiro e o último.</summary>
            public float Q(float q) => laco ? Mathf.Repeat(q, quadros - 1) : Mathf.Clamp(q, 0f, quadros - 1);
            void Par(float q, out int a, out int b, out float w) { q = Q(q); a = Mathf.FloorToInt(q); b = Mathf.Min(a + 1, quadros - 1); w = q - a; }

            /// <summary>Origem da bike no referencial da cena da animação.</summary>
            public Vector3 Pos(float q) { Par(q, out int a, out int b, out float w); return Vector3.Lerp(pos[a], pos[b], w); }
            /// <summary>Rotação da bike no referencial da cena da animação.</summary>
            public Quaternion Rot(float q) { Par(q, out int a, out int b, out float w); return Quaternion.Slerp(rot[a], rot[b], w); }
            /// <summary>Pedivela (rad, convenção do <see cref="Bicicleta"/>).</summary>
            public float Theta(float q) => Ang(theta, q);
            /// <summary>Rodas (rad).</summary>
            public float Roda(float q) => Ang(roda, q);
            /// <summary>Quanto a referência da cena já andou para a frente no quadro q (m).</summary>
            public float Avanco(float q) => quadros > 1 ? avanco * Q(q) / (quadros - 1) : 0f;

            float Ang(float[] v, float q)
            {
                if (v == null || v.Length == 0) return 0f;
                Par(q, out int a, out int b, out float w);
                a = Mathf.Min(a, v.Length - 1); b = Mathf.Min(b, v.Length - 1);
                return Mathf.Lerp(v[a], v[b], w);
            }

            /// <summary>Põe as peças que giram (guidão, garfo, roda da frente…) no quadro q, depois do <see cref="Bicicleta.Girar(float, float)"/>.</summary>
            public void Pecas(float q, Bicicleta b)
            {
                Par(q, out int a, out int c, out float w);
                if (rodaFrente != null && rodaFrente.Length > 0) b.GirarRodaFrente(Ang(rodaFrente, q));
                for (int i = 0; i < nomesPecas.Length; i++)
                    b.PorPeca(nomesPecas[i], Vector3.Lerp(posPecas[i][a], posPecas[i][c], w), Quaternion.Slerp(rotPecas[i][a], rotPecas[i][c], w));
            }
        }

        static readonly Dictionary<string, Clipe> cache = new Dictionary<string, Clipe>();

        /// <summary>Nome do clipe da manobra do catálogo (o Empinar é o empinar andando, pedalando).</summary>
        public static string IdClipe(string idCatalogo) => idCatalogo == "wheelie" ? "wheelie_andando" : idCatalogo;

        /// <summary>A manobra pelo id do clipe (null se o arquivo do corpo ou da bike não existe).</summary>
        public static Clipe De(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (cache.TryGetValue(id, out var c)) return c;
            c = Carregar(id); cache[id] = c;
            return c;
        }

        static Clipe Carregar(string id)
        {
            string pose = "BMX/bmx_" + id;
            if (PoseCalculadaGenies.Quadros(pose) < 2) return null;
            var ta = Resources.Load<TextAsset>(pose + "_bike");
            if (ta == null) return null;
            var d = JsonUtility.FromJson<Dados>(ta.text);
            if (d == null || d.quadros < 2 || d.pos == null || d.rot == null || d.pos.Length < d.quadros * 3 || d.rot.Length < d.quadros * 4) return null;
            var c = new Clipe
            {
                id = id, pose = pose, quadros = d.quadros, fps = d.fps > 0 ? d.fps : 30f, laco = d.laco, rampa = d.rampa, pegs = d.pegs,
                decola = d.decola, pousa = d.pousa, avanco = d.avanco_m, giroFinal = d.giro_final_graus,
                pos = V3(d.pos, d.quadros), rot = Qt(d.rot, d.quadros), theta = d.theta, roda = d.roda, rodaFrente = d.roda_frente,
            };
            var ps = d.pecas ?? new DadosPeca[0];
            var nomes = new List<string>(); var pp = new List<Vector3[]>(); var pr = new List<Quaternion[]>();
            foreach (var p in ps)
            {
                if (p == null || string.IsNullOrEmpty(p.nome) || p.pos == null || p.rot == null || p.pos.Length < d.quadros * 3 || p.rot.Length < d.quadros * 4) continue;
                nomes.Add(p.nome); pp.Add(V3(p.pos, d.quadros)); pr.Add(Qt(p.rot, d.quadros));
            }
            c.nomesPecas = nomes.ToArray(); c.posPecas = pp.ToArray(); c.rotPecas = pr.ToArray();
            return c;
        }

        static Vector3[] V3(float[] f, int n) { var r = new Vector3[n]; for (int i = 0; i < n; i++) r[i] = new Vector3(f[3 * i], f[3 * i + 1], f[3 * i + 2]); return r; }
        static Quaternion[] Qt(float[] f, int n)
        {
            var r = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                var q = Quaternion.Normalize(new Quaternion(f[4 * i], f[4 * i + 1], f[4 * i + 2], f[4 * i + 3]));
                if (i > 0 && Quaternion.Dot(q, r[i - 1]) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);   // mesmo hemisfério: Slerp sem volta longa
                r[i] = q;
            }
            return r;
        }
    }
}
