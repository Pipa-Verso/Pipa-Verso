using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // CAM-04 — Objetos e materiais que a câmera atravessa. Origem: GTA IV object.dat (coluna "Camera to avoid this object 0/1")
    // e materials.dat (flag SEE_THRU: GLASS_MEDIUM/GLASS_WEAK; veg_palm* com evitar = 0; postes, lixeiras e placas = 1).
    // Em vez de uma camada nova (mexeria em ProjectSettings/TagManager), mantém um conjunto de colliders "atravessáveis"
    // e oferece um SphereCast que pula esses colliders. O CameraRig troca Physics.SphereCast por ColisaoCamera.SphereCast.
    public static class ColisaoCamera
    {
        static readonly HashSet<int> atravessaveis = new HashSet<int>();
        static readonly RaycastHit[] buffer = new RaycastHit[32];

        public static void Registrar(Collider c) { if (c != null) atravessaveis.Add(c.GetInstanceID()); }
        public static void Remover(Collider c) { if (c != null) atravessaveis.Remove(c.GetInstanceID()); }
        public static bool Atravessa(Collider c) => c != null && atravessaveis.Contains(c.GetInstanceID());
        public static int Quantos => atravessaveis.Count;

        /// <summary>Igual a Physics.SphereCast, mas ignora os colliders marcados como atravessáveis pela câmera.</summary>
        public static bool SphereCast(Vector3 origem, float raio, Vector3 direcao, out RaycastHit hit, float distancia, int mascara, QueryTriggerInteraction gatilhos = QueryTriggerInteraction.Ignore)
        {
            hit = default;
            if (atravessaveis.Count == 0) return Physics.SphereCast(origem, raio, direcao, out hit, distancia, mascara, gatilhos);
            int n = Physics.SphereCastNonAlloc(origem, raio, direcao, buffer, distancia, mascara, gatilhos);
            float melhor = float.MaxValue; bool achou = false;
            for (int i = 0; i < n; i++)
            {
                var h = buffer[i];
                if (Atravessa(h.collider)) continue;
                // SphereCastNonAlloc devolve distância 0 para colliders que já começam sobrepostos (igual ao SphereCast, que os ignora)
                if (h.distance <= 0f && h.point == Vector3.zero) continue;
                if (h.distance < melhor) { melhor = h.distance; hit = h; achou = true; }
            }
            return achou;
        }
    }

    /// <summary>CAM-04 — Marca os colliders deste objeto (e filhos) como atravessáveis pela câmera.</summary>
    public class CameraAtravessa : MonoBehaviour
    {
        public bool incluirFilhos = true;
        Collider[] cols;
        void OnEnable()
        {
            cols = incluirFilhos ? GetComponentsInChildren<Collider>(true) : GetComponents<Collider>();
            foreach (var c in cols) ColisaoCamera.Registrar(c);
        }
        void OnDisable() { if (cols != null) foreach (var c in cols) ColisaoCamera.Remover(c); }
    }

    /// <summary>
    /// CAM-04 — Varre a cena uma vez e marca como atravessáveis: grades, varais, fios, folhagem/árvores, toldos finos e vidro
    /// (pelo nome do objeto, do material físico ou do material visual) e qualquer collider fino (menor lado &lt; espessuraMax).
    /// Paredes, lajes, postes, lixeiras e placas continuam bloqueando (no GTA: evitar = 1).
    /// </summary>
    public class MarcadorCameraAtravessa : MonoBehaviour
    {
        [Tooltip("Partes do nome (minúsculas) que a câmera atravessa.")]
        public string[] nomes = (string[])PadraoNomes.Clone();
        /// <summary>06/11/2026 (agente SS): os valores de fábrica de <see cref="nomes"/>/<see cref="nuncaAtravessa"/>, para o pipeline das cenas de setor decidir igual (<see cref="DevePadrao"/>).</summary>
        public static readonly string[] PadraoNomes = { "grade", "varal", "fio", "cabo_", "folha", "arvore", "árvore", "tree", "palm", "galho", "arbusto", "planta", "toldo", "lona", "vidro", "glass", "cerca_tela", "alambrado", "antena", "bandeirinha", "pipa_linha" };
        public static readonly string[] PadraoNunca = { "parede", "laje", "muro", "poste", "lixeira", "placa", "predio", "prédio", "casa", "chao", "chão", "escada", "portao", "portão" };
        [Tooltip("Partes do nome que NUNCA atravessam (prioridade sobre a lista acima).")]
        public string[] nuncaAtravessa = (string[])PadraoNunca.Clone();   // portão de enrolar (lâminas finas) bloqueia (16/10/2026)
        [Tooltip("Collider com o menor lado abaixo disto (m) é fino (fio, grade, varal) e é atravessado. 0 desliga.")]
        public float espessuraMax = 0.06f;
        [Tooltip("Além de fino, a 2ª menor medida tem de ser abaixo disto (m): só peças lineares (fio, cabo, barra, varal). Parede de 1 face nunca entra.")]
        public float larguraMaxLinear = 0.3f;

        // 05/11/2026 (agente FF, ativação travada): a varredura de todos os colliders saía no quadro da ativação da cidade (151 ms no
        // editor); agora pela FilaCarga, nos quadros seguintes (a câmera só se move com o controle, depois da tela de carregamento)
        // 06/11/2026 (agente JJ): eram 102 ms num quadro só (build 05/11g); agora o mesmo retrato dos colliders, em fatias de ~10 ms
        void Start()
        {
            if (PipaVerse.FilaCarga.EntradaComoAntes) PipaVerse.FilaCarga.Pedir(this, "CAM-04.Marcar", () => { var e = Marcar(); while (e.MoveNext()) { } });
            else PipaVerse.FilaCarga.Pedir(this, "CAM-04.Marcar", Marcar());
        }

        System.Collections.IEnumerator Marcar()
        {
            int n = 0;
            var todos = FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            float tf = Time.realtimeSinceStartup;
            for (int i = 0; i < todos.Length; i++)
            {
                if (Time.realtimeSinceStartup - tf > 0.010f) { yield return null; tf = Time.realtimeSinceStartup; }
                var c = todos[i];
                if (c == null || c.isTrigger) continue;
                if (Deve(c)) { ColisaoCamera.Registrar(c); n++; }
            }
            Debug.Log($"[CAM-04] {n} colliders atravessáveis pela câmera.");
        }

        bool Deve(Collider c)
        {
            // 06/11/2026 (agente SS): colisor separado do visual (o visual foi para uma cena de setor): vale a decisão que o pipeline
            // tirou com o objeto original (nome do pai e material do Renderer de antes)
            var marca = PipaVerse.Mundo.ColisorSetor.De(c);
            if (marca != null && marca.camera >= 0) return marca.camera == 1;
            return Deve(c, nomes, nuncaAtravessa, espessuraMax, larguraMaxLinear);
        }

        /// <summary>A regra de <see cref="Deve(Collider)"/> com os valores de fábrica (pipeline das cenas de setor, ColisorSetor.Preencher).</summary>
        public static bool DevePadrao(Collider c) => Deve(c, PadraoNomes, PadraoNunca, 0.06f, 0.3f);

        static bool Deve(Collider c, string[] nomes, string[] nuncaAtravessa, float espessuraMax, float larguraMaxLinear)
        {
            string nome = Caminho(c.transform);
            foreach (var s in nuncaAtravessa) if (nome.Contains(s)) return false;
            foreach (var s in nomes) if (nome.Contains(s)) return true;
            if (c.sharedMaterial != null) { var m = c.sharedMaterial.name.ToLowerInvariant(); if (m.Contains("vidro") || m.Contains("glass")) return true; }
            var r = c.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null) { var m = r.sharedMaterial.name.ToLowerInvariant(); if (m.Contains("vidro") || m.Contains("glass") || m.Contains("folha") || m.Contains("leaf")) return true; }
            if (espessuraMax > 0f)
            {
                var s = c.bounds.size;
                float a = s.x, b = s.y, d = s.z, t;
                if (a > b) { t = a; a = b; b = t; } if (b > d) { t = b; b = d; d = t; } if (a > b) { t = a; a = b; b = t; }   // a ≤ b ≤ d
                if (a < espessuraMax && b < larguraMaxLinear && !(c is TerrainCollider)) return true;
            }
            return false;
        }

        static string Caminho(Transform t)
        {
            // nome do objeto + do pai (as peças importadas costumam ter nome genérico e o grupo é que diz o que é)
            string n = t.name;
            if (t.parent != null) n += "/" + t.parent.name;
            return n.ToLowerInvariant();
        }
    }
}
