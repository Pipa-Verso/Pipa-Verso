using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// VEI-22: pontos de câmera por veículo (vehOff.csv: 20 por veículo). Filhos vazios com os nomes do IV:
    /// BONNET_FWD (capô, FOV 72° carro / 45° moto), BONNET_BWD, BONNET_L/R, BUMPER, CINEY_WHEEL, CINEY_WHEEL_2, CINEY_UNDER,
    /// CINEY_FAR_1..4 (FOV 55–74,3°), CINEY_MISC_1/2, JACKED, BUSTED, CARPHONE, AIM_FR, BOOT_OPEN.
    /// Se o prefab não tiver os filhos, cria os principais pelo BoxCollider (ônibus do IV: capô em z = 5,76·escala, y = 0,68).
    /// </summary>
    public class PontosCamera : MonoBehaviour
    {
        [System.Serializable] public struct Ponto { public string nome; public Transform t; public float fov; }

        public static readonly string[] Nomes = { "BONNET_FWD", "BONNET_BWD", "BONNET_L", "BONNET_R", "BUMPER", "CINEY_WHEEL", "CINEY_WHEEL_2",
            "CINEY_UNDER", "CINEY_FAR_1", "CINEY_FAR_2", "CINEY_FAR_3", "CINEY_FAR_4", "CINEY_MISC_1", "CINEY_MISC_2", "JACKED", "BUSTED", "CARPHONE", "AIM_FR", "BOOT_OPEN" };
        public const float FovCapoCarro = 72f, FovCapoMoto = 45f, FovCinemaMin = 55f, FovCinemaMax = 74.3f;

        public bool moto;
        public List<Ponto> pontos = new List<Ponto>();

        void Awake()
        {
            foreach (var n in Nomes) { var t = transform.Find(n); if (t != null) pontos.Add(new Ponto { nome = n, t = t, fov = Fov(n) }); }
            if (pontos.Count == 0) CriarPadrao();
        }

        float Fov(string n) => n.StartsWith("BONNET") ? (moto ? FovCapoMoto : FovCapoCarro) : n.StartsWith("CINEY_FAR") ? Mathf.Lerp(FovCinemaMin, FovCinemaMax, (n[n.Length - 1] - '1') / 3f) : 60f;

        void CriarPadrao()
        {
            var bc = GetComponent<BoxCollider>();
            Vector3 c = bc != null ? bc.center : Vector3.up * 0.8f, h = bc != null ? bc.size * 0.5f : new Vector3(0.9f, 0.75f, 2.1f);
            void P(string n, Vector3 pos, Vector3 olhar)
            {
                var t = new GameObject(n).transform; t.SetParent(transform, false); t.localPosition = pos;
                t.localRotation = Quaternion.LookRotation(olhar - pos, Vector3.up);
                pontos.Add(new Ponto { nome = n, t = t, fov = Fov(n) });
            }
            float topo = c.y + h.y;
            P("BONNET_FWD", new Vector3(0f, topo - 0.15f, c.z + h.z * 0.25f), new Vector3(0f, topo - 0.3f, c.z + h.z + 20f));
            P("BUMPER", new Vector3(0f, c.y - h.y * 0.4f, c.z + h.z + 0.05f), new Vector3(0f, c.y - h.y * 0.4f, c.z + h.z + 20f));
            P("CINEY_WHEEL", new Vector3(-h.x - 0.1f, c.y - h.y * 0.6f, c.z - h.z * 0.6f), new Vector3(-h.x, c.y - h.y * 0.5f, c.z + h.z + 5f));
            P("CINEY_WHEEL_2", new Vector3(h.x + 0.1f, c.y - h.y * 0.6f, c.z + h.z * 0.6f), new Vector3(h.x, c.y - h.y * 0.5f, c.z - h.z - 5f));
            P("CINEY_FAR_1", new Vector3(-h.x - 4f, topo + 0.5f, c.z + h.z + 4f), c);
            P("CINEY_FAR_2", new Vector3(h.x + 5f, topo + 1.5f, c.z - h.z - 3f), c);
            P("CINEY_FAR_3", new Vector3(0f, topo + 3f, c.z - h.z - 7f), c);
            P("CINEY_FAR_4", new Vector3(h.x + 3f, c.y, c.z + h.z + 6f), c);
            P("CARPHONE", new Vector3(h.x * 0.5f, topo - 0.35f, c.z + h.z * 0.35f), new Vector3(-h.x * 0.4f, topo - 0.5f, c.z));
        }

        public bool Obter(string nome, out Ponto p)
        {
            foreach (var q in pontos) if (q.nome == nome && q.t != null) { p = q; return true; }
            p = default; return false;
        }
    }

    /// <summary>
    /// VEI-22: modos de câmera de veículo — "capô" (BONNET_FWD, 72°) e "cinema" (alterna entre os CINEY_* a cada 4–6 s) quando
    /// o jogador é passageiro do ônibus/Chevette. Liga/desliga por código (Ativar/Desativar). Roda depois da CameraRig
    /// (ordem alta) e devolve o FOV ao desligar; não altera a CameraRig.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class CameraVeiculoGTA : MonoBehaviour
    {
        public enum Modo { Desligado, Capo, Cinema }
        public Modo modo;
        public PontosCamera veiculo;
        public Vector2 trocaCinema = new Vector2(4f, 6f);

        Camera cam; float fovOriginal; float proxTroca; int indice; bool salvo;
        readonly List<PontosCamera.Ponto> cinema = new List<PontosCamera.Ponto>();

        public void Ativar(PontosCamera v, Modo m) { veiculo = v; modo = m; cinema.Clear(); proxTroca = 0f; }
        public void Desativar() { modo = Modo.Desligado; if (cam != null && salvo) cam.fieldOfView = fovOriginal; salvo = false; }

        void LateUpdate()
        {
            if (modo == Modo.Desligado || veiculo == null) return;
            if (cam == null) cam = Camera.main; if (cam == null) return;
            if (!salvo) { fovOriginal = cam.fieldOfView; salvo = true; }
            PontosCamera.Ponto p;
            if (modo == Modo.Capo) { if (!veiculo.Obter("BONNET_FWD", out p)) return; }
            else
            {
                if (cinema.Count == 0) foreach (var q in veiculo.pontos) if (q.nome.StartsWith("CINEY") && q.t != null) cinema.Add(q);
                if (cinema.Count == 0) return;
                if (Time.time >= proxTroca) { indice = (indice + 1) % cinema.Count; proxTroca = Time.time + Random.Range(trocaCinema.x, trocaCinema.y); }
                p = cinema[indice];
                if (p.nome.StartsWith("CINEY_FAR")) { cam.transform.SetPositionAndRotation(p.t.position, Quaternion.LookRotation(veiculo.transform.position + Vector3.up - p.t.position, Vector3.up)); cam.fieldOfView = p.fov; return; }
            }
            cam.transform.SetPositionAndRotation(p.t.position, p.t.rotation);
            cam.fieldOfView = p.fov;
        }
    }
}
