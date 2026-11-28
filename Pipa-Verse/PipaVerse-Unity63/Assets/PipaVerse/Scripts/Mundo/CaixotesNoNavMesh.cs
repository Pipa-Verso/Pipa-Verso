using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// 26/11/2026 (P09) — caixotes recortados do NavMesh: o cão que persegue passou correndo com a pata 71 mm DENTRO do crate_1_crate_1_0
    /// (Play 11, q11r2_cao_atras.txt). O NavMesh da Vila não exclui os caixotes, e o apoio no chão aceita qualquer colisor do cenário como
    /// chão (ChaoMundo.cs:23, Mascara; :50-57, o colisor mais alto). Em vez de refazer o NavMesh: cada caixote carregado ganha um
    /// NavMeshObstacle que RECORTA o NavMesh (carve, só parado), e os agentes desviam. Chave estática LIGADO (ligada × desligada no Play).
    /// Procura a cada 10 s só colisores cujo nome começa com "crate" ou contém "caixote" (os setores carregam por partes).
    /// </summary>
    public class CaixotesNoNavMesh : MonoBehaviour
    {
        public static bool LIGADO = true;
        /// <summary>Quantos caixotes já recortados (lido pelo censo).</summary>
        public static int Recortados;
        readonly HashSet<int> feitos = new HashSet<int>();
        float proxima;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            var g = new GameObject("CaixotesNoNavMesh");
            DontDestroyOnLoad(g);
            g.AddComponent<CaixotesNoNavMesh>();
        }

        void Update()
        {
            if (!LIGADO || Time.time < proxima) return;
            proxima = Time.time + 10f;
            foreach (var c in FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (c == null || !c.enabled || c.isTrigger) continue;
                var n = c.name.ToLowerInvariant();
                if (!(n.StartsWith("crate") || n.Contains("caixote"))) continue;
                if (!feitos.Add(c.GetInstanceID()) || c.GetComponent<NavMeshObstacle>() != null) continue;
                var b = c.bounds; var t = c.transform; var s = t.lossyScale;
                var o = c.gameObject.AddComponent<NavMeshObstacle>();
                o.shape = NavMeshObstacleShape.Box;
                o.center = t.InverseTransformPoint(b.center);
                o.size = new Vector3(b.size.x / Mathf.Max(1e-4f, Mathf.Abs(s.x)), b.size.y / Mathf.Max(1e-4f, Mathf.Abs(s.y)), b.size.z / Mathf.Max(1e-4f, Mathf.Abs(s.z)));
                o.carving = true; o.carveOnlyStationary = true;
                Recortados++;
            }
        }
    }
}
