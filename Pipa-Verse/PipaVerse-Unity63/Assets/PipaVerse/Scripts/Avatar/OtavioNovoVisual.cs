using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PipaVerse.AvatarProprio;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// 11/12/2026 (Eduardo: "exporte esse avatar e leve ao unity ... troque o npc que ta como otavio hoje por esse ai"): o Otávio das
    /// missões da Roda da Vila passa a aparecer com o modelo feito no Blender (Resources/OtavioNPC01/Otavio_NPC01, montado por
    /// tools/ue/rs/otavio_montar.cs). As malhas já estão no espaço do corpo do catálogo, com as bindposes do corpo masculino e a
    /// correção da forma "menino"; aqui elas só são presas, pelo nome, aos MESMOS ossos do NPC montado pelo MontadorAvatar
    /// (o "motor"). Assim tudo que já anima e procura o Otávio (Personagem, PersonagemMovel, Carretel, EmpinarComoJogador, pipa,
    /// estampa) continua igual; só as malhas antigas do motor ficam escondidas. Cabelo e brinco vão rígidos no osso da cabeça.
    /// </summary>
    public class OtavioNovoVisual : MonoBehaviour
    {
        public const string Caminho = "OtavioNPC01/Otavio_NPC01";

        /// <summary>Raiz das malhas novas (filha do NPC).</summary>
        public Transform Visual { get; private set; }
        readonly List<Renderer> novos = new List<Renderer>();
        readonly List<Renderer> antigos = new List<Renderer>();
        GameObject prefab;

        IEnumerator Start()
        {
            var rq = Resources.LoadAsync<GameObject>(Caminho);
            // o MontadorAvatar já montou o corpo; espera um quadro para o Personagem preparar o Animator
            yield return null;
            while (!rq.isDone) yield return null;
            prefab = rq.asset as GameObject;
            FilaCarga.Pedir(this, "OtavioNovoVisual.Montar", Montar);
        }

        void Montar()
        {
            var pf = prefab != null ? prefab : Resources.Load<GameObject>(Caminho);
            if (pf == null) { Debug.LogWarning("OtavioNovoVisual: prefab ausente (Resources/" + Caminho + ")"); return; }
            var montado = GetComponent<AvatarMontado>();
            if (montado != null && FormaCorpo.De(montado) != FormaCorpo.Tipo.Menino)
                Debug.LogWarning("OtavioNovoVisual: o NPC não está com a forma de menino; as malhas do Otávio foram corrigidas para ela");
            // ossos do motor por nome (antes de pôr as malhas novas, que trazem um esqueleto igual)
            var ossos = new Dictionary<string, Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (!ossos.ContainsKey(t.name)) ossos[t.name] = t;
            var modeloAntigo = transform.Find("Model");
            antigos.Clear();
            if (modeloAntigo != null) antigos.AddRange(modeloAntigo.GetComponentsInChildren<Renderer>(true));

            var go = Instantiate(pf, transform, false);
            go.name = "Otavio_visual_tmp";
            var vis = new GameObject("Otavio_visual").transform;
            vis.SetParent(transform, false);
            Visual = vis;
            novos.Clear();
            bool ok = true;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var bs = r.bones; var nb = new Transform[bs.Length];
                for (int i = 0; i < bs.Length; i++)
                    if (bs[i] == null || !ossos.TryGetValue(bs[i].name, out nb[i])) { ok = false; Debug.LogWarning("OtavioNovoVisual: osso ausente no NPC: " + (bs[i] != null ? bs[i].name : "?") + " em " + r.name); }
                var rb = r.rootBone != null && ossos.TryGetValue(r.rootBone.name, out var x) ? x : null;
                r.bones = nb; r.rootBone = rb;
                r.transform.SetParent(vis, false);
                novos.Add(r);
            }
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var pai = mr.transform.parent;
                if (pai == null || !ossos.TryGetValue(pai.name, out var osso)) { ok = false; continue; }
                var lp = mr.transform.localPosition; var lr = mr.transform.localRotation; var ls = mr.transform.localScale;
                mr.transform.SetParent(osso, false);
                mr.transform.localPosition = lp; mr.transform.localRotation = lr; mr.transform.localScale = ls;
                novos.Add(mr);
            }
            Destroy(go);
            if (!ok)
            {
                foreach (var r in novos) if (r != null) Destroy(r.gameObject);
                Destroy(vis.gameObject); Visual = null; novos.Clear();
                Debug.LogWarning("OtavioNovoVisual: esqueleto do NPC não bate; fica o visual antigo");
                return;
            }
            foreach (var r in novos)
            {
                r.gameObject.layer = gameObject.layer;
                // T04 (26/11) / Eduardo 11/12: sem sombra nenhuma no jogo — nem projeta nem recebe.
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            Esconder();
            Debug.Log($"OTAVIO_NOVO: visual montado ({novos.Count} malhas) sobre {name}");
        }

        void Esconder()
        {
            foreach (var r in antigos) if (r != null && r.enabled) r.enabled = false;
        }

        void LateUpdate()
        {
            if (Visual == null) return;
            if (Time.frameCount % 30 == 0)
            {
                // a remontagem do corpo (AvatarMontado) cria malhas novas no "Model": entram na lista das escondidas
                var m = transform.Find("Model");
                if (m != null) { antigos.Clear(); antigos.AddRange(m.GetComponentsInChildren<Renderer>(true)); }
            }
            Esconder();   // quem religar a malha antiga (LOD, remontagem) não pode mostrar os dois Otávios
        }

        void OnDestroy()
        {
            foreach (var r in antigos) if (r != null) r.enabled = true;
        }
    }
}
