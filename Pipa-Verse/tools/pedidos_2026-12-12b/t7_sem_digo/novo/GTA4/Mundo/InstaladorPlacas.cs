using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Placas de trânsito na Reelo City (16/10/2026), sem gravar a cena: na ReeloCity lê Resources/GTA4/placas_transito.json
    /// (gerado por tools/sinalizacao/planejar_placas.py + o catálogo de modelos) e põe cada placa na calçada: altura pelo chão de
    /// verdade (raycast, sem Rigidbody — não pousa em carro), frente virada para o motorista (yaw do plano). Cada placa vira um
    /// <see cref="Quebravel"/> tipo Placa (o carro derruba, como no GTA IV) com uma caixa de colisão do tamanho da malha.
    /// Modelos: Resources/&lt;modelo&gt; (caminho no JSON). Sem modelo, a placa é pulada (aviso 1× por código).
    /// Desligar: InstaladorPlacas.Ativo = false.
    /// </summary>
    public static class InstaladorPlacas
    {
        /// <summary>Interruptor geral das placas automáticas.</summary>
        public static bool Ativo = true;
        /// <summary>Placas postas na última carga (para conferência em Play).</summary>
        public static int Postas { get; private set; }

        [System.Serializable] class PlacaJ { public string codigo, modelo; public float[] pos; public float yaw; }
        [System.Serializable] class ArquivoJ { public List<PlacaJ> placas; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            SceneManager.sceneLoaded -= AoCarregar;
            SceneManager.sceneLoaded += AoCarregar;
            Criar();
        }

        static void AoCarregar(Scene s, LoadSceneMode m) { if (!PipaVerse.Mundo.CenasSetores.EhSetor(s.name)) Criar(); }   // 06/11 (QQ): cena de setor (streaming) não reinstala

        static void Criar()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity" || GameObject.Find("PlacasTransito_GTA4") != null) return;
            var ta = Resources.Load<TextAsset>("GTA4/placas_transito");
            if (ta == null) return;
            var arq = JsonUtility.FromJson<ArquivoJ>(ta.text);
            if (arq?.placas == null) return;
            var raiz = new GameObject("PlacasTransito_GTA4").transform;
            var cache = new Dictionary<string, GameObject>(); var semModelo = new HashSet<string>();
            int mascara = Tri.MascaraCenario; Postas = 0;
            foreach (var p in arq.placas)
            {
                if (p.pos == null || p.pos.Length < 2 || string.IsNullOrEmpty(p.modelo)) continue;
                if (!cache.TryGetValue(p.modelo, out var pf)) { pf = Resources.Load<GameObject>(p.modelo); cache[p.modelo] = pf; }
                if (pf == null) { if (semModelo.Add(p.modelo)) Debug.LogWarning($"[GTA4/Placas] sem modelo Resources/{p.modelo} ({p.codigo}): pulada"); continue; }
                var topo = new Vector3(p.pos[0], 200f, p.pos[1]);
                float y = 0f;
                if (Physics.Raycast(topo, Vector3.down, out var hit, 400f, mascara, QueryTriggerInteraction.Ignore) && hit.collider.attachedRigidbody == null) y = hit.point.y;
                var go = Object.Instantiate(pf, new Vector3(p.pos[0], y, p.pos[1]), Quaternion.Euler(0f, p.yaw, 0f), raiz);
                go.name = p.codigo;
                foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
                var b = new Bounds(); bool tem = false;
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // T04 (26/11): placa não projeta sombra
                    if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds);
                }
                if (tem)
                {
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = go.transform.InverseTransformPoint(b.center);
                    var ext = go.transform.InverseTransformVector(b.size);
                    bc.size = new Vector3(Mathf.Abs(ext.x), Mathf.Abs(ext.y), Mathf.Abs(ext.z));
                }
                go.AddComponent<Quebravel>().Configurar(TipoQuebravel.Placa);
                Postas++;
            }
            Debug.Log($"[GTA4/Placas] {Postas} placas de trânsito postas (de {arq.placas.Count} no plano)");
        }
    }
}
