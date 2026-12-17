# -*- coding: utf-8 -*-
# T04/T13/T14 (26/11/2026) — lista de trocas do aplicar.py. (arquivo relativo à raiz do projeto Unity, texto antigo, texto novo).
# Cada texto antigo tem de aparecer EXATAMENTE 1 vez no arquivo (na ordem da lista, depois das trocas anteriores do mesmo arquivo).
S = "Assets/PipaVerse/Scripts/"
TROCAS = []
APAGAR = []
NOVOS = {}   # arquivo do projeto -> arquivo em novos/ (o .meta vai junto: novos/<arquivo>.meta)


def T(rel, velho, novo): TROCAS.append((rel, velho, novo))


# =================================================================== T13 + T04 — GerenteFarois (LuzesVeiculo.cs)
# T13: sai o pool de Light spot "Farol_GTA4" (clarão no chão); a peça emissiva do farol (LuzesVeiculo) fica.
# T04: carro não projeta sombra nenhuma (era On a < 80 m da câmera).
LV = S + "GTA4/Veiculos/LuzesVeiculo.cs"
T(LV, """    /// <summary>
    /// VEI-24: só os carros mais perto da câmera ganham Light real nos faróis (spot interno 20° / externo 50°, alcance 20 m,
    /// cor 1/1/0,8, intensidade 3 do GTA × escala, inclinado −0,20 ≈ 11,3° para baixo). Os outros ficam só no emissivo.
    /// MUN-10: LOD de luz/sombra a 20 m (alto) e 80 m (baixo): além de 80 m o carro não projeta sombra.
    /// </summary>
    public class GerenteFarois : MonoBehaviour
    {
        public static int MaxSpots = 6;                 // VEI-24: "só 1 Light real nos carros perto" — pool pequeno
        public static float Alcance = 20f, ConeInterno = 20f, ConeExterno = 50f, IntensidadeGTA = 3f, EscalaIntensidade = 4f;
        public static float InclinacaoGTA = -0.20f;     // ≈ 11,3°
        public static float DistanciaSpot = 30f;        // VEI-24
        public static float LodAlto = 20f, LodBaixo = 80f;   // MUN-10

        static readonly List<LuzesVeiculo> todos = new List<LuzesVeiculo>();
        static GerenteFarois inst;
        readonly List<Light> pool = new List<Light>();
        readonly List<LuzesVeiculo> escolhidos = new List<LuzesVeiculo>();
        readonly Dictionary<LuzesVeiculo, Renderer[]> rends = new Dictionary<LuzesVeiculo, Renderer[]>();
        float prox;
""", """    /// <summary>
    /// 26/11/2026 (T13, Eduardo: "Tira só o clarão no chão e a fumaça."): os faróis ficam SÓ no emissivo do LuzesVeiculo —
    /// saiu o pool de Light spot "Farol_GTA4" (VEI-24) que fazia o clarão no chão.
    /// 26/11/2026 (T04, Eduardo: "Tira todas as sombras do jogo e deixe apenas sombra dos prédios e casas"): carro não projeta
    /// sombra (era On a menos de 80 m da câmera, MUN-10). Este gerente só garante Off nos Renderers de cada carro registrado.
    /// </summary>
    public class GerenteFarois : MonoBehaviour
    {
        static readonly List<LuzesVeiculo> todos = new List<LuzesVeiculo>();
        static GerenteFarois inst;
        readonly Dictionary<LuzesVeiculo, Renderer[]> rends = new Dictionary<LuzesVeiculo, Renderer[]>();
        float prox;
""")
T(LV, """        void LateUpdate()
        {
            if (Time.time < prox) { Seguir(); return; }
            prox = Time.time + 0.25f;
            var cam = Camera.main; if (cam == null) return;
            var o = cam.transform.position;
            escolhidos.Clear();
            foreach (var l in todos)
            {
                if (l == null) continue;
                float d = (l.transform.position - o).magnitude;
                Sombra(l, d < LodBaixo);
                if (!l.FarolAceso || d > DistanciaSpot) continue;
                escolhidos.Add(l);
            }
            escolhidos.Sort((a, b) => (a.transform.position - o).sqrMagnitude.CompareTo((b.transform.position - o).sqrMagnitude));
            if (escolhidos.Count > MaxSpots) escolhidos.RemoveRange(MaxSpots, escolhidos.Count - MaxSpots);
            while (pool.Count < escolhidos.Count) pool.Add(NovoSpot());
            Seguir();
        }

        void Seguir()
        {
            for (int i = 0; i < pool.Count; i++)
            {
                bool usa = i < escolhidos.Count && escolhidos[i] != null;
                pool[i].enabled = usa;
                if (!usa) continue;
                var t = escolhidos[i].transform;
                pool[i].transform.SetPositionAndRotation(t.TransformPoint(escolhidos[i].PontoFarol),
                    t.rotation * Quaternion.Euler(-Mathf.Atan(InclinacaoGTA) * Mathf.Rad2Deg, 0f, 0f));
            }
        }

        Light NovoSpot()
        {
            var go = new GameObject("Farol_GTA4"); go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot; l.range = Alcance; l.spotAngle = ConeExterno; l.innerSpotAngle = ConeInterno;
            l.color = new Color(1f, 1f, 0.8f); l.intensity = IntensidadeGTA * EscalaIntensidade; l.shadows = LightShadows.None;
            return l;
        }

        void Sombra(LuzesVeiculo l, bool liga)
        {
            if (!rends.TryGetValue(l, out var rs)) { rs = l.GetComponentsInChildren<Renderer>(true); rends[l] = rs; }
            var modo = liga ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var r in rs) if (r != null && r.shadowCastingMode != modo && !r.name.StartsWith("Luz_")) r.shadowCastingMode = modo;
        }
""", """        void LateUpdate()
        {
            if (Time.time < prox) return;
            prox = Time.time + 0.25f;
            foreach (var l in todos) if (l != null) SemSombra(l);
        }

        void SemSombra(LuzesVeiculo l)
        {
            if (!rends.TryGetValue(l, out var rs)) { rs = l.GetComponentsInChildren<Renderer>(true); rends[l] = rs; }
            foreach (var r in rs) if (r != null && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
""")


# T04 (sombras): lista em trocas_t04.py
import io as _io, os as _os
exec(compile(_io.open(_os.path.join(_os.path.dirname(_os.path.abspath(__file__)), "trocas_t04.py"), encoding="utf-8").read(), "trocas_t04.py", "exec"))
