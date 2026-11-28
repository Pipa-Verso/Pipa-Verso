#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    ///
    /// 11/11/2026 (item 8, Eduardo: "moradores voando, atravessando fora da faixa e atropelados toda hora") — áreas do NavMesh:
    ///  • a pista (colisor de rua/asfalto/avenida/estrada, mesma regra do PovoarCidade) vira a área <see cref="NavegacaoNpc.AREA_RUA"/>,
    ///    que o pedestre não pisa (NavegacaoNpc.MascaraPedestre); cães e quem foge continuam podendo;
    ///  • em cada braço de cruzamento (ponta de cada faixa de carro junto a um nó da rede_trafego, logo depois da linha de retenção)
    ///    uma caixa de travessia vira a área <see cref="NavegacaoNpc.AREA_FAIXA"/> — o único lugar onde o pedestre cruza a pista;
    ///  • cobertura que não é chão de gente (marquise, telhado, faixa de janela/montante de torre, toldo) fica fora do NavMesh:
    ///    medido em 11/11, 230 mil m² do NavMesh estavam acima de 2,2 m e havia moradores andando em cima da marquise da Torre T6;
    ///  • a Vila e a Praça do Vento (antes só nos NavMeshSurface da cena, sem áreas) entram aqui também; em Play o PovoarCidade tira
    ///    os da cena quando estes existem.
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
            // 11/11/2026: os dois NavMeshSurface da cena (mesmos limites)
            { "Vila",       (new Vector3(0f, 0f, -60f), new Vector2(200f, 220f)) },
            { "PracaVento", (new Vector3(736f, 0f, 151f), new Vector2(195f, 135f)) },
        };

        /// <summary>Faixa de pedestre: comprimento no sentido da via (m) e meia largura a partir do eixo de cada faixa de carro (m).</summary>
        public const float FAIXA_COMPR = 3.2f, FAIXA_MEIA_LARG = 3.4f;
        public static int Travessias;   // quantas caixas no último Assar

        static bool EhRua(string n) =>
            !(n.Contains("calc") || n.Contains("passeio") || n.Contains("alameda") || n.Contains("arvore") || n.Contains("tracejado")) &&
            (n.StartsWith("rua") || n.Contains("asfalt") || n.Contains("avenida") || n.Contains("estrada") || n.Contains("sarjeta"));

        static readonly string[] Cobertura = { "marquise", "roof", "telhado", "montante", "janela", "toldo", "cobertura", "platibanda", "beiral" };
        static bool EhCobertura(string n) { foreach (var c in Cobertura) if (n.Contains(c)) return true; return false; }

        /// <summary>Caixas de travessia (centro no chão, sentido da via para dentro do nó).</summary>
        static List<(Vector3 c, Vector3 dir)> CaixasTravessia()
        {
            var l = new List<(Vector3, Vector3)>();
            var ta = Resources.Load<TextAsset>("Trafego/rede_trafego"); if (ta == null) return l;
            var js = Newtonsoft.Json.Linq.JObject.Parse(ta.text);
            var nos = new Dictionary<int, Vector2>();
            foreach (var n in js["nos"]) nos[(int)n["id"]] = new Vector2((float)n["p"][0], (float)n["p"][1]);
            foreach (var f in js["faixas"])
            {
                var pts = f["pts"]; int np = pts.Count(); if (np < 2) continue;
                foreach (var (k, i0, i1) in new[] { ("no_ini", 0, 1), ("no_fim", np - 1, np - 2) })
                {
                    var tk = f[k]; if (tk == null || tk.Type == Newtonsoft.Json.Linq.JTokenType.Null) continue;
                    var no = nos[(int)tk];
                    var a = new Vector2((float)pts[i0][0], (float)pts[i0][1]); var b = new Vector2((float)pts[i1][0], (float)pts[i1][1]);
                    if ((a - no).magnitude < FAIXA_COMPR + 1f || (a - b).sqrMagnitude < 1e-4f) continue;   // faixa que já começa dentro do nó
                    var d = (a - b).normalized;                                                            // para dentro do nó
                    var c = a + d * (FAIXA_COMPR * 0.5f + 0.3f);                                           // logo depois da linha de retenção
                    if (!Physics.Raycast(new Vector3(c.x, 250f, c.y), Vector3.down, out var h, 400f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                    l.Add((h.point, new Vector3(d.x, 0f, d.y)));
                }
            }
            return l;
        }

        /// <summary>
        /// Caixas de pista ao longo de cada faixa e conversão de carro da rede_trafego (largura da faixa da classe), além da marcação
        /// por colisor: garantem a pista onde o carro anda mesmo se o colisor da rua tiver outro nome. A caixa marca o volume inteiro.
        /// </summary>
        static List<(Vector3 c, Quaternion r, Vector3 tam)> CaixasPista()
        {
            var l = new List<(Vector3, Quaternion, Vector3)>();
            var ta = Resources.Load<TextAsset>("Trafego/rede_trafego"); if (ta == null) return l;
            var js = Newtonsoft.Json.Linq.JObject.Parse(ta.text);
            void Linha(Newtonsoft.Json.Linq.JToken pts, float larg)
            {
                int np = pts.Count();
                for (int i = 0; i + 1 < np; i++)
                {
                    var a = new Vector2((float)pts[i][0], (float)pts[i][1]); var b = new Vector2((float)pts[i + 1][0], (float)pts[i + 1][1]);
                    float L = (b - a).magnitude; if (L < 0.05f) continue;
                    var m = (a + b) * 0.5f;
                    if (!Physics.Raycast(new Vector3(m.x, 250f, m.y), Vector3.down, out var h, 400f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                    var d = (b - a) / L;
                    l.Add((h.point, Quaternion.LookRotation(new Vector3(d.x, 0f, d.y)), new Vector3(larg, 3f, L + 0.4f)));
                }
            }
            foreach (var f in js["faixas"])
            {
                var cl = (string)f["classe"];
                Linha(f["pts"], cl == "avenida" ? 3.5f : cl != null && cl.StartsWith("coletora") ? 3.3f : 3.0f);
            }
            foreach (var c in js["conexoes"]) Linha(c["pts"], 3.2f);
            return l;
        }

        /// <summary>Dá nome às áreas 3 (Rua) e 4 (Faixa) em ProjectSettings/NavMeshAreas (só o nome; custo 1).</summary>
        static void NomearAreas()
        {
            var a = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset");
            if (a == null || a.Length == 0) return;
            var so = new SerializedObject(a[0]); var areas = so.FindProperty("areas");
            if (areas == null || areas.arraySize <= NavegacaoNpc.AREA_FAIXA) return;
            areas.GetArrayElementAtIndex(NavegacaoNpc.AREA_RUA).FindPropertyRelative("name").stringValue = "Rua";
            areas.GetArrayElementAtIndex(NavegacaoNpc.AREA_FAIXA).FindPropertyRelative("name").stringValue = "Faixa";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static string Assar() => Assar(null);

        /// <summary>Assa todos os bairros (ou só os de <paramref name="so"/>, separados por vírgula).</summary>
        public static string Assar(string so)
        {
            if (EditorApplication.isPlaying) return "ERRO: em Play";
            Directory.CreateDirectory(Pasta);
            NomearAreas();
            var cfg = NavMesh.GetSettingsByID(0);
            cfg.overrideVoxelSize = true; cfg.voxelSize = 0.2f;      // bairros grandes: voxel um pouco maior que o da Vila (0,12)
            cfg.overrideTileSize = true; cfg.tileSize = 256;
            var mor = GameObject.Find("Moradores"); if (mor != null) mor.SetActive(false);
            Physics.SyncTransforms();
            var travessias = CaixasTravessia(); Travessias = travessias.Count;
            var pistas = CaixasPista();
            var relato = $"{travessias.Count} travessias, {pistas.Count} caixas de pista\n";
            try
            {
                foreach (var kv in Bairros)
                {
                    if (!string.IsNullOrEmpty(so) && !so.Split(',').Contains(kv.Key)) continue;
                    var t0 = System.Diagnostics.Stopwatch.StartNew();
                    var (c, m) = kv.Value;
                    var limites = new Bounds(c + new Vector3(0f, 40f, 0f), new Vector3(m.x * 2f, 140f, m.y * 2f));
                    // marcações por colisor: pista = Rua; cobertura = fora do NavMesh
                    var marcas = new List<NavMeshBuildMarkup>(); int nRua = 0, nCob = 0;
                    foreach (var col in Physics.OverlapBox(limites.center, limites.extents, Quaternion.identity, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                    {
                        var n = col.name.ToLowerInvariant();
                        if (EhRua(n)) { marcas.Add(new NavMeshBuildMarkup { root = col.transform, overrideArea = true, area = NavegacaoNpc.AREA_RUA }); nRua++; }
                        else if (EhCobertura(n)) { marcas.Add(new NavMeshBuildMarkup { root = col.transform, overrideArea = true, area = 1 }); nCob++; }
                    }
                    var fontes = new List<NavMeshBuildSource>();
                    NavMeshBuilder.CollectSources(limites, Tri.MascaraCenario, NavMeshCollectGeometry.PhysicsColliders, 0, marcas, fontes);
                    int nFx = 0, nPi = 0;
                    foreach (var (p, r, tam) in pistas)
                    {
                        if (!limites.Contains(p + Vector3.up)) continue;
                        fontes.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, area = NavegacaoNpc.AREA_RUA, transform = Matrix4x4.TRS(p, r, Vector3.one), size = tam });
                        nPi++;
                    }
                    // as travessias depois da pista (a última caixa que pega o lugar fica com ele)
                    foreach (var (p, d) in travessias)
                    {
                        if (!limites.Contains(p + Vector3.up)) continue;
                        fontes.Add(new NavMeshBuildSource
                        {
                            shape = NavMeshBuildSourceShape.ModifierBox, area = NavegacaoNpc.AREA_FAIXA,
                            transform = Matrix4x4.TRS(p, Quaternion.LookRotation(d), Vector3.one),
                            size = new Vector3(FAIXA_MEIA_LARG * 2f, 4f, FAIXA_COMPR),
                        });
                        nFx++;
                    }
                    var cfgB = cfg; if (kv.Key == "Vila") cfgB.voxelSize = 0.15f;   // a da cena era mais fina (casas e escadas da Vila)
                    var dados = NavMeshBuilder.BuildNavMeshData(cfgB, fontes, limites, Vector3.zero, Quaternion.identity);
                    dados.name = "NavMesh_" + kv.Key;
                    var caminho = $"{Pasta}/{kv.Key}.asset";
                    if (AssetDatabase.LoadAssetAtPath<Object>(caminho) != null) AssetDatabase.DeleteAsset(caminho);
                    AssetDatabase.CreateAsset(dados, caminho);
                    relato += $"{kv.Key}: {fontes.Count} fontes ({nRua} colisores de pista, {nPi} caixas de pista, {nCob} cobertura, {nFx} travessias), {t0.Elapsed.TotalSeconds:F0}s\n";
                }
            }
            finally { if (mor != null) mor.SetActive(true); }
            AssetDatabase.SaveAssets();
            return relato;
        }
    }
}
#endif
