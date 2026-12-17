using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// MUN-08 — Menus de Editor dos objetos de rua (PipaVerse ▸ GTA4 ▸ Objetos de rua). NADA roda sozinho: só grava na cena quando o
    /// Eduardo escolhe o menu (e a cena só vai para o disco quando ele salvar). Todos recusam com o Unity em Play.
    ///  • Inventário: conta, por tipo e bairro, o que o instalador vai tornar quebrável (só lê).
    ///  • Gerar nas calçadas: espalha objetos de rua com os modelos que JÁ existem no projeto (clone dos objetos da cena ou prefab),
    ///    ao longo das faixas da rede de trânsito (Resources/Trafego/rede_trafego.json): acha a guia (degrau de 6–45 cm) e põe o
    ///    objeto na calçada, a ~0,6 m da guia; rua sem guia (favela) → encostado na parede. Densidade por bairro. Recusa o lugar
    ///    se: desnível/rampa (normal &lt; 0,97 ou cantos com &gt; 4 cm de diferença), algo ocupando o espaço (CheckBox), perto de
    ///    porta/portão/escada/degrau/rampa/entrada/elevador (1,5 m), cruzamento (raio do nó + 3 m), faixa de rodagem (&lt; 2,6 m de
    ///    qualquer faixa) ou outro objeto de rua. Base assentada no chão por raycast (nunca flutua). Ctrl+Z desfaz.
    ///  • Remover gerados; Criar tabela (asset em Resources/GTA4).
    /// </summary>
    public static class GeradorObjetosRua
    {
        const string RAIZ_GERADOS = "GTA4_ObjetosRua_Gerados";
        const string MENU = "PipaVerse/GTA4/Objetos de rua/";

        static bool EmPlay()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) return false;
            EditorUtility.DisplayDialog("Objetos de rua", "Saia do Play antes (o menu mexe na cena).", "OK");
            return true;
        }

        // ------------------------------------------------------------------ tabela
        [MenuItem(MENU + "Criar tabela (asset)")]
        static void CriarTabela()
        {
            if (EmPlay()) return;
            const string pasta = "Assets/PipaVerse/Resources/GTA4", caminho = pasta + "/TabelaObjetosRua.asset";
            if (AssetDatabase.LoadAssetAtPath<TabelaObjetosRua>(caminho) != null) { Selection.activeObject = AssetDatabase.LoadAssetAtPath<TabelaObjetosRua>(caminho); EditorUtility.DisplayDialog("Objetos de rua", "A tabela já existe: " + caminho, "OK"); return; }
            if (!AssetDatabase.IsValidFolder("Assets/PipaVerse/Resources")) AssetDatabase.CreateFolder("Assets/PipaVerse", "Resources");
            if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder("Assets/PipaVerse/Resources", "GTA4");
            var t = ScriptableObject.CreateInstance<TabelaObjetosRua>(); t.Padrao();
            AssetDatabase.CreateAsset(t, caminho); AssetDatabase.SaveAssets();
            Selection.activeObject = t;
        }

        static TabelaObjetosRua Tabela()
        {
            var t = AssetDatabase.LoadAssetAtPath<TabelaObjetosRua>("Assets/PipaVerse/Resources/GTA4/TabelaObjetosRua.asset");
            if (t != null && t.fichas != null && t.fichas.Count > 0) return t;
            t = ScriptableObject.CreateInstance<TabelaObjetosRua>(); t.Padrao(); return t;
        }

        static string Caminho(Transform t) => InstaladorObjetosRua.Caminho(t);

        // ------------------------------------------------------------------ inventário
        [MenuItem(MENU + "Inventário (Console)")]
        static void Inventario()
        {
            var tab = Tabela();
            var cena = EditorSceneManager.GetActiveScene();
            var porTipo = new SortedDictionary<string, SortedDictionary<string, int>>();
            var fora = new SortedDictionary<string, int>();
            int total = 0;
            foreach (var raiz in cena.GetRootGameObjects())
                foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                {
                    var f = tab.Achar(t.name, null); if (f == null) continue;
                    var cam = Caminho(t);
                    string motivo = null;
                    if (!t.gameObject.activeInHierarchy) motivo = "inativo";
                    else if (!f.Casa(t.name, cam)) motivo = "excluído pelo caminho (ex.: poste com fiação)";
                    else if (!f.tomba) motivo = "fixo";
                    else if (t.GetComponentInChildren<Renderer>(true) == null) motivo = "sem malha";
                    else if (cam.Contains("ModelosCenario") || cam.Contains("Interiores_Antigos")) motivo = "modelo/interior antigo";
                    if (motivo != null) { var k = f.tipo + " — " + motivo; fora.TryGetValue(k, out var q); fora[k] = q + 1; continue; }
                    var b = ZonasCidade.Em(t.position)?.nome ?? "?";
                    if (!porTipo.TryGetValue(f.tipo, out var d)) porTipo[f.tipo] = d = new SortedDictionary<string, int>();
                    d.TryGetValue(b, out var n); d[b] = n + 1; total++;
                }
            var sb = new StringBuilder($"[MUN-08] Inventário de objetos de rua em {cena.name}: {total} serão quebráveis/derrubáveis em Play.\n");
            foreach (var kv in porTipo) sb.AppendLine($"  {kv.Key}: {kv.Value.Values.Sum()}  ({string.Join(", ", kv.Value.Select(x => x.Key + " " + x.Value))})");
            sb.AppendLine("Não entram:");
            foreach (var kv in fora) sb.AppendLine($"  {kv.Key}: {kv.Value}");
            Debug.Log(sb.ToString());
        }

        // ------------------------------------------------------------------ remover
        [MenuItem(MENU + "Remover gerados")]
        static void Remover()
        {
            if (EmPlay()) return;
            var r = AcharRaizGerados(false);
            if (r == null) { EditorUtility.DisplayDialog("Objetos de rua", "Não há objetos gerados nesta cena.", "OK"); return; }
            int n = r.childCount;
            if (!EditorUtility.DisplayDialog("Objetos de rua", $"Apagar {n} objetos gerados ({RAIZ_GERADOS})?", "Apagar", "Cancelar")) return;
            Undo.DestroyObjectImmediate(r.gameObject);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        static Transform AcharRaizGerados(bool criar)
        {
            var cena = EditorSceneManager.GetActiveScene();
            GameObject bairros = null;
            foreach (var g in cena.GetRootGameObjects()) if (g.name == "ReeloCityBairros") bairros = g;
            Transform pai = bairros != null ? bairros.transform : null;
            Transform r = pai != null ? pai.Find(RAIZ_GERADOS) : null;
            if (r == null) foreach (var g in cena.GetRootGameObjects()) if (g.name == RAIZ_GERADOS) r = g.transform;
            if (r != null || !criar) return r;
            var novo = new GameObject(RAIZ_GERADOS);
            Undo.RegisterCreatedObjectUndo(novo, "Objetos de rua");
            if (pai != null) novo.transform.SetParent(pai, false);   // dentro do ReeloCityBairros: o trânsito trata como "do mapa"
            return novo.transform;
        }

        // ------------------------------------------------------------------ gerar
        class Modelo { public FichaObjetoRua f; public GameObject fonte; public bool prefab; public Vector3 min, max; public string baseNome; public Vector3 escala; }
        class Densidade { public float metros; public (string tipo, float peso)[] tipos; public int maximo; }

        /// <summary>Densidade por bairro: um objeto a cada N m de calçada percorrida, sorteando o tipo pelos pesos.</summary>
        static readonly Dictionary<BairroPop, Densidade> densidade = new Dictionary<BairroPop, Densidade>
        {
            { BairroPop.Vila,     new Densidade { metros = 10f, maximo = 220, tipos = new[] { ("Lixeira", 2f), ("EngradadoPlastico", 3f), ("EngradadoMadeira", 3f), ("Vaso", 3f), ("BancoPraca", 0.6f) } } },
            { BairroPop.LajeNova, new Densidade { metros = 12f, maximo = 180, tipos = new[] { ("Lixeira", 3f), ("EngradadoPlastico", 2f), ("EngradadoMadeira", 2f), ("Vaso", 3f), ("BancoPraca", 1f) } } },
            { BairroPop.Centro,   new Densidade { metros = 15f, maximo = 160, tipos = new[] { ("Lixeira", 4f), ("BancoPraca", 2f), ("Vaso", 2f), ("EngradadoPlastico", 1f) } } },
            { BairroPop.Arena,    new Densidade { metros = 15f, maximo = 150, tipos = new[] { ("Lixeira", 4f), ("BancoPraca", 2f), ("Vaso", 1f), ("EngradadoMadeira", 1f) } } },
            { BairroPop.Parque,   new Densidade { metros = 18f, maximo = 120, tipos = new[] { ("Lixeira", 3f), ("BancoPraca", 2f), ("PlacaRua", 1f), ("Vaso", 1f) } } },
            { BairroPop.Praca,    new Densidade { metros = 16f, maximo = 120, tipos = new[] { ("Lixeira", 3f), ("Vaso", 3f), ("BancoPraca", 1f) } } },
        };

        static readonly Regex proibido = new Regex(@"(porta|door|port[aã]o|gate|escada|degrau|stair|rampa|ramp|entrada|garagem|elevador|EscadasMao|Escadaria|catraca|faixa_pedestre)", RegexOptions.IgnoreCase);

        class RedeJ { public FaixaJ[] faixas; public NoJ[] nos; }
        class FaixaJ { public int id; public float[][] pts; public string classe; }
        class NoJ { public int id; public float[] p; public float raio; }

        [MenuItem(MENU + "Gerar objetos nas calçadas")]
        static void Gerar()
        {
            if (EmPlay()) return;
            var cena = EditorSceneManager.GetActiveScene();
            if (cena.name != "ReeloCity" && !EditorUtility.DisplayDialog("Objetos de rua", $"A cena aberta é '{cena.name}', não a ReeloCity. Continuar?", "Continuar", "Cancelar")) return;
            var ta = Resources.Load<TextAsset>("Trafego/rede_trafego");
            if (ta == null) { EditorUtility.DisplayDialog("Objetos de rua", "Não achei Resources/Trafego/rede_trafego.json.", "OK"); return; }
            var rede = Newtonsoft.Json.JsonConvert.DeserializeObject<RedeJ>(ta.text);
            var tab = Tabela();
            var modelos = Modelos(tab, cena, out var faltam);
            if (modelos.Count == 0) { EditorUtility.DisplayDialog("Objetos de rua", "Nenhum modelo de objeto de rua encontrado no projeto.", "OK"); return; }
            if (!EditorUtility.DisplayDialog("Objetos de rua",
                $"Espalhar objetos de rua nas calçadas da {cena.name} com {modelos.Count} modelos que já existem ({string.Join(", ", modelos.Select(m => m.Key))}).\n" +
                (faltam.Length > 0 ? $"Sem modelo no projeto (pulados): {faltam}.\n" : "") +
                "Tudo vai para ReeloCityBairros/" + RAIZ_GERADOS + " (Ctrl+Z desfaz). A cena só é gravada quando você salvar.", "Gerar", "Cancelar")) return;

            Physics.SyncTransforms();
            var rnd = new System.Random(20261015);
            var raiz = AcharRaizGerados(true);
            Undo.RegisterFullObjectHierarchyUndo(raiz.gameObject, "Objetos de rua");
            tabAtual = tab; raizAtual = raiz;

            // pontos das faixas (2,6 m de folga: nunca na pista) e nós (cruzamentos)
            var gradeFaixa = new Dictionary<long, List<Vector2>>();
            foreach (var f in rede.faixas) for (int i = 0; i + 1 < f.pts.Length; i++)
                {
                    var a = new Vector2(f.pts[i][0], f.pts[i][1]); var b = new Vector2(f.pts[i + 1][0], f.pts[i + 1][1]);
                    int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 1f));
                    for (int k = 0; k <= n; k++) Por(gradeFaixa, Vector2.Lerp(a, b, k / (float)n), 4f);
                }
            var nos = rede.nos.Select(n => (new Vector2(n.p[0], n.p[1]), n.raio)).ToList();

            // lugares proibidos (portas, escadas, rampas...) e objetos de rua que já existem
            var caixasProib = new List<Bounds>();
            var existentes = new Dictionary<long, List<Vector2>>();
            foreach (var r0 in cena.GetRootGameObjects())
                foreach (var t in r0.GetComponentsInChildren<Transform>(false))
                {
                    if (proibido.IsMatch(t.name))
                    {
                        var r = t.GetComponent<Renderer>(); var c = t.GetComponent<Collider>();
                        Bounds b; if (r != null) b = r.bounds; else if (c != null) b = c.bounds; else continue;
                        if (b.size.magnitude > 60f) continue;   // malha fundida gigante: não serve de referência
                        b.Expand(3f); caixasProib.Add(b);
                    }
                    if (tab.Achar(t.name, null) != null) { var p = t.position; Por(existentes, new Vector2(p.x, p.z), 8f); }
                }

            var contagem = new Dictionary<BairroPop, int>(); var porTipo = new SortedDictionary<string, int>();
            var gerados = new Dictionary<long, List<Vector2>>();
            int total = 0, recusados = 0, numero = 9001;
            try
            {
                for (int fi = 0; fi < rede.faixas.Length; fi++)
                {
                    if (fi % 20 == 0 && EditorUtility.DisplayCancelableProgressBar("Objetos de rua", $"Faixa {fi}/{rede.faixas.Length} — {total} objetos", fi / (float)rede.faixas.Length)) break;
                    var f = rede.faixas[fi];
                    float acum = (float)rnd.NextDouble() * 6f;
                    for (int i = 0; i + 1 < f.pts.Length; i++)
                    {
                        var a = new Vector2(f.pts[i][0], f.pts[i][1]); var b = new Vector2(f.pts[i + 1][0], f.pts[i + 1][1]);
                        float L = (b - a).magnitude; if (L < 0.01f) continue;
                        var tg = (b - a) / L;
                        for (float s = 0f; s < L; s += 3f)
                        {
                            acum += 3f;
                            var p2 = a + tg * s;
                            var bairro = ZonasCidade.BairroEm(new Vector3(p2.x, 0f, p2.y));
                            if (!densidade.TryGetValue(bairro, out var dens)) continue;
                            contagem.TryGetValue(bairro, out var nb); if (nb >= dens.maximo) continue;
                            if (acum < dens.metros * (0.6f + 0.8f * (float)rnd.NextDouble())) continue;
                            var tipo = Sortear(dens, rnd);
                            if (!modelos.TryGetValue(tipo, out var mods) || mods.Count == 0) continue;
                            var m = mods[rnd.Next(mods.Count)];
                            int lado0 = rnd.Next(2) == 0 ? 1 : -1;
                            for (int tent = 0; tent < 2; tent++)
                            {
                                int lado = tent == 0 ? lado0 : -lado0;
                                var lat = new Vector2(-tg.y, tg.x) * lado;
                                if (!AcharLugar(p2, lat, m, tab, rnd, out var pos, out var rot)) { recusados++; continue; }
                                var q = new Vector2(pos.x, pos.z);
                                if (Perto(gradeFaixa, q, 2.6f, 4f) || Perto(existentes, q, 3f, 8f) || Perto(gerados, q, dens.metros * 0.6f, 8f)) { recusados++; continue; }
                                if (nos.Any(n => (n.Item1 - q).magnitude < n.raio + 3f)) { recusados++; continue; }
                                if (caixasProib.Any(bp => bp.Contains(pos + Vector3.up * 0.5f))) { recusados++; continue; }
                                var go = Criar(m, pos, rot, raiz, numero++);
                                if (go == null) continue;
                                Por(gerados, q, 8f);
                                contagem[bairro] = nb + 1; porTipo.TryGetValue(tipo, out var nt); porTipo[tipo] = nt + 1; total++;
                                acum = 0f;
                                break;
                            }
                        }
                    }
                }
            }
            finally { EditorUtility.ClearProgressBar(); tabAtual = null; raizAtual = null; }
            EditorSceneManager.MarkSceneDirty(cena);
            var msg = $"[MUN-08] Gerados {total} objetos de rua ({recusados} lugares recusados). Por bairro: {string.Join(", ", contagem.Select(k => k.Key + " " + k.Value))}. Por tipo: {string.Join(", ", porTipo.Select(k => k.Key + " " + k.Value))}. SALVE a cena (Ctrl+S) para gravar; Ctrl+Z desfaz.";
            Debug.Log(msg);
            EditorUtility.DisplayDialog("Objetos de rua", msg, "OK");
        }

        static string Sortear(Densidade d, System.Random rnd)
        {
            float soma = d.tipos.Sum(t => t.peso), x = (float)rnd.NextDouble() * soma;
            foreach (var t in d.tipos) { x -= t.peso; if (x <= 0f) return t.tipo; }
            return d.tipos[d.tipos.Length - 1].tipo;
        }

        static long Celula(Vector2 p, float c) => ((long)Mathf.FloorToInt(p.x / c) << 32) ^ (uint)Mathf.FloorToInt(p.y / c);
        static void Por(Dictionary<long, List<Vector2>> g, Vector2 p, float c) { var k = Celula(p, c); if (!g.TryGetValue(k, out var l)) g[k] = l = new List<Vector2>(); l.Add(p); }
        static bool Perto(Dictionary<long, List<Vector2>> g, Vector2 p, float r, float c)
        {
            int cx = Mathf.FloorToInt(p.x / c), cy = Mathf.FloorToInt(p.y / c), n = Mathf.CeilToInt(r / c);
            for (int dx = -n; dx <= n; dx++) for (int dy = -n; dy <= n; dy++)
                    if (g.TryGetValue(((long)(cx + dx) << 32) ^ (uint)(cy + dy), out var l)) foreach (var q in l) if ((q - p).sqrMagnitude < r * r) return true;
            return false;
        }

        // ---- modelos que já existem no projeto
        static Dictionary<string, List<Modelo>> Modelos(TabelaObjetosRua tab, UnityEngine.SceneManagement.Scene cena, out string faltam)
        {
            var r = new Dictionary<string, List<Modelo>>(); var sem = new List<string>();
            var todos = cena.GetRootGameObjects().Where(g => g.name != "ModelosCenario").SelectMany(g => g.GetComponentsInChildren<Transform>(false)).ToList();
            foreach (var f in tab.fichas)
            {
                if (f.modelosGerador == null || f.modelosGerador.Length == 0) continue;
                var lista = new List<Modelo>();
                foreach (var s in f.modelosGerador)
                {
                    GameObject g = null; bool prefab = false;
                    if (s.StartsWith("cena:"))
                    {
                        var rx = new Regex(s.Substring(5), RegexOptions.IgnoreCase);
                        g = todos.FirstOrDefault(t => rx.IsMatch(t.name) && t.GetComponent<MeshFilter>() != null && t.GetComponent<MeshFilter>().sharedMesh != null
                                                      && !Caminho(t).Contains(RAIZ_GERADOS) && !Caminho(t).Contains("Interiores"))?.gameObject;
                    }
                    else { g = AssetDatabase.LoadAssetAtPath<GameObject>(s); prefab = g != null; }
                    if (g == null) continue;
                    if (!MedirLocal(g, out var mn, out var mx)) continue;
                    var nome = Regex.Replace(g.name, @"([._ ]\d+)+$", "");
                    lista.Add(new Modelo { f = f, fonte = g, prefab = prefab, min = mn, max = mx, baseNome = nome, escala = prefab ? g.transform.localScale : g.transform.lossyScale });
                }
                if (lista.Count > 0) r[f.tipo] = lista; else sem.Add(f.tipo);
            }
            faltam = string.Join(", ", sem);
            return r;
        }

        /// <summary>Caixa das malhas no espaço local da raiz (sem a escala da raiz) — funciona em prefab (sem Renderer.bounds).</summary>
        static bool MedirLocal(GameObject g, out Vector3 mn, out Vector3 mx)
        {
            mn = mx = Vector3.zero; bool primeiro = true;
            var raiz = Matrix4x4.TRS(g.transform.position, g.transform.rotation, Vector3.one).inverse;
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds; var m = raiz * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                    if (primeiro) { mn = mx = p; primeiro = false; } else { mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); }
                }
            }
            if (primeiro) return false;
            // medido com a escala do mundo do modelo: tira a escala da raiz para reaplicar no clone
            var e = g.transform.lossyScale;
            mn = new Vector3(mn.x / e.x, mn.y / e.y, mn.z / e.z); mx = new Vector3(mx.x / e.x, mx.y / e.y, mx.z / e.z);
            if (mn.x > mx.x) { var x = mn.x; mn.x = mx.x; mx.x = x; }
            if (mn.y > mx.y) { var x = mn.y; mn.y = mx.y; mx.y = x; }
            if (mn.z > mx.z) { var x = mn.z; mn.z = mx.z; mx.z = x; }
            return true;
        }

        // ---- chão
        static readonly RaycastHit[] bufChao = new RaycastHit[16];
        static TabelaObjetosRua tabAtual; static Transform raizAtual;
        /// <summary>Piso mais alto (normal ≥ 0,8) abaixo de topo em (x,z), ignorando corpos, gatilhos e objetos de rua.</summary>
        static bool Chao(float x, float z, float topo, out float y, out Vector3 normal)
        {
            y = float.MinValue; normal = Vector3.up;
            int n = Physics.RaycastNonAlloc(new Vector3(x, topo, z), Vector3.down, bufChao, 12f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = bufChao[i];
                if (h.normal.y < 0.8f || h.collider.attachedRigidbody != null) continue;
                if (raizAtual != null && h.collider.transform.IsChildOf(raizAtual)) continue;
                if (tabAtual != null && tabAtual.Achar(h.collider.name, null) != null) continue;   // tampo de banco/lixeira não é calçada
                if (h.point.y > y) { y = h.point.y; normal = h.normal; }
            }
            return y > float.MinValue;
        }

        static bool AcharLugar(Vector2 p2, Vector2 lat, Modelo m, TabelaObjetosRua tab, System.Random rnd, out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero; rot = Quaternion.identity;
            if (!Chao(p2.x, p2.y, 200f, out var h0, out _)) return false;
            var tam = Vector3.Scale(m.max - m.min, m.escala);
            float meiaProf = Mathf.Max(tam.x, tam.z) * 0.5f;           // pior caso (giro qualquer)
            var p3 = new Vector3(p2.x, h0, p2.y); var lat3 = new Vector3(lat.x, 0f, lat.y);
            float hAnt = h0, guia = -1f, hs = 0f;
            for (float k = 1f; k <= 10f; k += 0.25f)
            {
                var q = p3 + lat3 * k;
                if (!Chao(q.x, q.z, h0 + 2.5f, out var h, out _)) break;
                float dh = h - h0;
                if (Mathf.Abs(hAnt - h0) < 0.05f && dh >= 0.06f && dh <= 0.45f) { guia = k; hs = h; break; }
                if (Mathf.Abs(dh) > 0.5f) break;                          // barranco/parede sem guia
                hAnt = h;
            }
            float lado;
            if (guia > 0f)
            {
                // largura da calçada (até desnível de 12 cm ou parede)
                float larg = 0f;
                for (float k = guia + 0.25f; k <= guia + 6f; k += 0.25f)
                {
                    var q = p3 + lat3 * k;
                    if (!Chao(q.x, q.z, hs + 2f, out var h, out _) || Mathf.Abs(h - hs) > 0.12f) break;
                    if (Physics.Raycast(p3 + lat3 * (k - 0.25f) + Vector3.up * (hs - h0 + 0.6f), lat3, 0.3f, ~0, QueryTriggerInteraction.Ignore)) break;
                    larg = k - guia;
                }
                if (larg < 1.6f) return false;                              // calçada estreita: o objeto bloquearia a passagem
                lado = guia + Mathf.Clamp(0.55f + meiaProf, 0.6f, larg * 0.45f);
            }
            else
            {
                // rua sem guia (favela): encostado na parede, chão plano até ela
                var origem = p3 + lat3 * 2f + Vector3.up * 0.8f;
                if (!Physics.Raycast(origem, lat3, out var w, 10f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(w.normal.y) > 0.3f || w.collider.attachedRigidbody != null) return false;
                float dw = 2f + w.distance;
                for (float k = 2f; k < dw - 0.2f; k += 0.5f) { var q = p3 + lat3 * k; if (!Chao(q.x, q.z, h0 + 2f, out var h, out _) || Mathf.Abs(h - h0) > 0.08f) return false; }
                lado = dw - meiaProf - 0.2f;
                if (lado < 3.2f) return false;                              // rua estreita demais: ficaria na frente do carro
            }
            var c = p3 + lat3 * lado;
            if (!Chao(c.x, c.z, h0 + 2.5f, out var hc, out var nc) || nc.y < 0.97f) return false;
            // giro: bancos/placas paralelos à guia (maior lado ao longo da rua); o resto, qualquer
            var tg3 = new Vector3(-lat.y, 0f, lat.x);
            if (m.f.alinharComRua)
                rot = Quaternion.LookRotation(tam.x >= tam.z ? -lat3 : tg3, Vector3.up);   // maior lado ao longo da guia, de frente para a rua
            else rot = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
            // cantos no chão (sem degrau nem rampa) e espaço livre
            var meia = new Vector3(tam.x, 0f, tam.z) * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                var canto = c + rot * new Vector3((i & 1) == 0 ? -meia.x : meia.x, 0f, (i & 2) == 0 ? -meia.z : meia.z);
                if (!Chao(canto.x, canto.z, hc + 1f, out var hk, out _) || Mathf.Abs(hk - hc) > 0.04f) return false;
            }
            float folga = m.f.folgaGerador;
            var centroCaixa = new Vector3(c.x, hc + tam.y * 0.5f + 0.06f, c.z);
            if (Physics.CheckBox(centroCaixa, new Vector3(meia.x + folga, Mathf.Max(0.05f, tam.y * 0.5f - 0.03f), meia.z + folga), rot, ~0, QueryTriggerInteraction.Ignore)) return false;
            // base da malha no chão: pivô = chão − (mínimo y da malha × escala)
            pos = new Vector3(c.x, hc - m.min.y * m.escala.y + 0.005f, c.z);
            return true;
        }

        static GameObject Criar(Modelo m, Vector3 pos, Quaternion rot, Transform raiz, int numero)
        {
            GameObject go;
            if (m.prefab) go = (GameObject)PrefabUtility.InstantiatePrefab(m.fonte, raiz.gameObject.scene);
            else go = Object.Instantiate(m.fonte);
            if (go == null) return null;
            go.name = $"{m.baseNome}_{numero}";
            go.transform.SetParent(raiz, true);
            go.transform.SetPositionAndRotation(pos, rot);
            if (!m.prefab)
            {
                // clone de objeto da cena: mesma escala de mundo
                var pe = raiz.lossyScale;
                go.transform.localScale = new Vector3(m.escala.x / pe.x, m.escala.y / pe.y, m.escala.z / pe.z);
            }
            // nada estático (static batching prenderia o desenho no lugar; o instalador põe a física em Play)
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            Undo.RegisterCreatedObjectUndo(go, "Objetos de rua");
            Physics.SyncTransforms();
            return go;
        }
    }
}
