#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// NavMesh dos 5 bairros novos (05/10/2026). O NavMesh da cena (NavMeshSurface "Navegacao")
    /// só cobre a Vila; aqui cada bairro vira um NavMeshData próprio em
    /// Resources/NavMeshBairros/&lt;bairro&gt;.asset, carregado em Play por PovoarCidade
    /// (NavMesh.AddNavMeshData). Não altera a cena. Mesmas regras do da Vila:
    /// colisores físicos na MascaraCenario, agente padrão (Humanoid).
    /// </summary>
    public static class NavMeshBairros
    {
        const string Pasta = "Assets/PipaVerse/Resources/NavMeshBairros";

        /// <summary>Centro e meia-extensão (x, z) de cada bairro (tools/uniao/layout_aprovado.py).</summary>
        public static readonly Dictionary<string, (Vector3 centro, Vector2 meia)> Bairros = new Dictionary<string, (Vector3, Vector2)>
        {
            { "LajeNova", (new Vector3(-10f, 0f, 323f), new Vector2(172f, 132f)) },
            { "Arena",    (new Vector3(371f, 0f, 49f),  new Vector2(173f, 156f)) },
            { "Centro",   (new Vector3(371f, 0f, 371.5f), new Vector2(167f, 163f)) },
            { "Parque",   (new Vector3(778f, 0f, 354f), new Vector2(198f, 148f)) },
            { "Praca",    (new Vector3(771f, 0f, 40f), new Vector2(191f, 130f)) },
        };

        public static string Assar()
        {
            if (EditorApplication.isPlaying) return "ERRO: em Play";
            Directory.CreateDirectory(Pasta);
            var cfg = NavMesh.GetSettingsByID(0);
            cfg.overrideVoxelSize = true; cfg.voxelSize = 0.2f;      // bairros grandes: voxel um pouco maior que o da Vila (0,12)
            cfg.overrideTileSize = true; cfg.tileSize = 256;
            var mor = GameObject.Find("Moradores"); if (mor != null) mor.SetActive(false);
            Physics.SyncTransforms();
            var relato = "";
            try
            {
                foreach (var kv in Bairros)
                {
                    var t0 = System.Diagnostics.Stopwatch.StartNew();
                    var (c, m) = kv.Value;
                    var limites = new Bounds(c + new Vector3(0f, 40f, 0f), new Vector3(m.x * 2f, 140f, m.y * 2f));
                    var fontes = new List<NavMeshBuildSource>();
                    NavMeshBuilder.CollectSources(limites, Tri.MascaraCenario, NavMeshCollectGeometry.PhysicsColliders, 0,
                        new List<NavMeshBuildMarkup>(), fontes);
                    var dados = NavMeshBuilder.BuildNavMeshData(cfg, fontes, limites, Vector3.zero, Quaternion.identity);
                    dados.name = "NavMesh_" + kv.Key;
                    var caminho = $"{Pasta}/{kv.Key}.asset";
                    if (AssetDatabase.LoadAssetAtPath<Object>(caminho) != null) AssetDatabase.DeleteAsset(caminho);
                    AssetDatabase.CreateAsset(dados, caminho);
                    relato += $"{kv.Key}: {fontes.Count} fontes, {t0.Elapsed.TotalSeconds:F0}s\n";
                }
            }
            finally { if (mor != null) mor.SetActive(true); }
            AssetDatabase.SaveAssets();
            return relato;
        }
    }
}
#endif
