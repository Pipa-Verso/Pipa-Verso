using UnityEngine;

namespace PipaVerse.Historia
{
    /// <summary>Folhas secas rolando e voando baixo pela Pracinha, na direção e na força do vento; voltam ao início quando saem da área.</summary>
    public class FolhasNoVento : MonoBehaviour
    {
        public Vector3 tamanhoArea = new Vector3(26f, 0f, 20f);
        Transform[] folhas;
        Vector3[] fase;
        Vento vento;

        void Start()
        {
            vento = FindFirstObjectByType<Jogo>()?.VentoAtual;
            var modelos = GetComponentsInChildren<MeshRenderer>();
            var lista = new System.Collections.Generic.List<Transform>();
            var r = new System.Random(7);
            // 18 folhas: as 6 do modelo e cópias delas, espalhadas pela área
            for (int i = 0; i < 18; i++)
            {
                var m = modelos[i % modelos.Length].transform;
                var t = i < modelos.Length ? m : Instantiate(m.gameObject, transform).transform;
                t.localPosition = new Vector3((float)(r.NextDouble() - 0.5) * tamanhoArea.x, 0.02f, (float)(r.NextDouble() - 0.5) * tamanhoArea.z);
                t.localRotation = Quaternion.Euler(0, (float)r.NextDouble() * 360f, 0);
                lista.Add(t);
            }
            folhas = lista.ToArray();
            fase = new Vector3[folhas.Length];
            for (int i = 0; i < fase.Length; i++) fase[i] = new Vector3((float)r.NextDouble() * 10f, (float)r.NextDouble() * 10f, 0.4f + (float)r.NextDouble() * 0.8f);
        }

        void Update()
        {
            if (folhas == null) return;
            float dir = vento != null ? vento.direcao : 0f, vel = vento != null ? vento.velocidade : 4f;
            var para = Quaternion.Euler(0, dir, 0) * Vector3.back;          // 0° = sopra para −Z
            float t = Time.time;
            for (int i = 0; i < folhas.Length; i++)
            {
                var f = folhas[i]; var ph = fase[i];
                float rajada = 0.5f + 0.5f * Mathf.PerlinNoise(t * 0.3f + ph.x, ph.y);
                var p = transform.InverseTransformPoint(f.position) + transform.InverseTransformDirection(para) * vel * 0.12f * ph.z * rajada * Time.deltaTime;
                p.y = 0.02f + Mathf.Max(0f, Mathf.Sin(t * 1.7f * ph.z + ph.x)) * 0.35f * rajada;   // pulinhos com a rajada
                if (Mathf.Abs(p.x) > tamanhoArea.x / 2 || Mathf.Abs(p.z) > tamanhoArea.z / 2) p = new Vector3(-p.x * 0.95f, 0.02f, -p.z * 0.95f);
                f.localPosition = p;
                f.Rotate(Vector3.up, 90f * rajada * Time.deltaTime * ph.z, Space.World);
                f.Rotate(Vector3.right, 140f * rajada * Time.deltaTime * (p.y > 0.05f ? 1f : 0f), Space.Self);
            }
        }
    }
}
