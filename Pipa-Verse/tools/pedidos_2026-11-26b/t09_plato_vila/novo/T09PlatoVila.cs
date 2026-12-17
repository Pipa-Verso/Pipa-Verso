// T09 (26/11/2026, agente t09_plato_vila) — pedido do Eduardo: "Coloca mais casas igual às da vila que estão na plataforma onde tem o
//   campinho da Vila do Reelo nesses espaços vazios de gramado, e a textura dessa plataforma coloque textura de concreto em vez dessa
//   textura de pedra — ninguém faz muro desse tipo de pedra no Brasil."
// LEI (coordenador, 26/11): grava SÓ na ORIGEM Assets/PipaVerse/Cenas/ReeloCity.unity. As cenas de setor (Gerado/Cidade/Setores) saem
//   dela pela regeneração GeradorCidade.Gerar(null, false) — 2º passo (menu "Aplicar e regenerar setores" ou o roteiro o12f_gerar_cidade.cs).
// O que faz (tudo calculado fora do Unity por tools/pedidos_2026-11-26b/t09_plato_vila/calcular.py + escolher.py; lista em casas_t09.csv):
//   1) CASAS: cópias de casas que JÁ existem no platô do campinho (patamar y=3: ReeloCityBairros/Bairro_Vila/Vila_Casas/(Toldo_)Casa_G<n>_*
//      e Vila_Guarnicoes/Guarnicao_G<n>_*), no gramado vazio do noroeste da Vila (chão y -0,08), cada casa num objeto próprio
//      Bairro_Vila/Vila_Casas_T09/Casa_T09_<i>_G<n>. Peças NÃO são fundidas (cada uma mantém malha, materiais, colisor, LOD, flags estáticas).
//      Sem as escadas de mão (EscadaMao) e sem os ramais de fio. Porta para a avenida norte (giro 180) ou para a rua oeste (giro 270).
//   2) CONCRETO: no renderer do patamar (malha Vila_Patamares_pedra.asset) troca tri_pedra_fff4e0_1_1_n por tri_concreto_ffffff_1_1_n
//      (mesmo shader Triplanar, mesma escala de 3 m, textura Texturas/concreto_cor.jpg, já usado em 42 objetos da cidade).
//      Na origem só esse renderer usa a pedra; os pedaços em Gerado/PisosCelula saem dele na regeneração e herdam o concreto.
// Rodar com o editor ABERTO, fora do Play, sem cena suja, com tools/.trava_unity/dono.txt contendo "T09":
//   Pipa Verse/T09 Platô da Vila/Simular                     (só confere e escreve simular_log.txt; não grava)
//   Pipa Verse/T09 Platô da Vila/Aplicar (só a origem)       (backup + aplica + SaveScene + NavMesh da Vila assado e medido)
//   Pipa Verse/T09 Platô da Vila/Aplicar e regenerar setores (o de cima e depois GeradorCidade.Gerar(null, false), ~25-40 min)
//   ou -executeMethod PipaVerse.EditorTools.T09PlatoVila.Aplicar | .AplicarERegenerar | .Simular
//   3) NPCs NÃO ATRAVESSAM AS CASAS: os NPCs (CerebroNpc/TarefasNpc/SorteioCalcada/VidaNpc) andam no NavMesh da Vila
//      Resources/NavMeshBairros/Vila.asset (PovoarCidade.CarregarNavMesh), assado dos COLISORES da cena por NavMeshBairros.Assar.
//      Depois de salvar a origem, o aplicador copia o Vila.asset para antes/ e roda o MESMO método: NavMeshBairros.Assar("Vila").
//      Mede antes e depois (pontos de 0,5 em 0,5 m no terreno de cada casa + 0,5 m de folga, ligados por caminho ao gramado de fora):
//      depois tem que dar 0, senão não regenera os setores. Pontos/rotas fixos (rotas_calcada, povoar_pontos_calcada, pontos de bichos,
//      fichas de NPC — 193 json de Resources, 43.988 pontos e 38.992 trechos) foram conferidos do disco por rotas_npc.py: 0 no terreno das
//      casas (+0,5 m), nada a desviar.
// Backup: antes de gravar, copia a ReeloCity.unity para tools/pedidos_2026-11-26b/t09_plato_vila/antes/ReeloCity_antes_t09_<data>.unity
//   e grava o md5 em antes/md5.txt. Desfazer = copiar a cópia de volta (com o editor fechado ou a cena fechada).
// Pode rodar de novo: se Vila_Casas_T09 já existe, as casas são puladas; se o patamar já está de concreto, a troca é pulada.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.EditorTools
{
    /// <summary>T09: casas novas no gramado vazio da Vila + patamar de concreto, gravados só na cena de origem (ver cabeçalho).</summary>
    public static class T09PlatoVila
    {
        const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
        const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26b/t09_plato_vila/";
        const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
        const string MAT_PEDRA = "Assets/PipaVerse/Materiais/tri_pedra_fff4e0_1_1_n.mat";
        const string MAT_CONCRETO = "Assets/PipaVerse/Materiais/tri_concreto_ffffff_1_1_n.mat";
        const string MALHA_PATAMAR = "Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Patamares_pedra.asset";
        const string VILA = "ReeloCityBairros/Bairro_Vila";
        const string GRUPO_NOVO = "Vila_Casas_T09";
        const string NAV_VILA = "Assets/PipaVerse/Resources/NavMeshBairros/Vila.asset";
        const float FOLGA_NAV = 0.5f;                                        // m em volta do terreno da casa
        static readonly Vector3 FORA = new Vector3(-70f, -0.08f, -107.5f);   // gramado livre entre a calçada da avenida norte e as casas

        /// <summary>Casa nova: cópia da casa G<see cref="g"/> (centro original cx0, cz0, base y0) levada para (x, y, z) com giro em Y (graus) em volta do centro.</summary>
        struct Casa { public int i, g; public float cx0, cz0, y0, x, y, z, giro, xmin, xmax, zmin, zmax; }

        // ---- DADOS (gerados por escolher.py; os mesmos de casas_t09.csv) ----
        static readonly Casa[] CASAS = {
            new Casa { i = 1, g = 81, cx0 = -58.261f, cz0 = 37.929f, y0 = 2.950f, x = -88.068f, y = -0.130f, z = -101.996f, giro = 180.0f, xmin = -94.200f, xmax = -81.935f, zmin = -105.700f, zmax = -98.292f },
            new Casa { i = 2, g = 89, cx0 = -32.169f, cz0 = 26.341f, y0 = 2.950f, x = -74.069f, y = -0.130f, z = -101.888f, giro = 180.0f, xmin = -80.085f, xmax = -68.052f, zmin = -105.700f, zmax = -98.075f },
            new Casa { i = 3, g = 87, cx0 = 62.045f, cz0 = 1.946f, y0 = 2.950f, x = -60.303f, y = -0.130f, z = -101.504f, giro = 180.0f, xmin = -66.202f, xmax = -54.403f, zmin = -105.700f, zmax = -97.309f },
            new Casa { i = 4, g = 78, cx0 = 34.849f, cz0 = 38.721f, y0 = 2.950f, x = -48.675f, y = -0.130f, z = -102.846f, giro = 180.0f, xmin = -52.553f, xmax = -44.796f, zmin = -105.700f, zmax = -99.992f },
            new Casa { i = 5, g = 113, cx0 = -34.737f, cz0 = 14.627f, y0 = 2.950f, x = -78.979f, y = -0.130f, z = -90.177f, giro = 180.0f, xmin = -84.700f, xmax = -73.257f, zmin = -93.709f, zmax = -86.646f },
            new Casa { i = 6, g = 105, cx0 = 43.471f, cz0 = 38.617f, y0 = 2.950f, x = -65.838f, y = -0.130f, z = -89.980f, giro = 180.0f, xmin = -71.407f, xmax = -60.269f, zmin = -93.709f, zmax = -86.252f },
            new Casa { i = 7, g = 115, cx0 = -74.462f, cz0 = 13.392f, y0 = 2.950f, x = -53.121f, y = -0.130f, z = -89.410f, giro = 180.0f, xmin = -58.419f, xmax = -47.823f, zmin = -93.709f, zmax = -85.112f },
        };

        static readonly List<string> rel = new List<string>();
        static void Log(string s) { rel.Add(s); Debug.Log("[T09] " + s); }
        static void Gravar(string nome) { try { File.WriteAllLines(DIR + nome, rel); } catch { } }

        /// <summary>Só confere (peças, materiais, patamar) e escreve simular_log.txt; não grava nada.</summary>
        [MenuItem("Pipa Verse/T09 Platô da Vila/Simular")]
        public static void Simular() { Rodar(false); Gravar("simular_log.txt"); }

        /// <summary>Backup + casas + concreto na origem e SaveScene. Os setores ficam para a regeneração.</summary>
        [MenuItem("Pipa Verse/T09 Platô da Vila/Aplicar (só a origem)")]
        public static void Aplicar() { bool ok = Rodar(true); Log(ok ? "2º PASSO: regenerar os setores — PipaVerse.EditorTools.Cidade.GeradorCidade.Gerar(null, false) (tools/ue/rs/o12f_gerar_cidade.cs)" : "não aplicado"); Gravar("aplicar_log.txt"); }

        /// <summary>Aplicar e, se deu certo e a cena foi salva, regenerar os setores com o gerador do projeto.</summary>
        [MenuItem("Pipa Verse/T09 Platô da Vila/Aplicar e regenerar setores")]
        public static void AplicarERegenerar()
        {
            bool ok = Rodar(true);
            if (ok)
            {
                Log("regenerando setores: GeradorCidade.Gerar(null, false) ...");
                Gravar("aplicar_log.txt");
                Log("gerador: " + Regenerar());
            }
            else Log("não aplicado — setores NÃO regenerados");
            Gravar("aplicar_log.txt");
        }

        /// <summary>
        /// Chama PipaVerse.EditorTools.Cidade.GeradorCidade.Gerar(null, false) — o mesmo do roteiro tools/ue/rs/o12f_gerar_cidade.cs.
        /// Por reflexão: o gerador mora no assembly de editor e este arquivo também compila fora dele (compilação a seco do Assembly-CSharp).
        /// </summary>
        static string Regenerar()
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType("PipaVerse.EditorTools.Cidade.GeradorCidade", false);
                if (t == null) continue;
                var m = t.GetMethod("Gerar", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static, null, new[] { typeof(string), typeof(bool) }, null);
                if (m == null) return "ERRO: GeradorCidade.Gerar(string, bool) não encontrado";
                return (string)m.Invoke(null, new object[] { null, false });
            }
            return "ERRO: GeradorCidade não encontrado — rodar o 2º passo à mão (tools/ue/rs/o12f_gerar_cidade.cs)";
        }

        static bool Pode(bool gravar)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Log("RECUSADO: editor em Play"); return false; }
            if (gravar && (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).Contains("T09"))) { Log("RECUSADO: tools/.trava_unity/dono.txt não contém T09"); return false; }
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) { Log("RECUSADO: cena aberta com alteração não salva: " + SceneManager.GetSceneAt(i).path); return false; }
            return true;
        }

        static bool Rodar(bool gravar)
        {
            rel.Clear();
            Log((gravar ? "APLICAR" : "SIMULAR") + " " + System.DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss") + " — " + CASAS.Length + " casas novas; patamar pedra → concreto; só em " + FONTE);
            if (!Pode(gravar)) return false;
            var pedra = AssetDatabase.LoadAssetAtPath<Material>(MAT_PEDRA);
            var concreto = AssetDatabase.LoadAssetAtPath<Material>(MAT_CONCRETO);
            if (pedra == null || concreto == null) { Log("RECUSADO: material não encontrado: " + (pedra == null ? MAT_PEDRA : MAT_CONCRETO)); return false; }
            try
            {
                if (gravar && !Copia()) return false;
                var fonte = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
                var vila = Achar(fonte, VILA);
                if (vila == null) { Log("RECUSADO: " + VILA + " não existe na origem"); return false; }
                var pecas = PecasPorCasa(vila);
                foreach (var c in CASAS)
                    if (!pecas.ContainsKey(c.g) || pecas[c.g].Count == 0) { Log("RECUSADO: casa G" + c.g + " sem peças na origem"); return false; }
                int mudou = 0;
                if (vila.Find(GRUPO_NOVO) != null) Log("casas: " + GRUPO_NOVO + " já existe — puladas");
                else
                {
                    var grupo = new GameObject(GRUPO_NOVO) { isStatic = true };
                    grupo.transform.SetParent(vila, false);
                    Undo.RegisterCreatedObjectUndo(grupo, "T09 casas");
                    foreach (var c in CASAS)
                    {
                        var casa = Montar(c, pecas[c.g], grupo.transform);
                        int cols = casa.GetComponentsInChildren<Collider>(true).Length, rs = casa.GetComponentsInChildren<Renderer>(true).Length;
                        Log($"casa: {casa.name} ← G{c.g}  centro ({c.x:F2}, {c.y:F2}, {c.z:F2})  giro {c.giro:F0}°  peças {casa.transform.childCount}, renderizadores {rs}, colisores {cols}");
                    }
                    mudou++;
                }
                mudou += TrocarMaterial(fonte, pedra, concreto);
                if (!gravar) { MedirNav("NavMesh atual (antes)"); EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single); Log("SIMULAR: nada gravado (origem reaberta sem salvar)"); return true; }
                if (mudou > 0)
                {
                    EditorSceneManager.MarkSceneDirty(fonte);
                    bool salvo = EditorSceneManager.SaveScene(fonte);
                    Log("origem salva=" + salvo);
                    if (!salvo) return false;
                }
                else Log("cena: já aplicada");
                return AtualizarNav(fonte);
            }
            catch (System.Exception e) { Log("ERRO: " + e); return false; }
        }

        /// <summary>
        /// NavMesh da Vila pelo método do projeto: NavMeshBairros.Assar("Vila") (por reflexão: mora no assembly de editor).
        /// Backup do Vila.asset e medição antes/depois. O Assar desliga e religa "Moradores": se a cena ficar suja, é salva de novo
        /// (o GeradorCidade.Gerar recusa cena suja).
        /// </summary>
        static bool AtualizarNav(Scene fonte)
        {
            int antes = MedirNav("NavMesh antes");
            try
            {
                Directory.CreateDirectory(DIR + "antes");
                string dst = DIR + "antes/Vila_navmesh_antes_t09_" + System.DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".asset";
                File.Copy(Path.GetFullPath(NAV_VILA), dst, true);
                Log("backup NavMesh: " + dst);
            }
            catch (System.Exception e) { Log("RECUSADO: backup do NavMesh falhou: " + e.Message); return false; }
            string r = ChamarEditor("PipaVerse.EditorTools.NavMeshBairros", "Assar", new[] { typeof(string) }, new object[] { "Vila" });
            Log("NavMeshBairros.Assar(\"Vila\"): " + r.Replace("\n", " | "));
            if (r.StartsWith("ERRO")) return false;
            if (fonte.isDirty) Log("origem salva de novo (o Assar desliga/religa Moradores) = " + EditorSceneManager.SaveScene(fonte));
            int depois = MedirNav("NavMesh depois");
            Log($"NavMesh: antes {antes} pontos atravessáveis no terreno das casas, depois {depois}");
            if (depois != 0) { Log("ERRO: o terreno das casas ainda é atravessável — setores NÃO regenerados"); return false; }
            return true;
        }

        /// <summary>
        /// Conta os pontos (grade de 0,5 m) do terreno de cada casa + <see cref="FOLGA_NAV"/> que estão no NavMesh da Vila E têm caminho
        /// completo até o gramado de fora (<see cref="FORA"/>): é por onde um NPC atravessaria. Ilha fechada dentro das paredes (chão sem
        /// piso, igual às casas originais) é só informada. Carrega o Vila.asset no editor só para medir e tira em seguida
        /// (os NavMeshSurface da cena saem durante a medição e voltam).
        /// </summary>
        static int MedirNav(string rotulo)
        {
            var dados = AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(NAV_VILA);
            if (dados == null) { Log(rotulo + ": " + NAV_VILA + " não existe"); return -1; }
            var superficies = Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var sf in superficies) sf.RemoveData();
            var inst = UnityEngine.AI.NavMesh.AddNavMeshData(dados);
            int total = 0, ilha = 0;
            try
            {
                if (!UnityEngine.AI.NavMesh.SamplePosition(FORA, out var hf, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) { Log(rotulo + ": AVISO — o gramado de fora " + FORA + " não está no NavMesh"); return -1; }
                var caminho = new UnityEngine.AI.NavMeshPath();
                foreach (var c in CASAS)
                {
                    int n = 0, ni = 0;
                    for (float x = c.xmin - FOLGA_NAV; x <= c.xmax + FOLGA_NAV + 1e-3f; x += 0.5f)
                        for (float z = c.zmin - FOLGA_NAV; z <= c.zmax + FOLGA_NAV + 1e-3f; z += 0.5f)
                        {
                            var p = new Vector3(x, c.y + 0.05f, z);
                            if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 0.3f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                            if (Mathf.Abs(h.position.y - p.y) > 0.5f || new Vector2(h.position.x - x, h.position.z - z).magnitude > 0.2f) continue;
                            if (UnityEngine.AI.NavMesh.CalculatePath(hf.position, h.position, UnityEngine.AI.NavMesh.AllAreas, caminho) && caminho.status == UnityEngine.AI.NavMeshPathStatus.PathComplete)
                            {
                                // 26/11 (coordenador): o chão encostado na parede, sob o beiral e na porta é chão de verdade. Só conta como
                                // "atravessável" se o corpo de um NPC parado no ponto (cápsula r 0,25 m, de 0,3 a 1,6 m) entra num colisor da casa.
                                // Antes de a casa existir (medição "antes"), vale o critério antigo: todo ponto andável ligado ao lado de fora.
                                var casaGo = GameObject.Find(NomeCasa(c));
                                if (casaGo == null) n++;
                                else
                                {
                                    var pa = h.position + Vector3.up * 0.55f; var pb = h.position + Vector3.up * 1.35f;
                                    foreach (var k in Physics.OverlapCapsule(pa, pb, 0.25f, ~0, QueryTriggerInteraction.Ignore))
                                        if (k.transform.IsChildOf(casaGo.transform)) { n++; break; }
                                }
                            }
                            else ni++;
                        }
                    total += n; ilha += ni;
                    Log($"{rotulo}: {NomeCasa(c)}: {n} pontos andáveis ligados ao lado de fora, {ni} em ilha fechada");
                }
            }
            finally
            {
                UnityEngine.AI.NavMesh.RemoveNavMeshData(inst);
                foreach (var sf in superficies) if (sf != null) sf.AddData();
            }
            Log($"{rotulo}: TOTAL {total} pontos do terreno das {CASAS.Length} casas (+{FOLGA_NAV} m) atravessáveis; {ilha} em ilha fechada (sem passagem)");
            return total;
        }

        /// <summary>Chama um método estático de editor por reflexão (o arquivo também compila fora do assembly de editor).</summary>
        static string ChamarEditor(string tipo, string metodo, System.Type[] tipos, object[] args)
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(tipo, false); if (t == null) continue;
                var m = t.GetMethod(metodo, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static, null, tipos, null);
                if (m == null) return "ERRO: " + tipo + "." + metodo + " não encontrado";
                return (string)m.Invoke(null, args);
            }
            return "ERRO: " + tipo + " não encontrado";
        }

        static string NomeCasa(Casa c) => "Casa_T09_" + c.i + "_G" + c.g;

        static Transform Achar(Scene cena, string caminho)
        {
            var p = caminho.Split('/');
            foreach (var r in cena.GetRootGameObjects())
            {
                if (r.name != p[0]) continue;
                Transform t = r.transform;
                for (int i = 1; i < p.Length && t != null; i++) t = t.Find(p[i]);
                if (t != null) return t;
            }
            return null;
        }

        /// <summary>Peças de cada casa G na origem: Vila_Casas/(Toldo_)Casa_G&lt;n&gt;_* (ativas, sem EscadaMao/Ramal) e Vila_Guarnicoes/Guarnicao_G&lt;n&gt;_*.</summary>
        static Dictionary<int, List<Transform>> PecasPorCasa(Transform vila)
        {
            var d = new Dictionary<int, List<Transform>>();
            var quero = new HashSet<int>(CASAS.Select(c => c.g));
            var grupos = new[] { ("Vila_Casas", new System.Text.RegularExpressions.Regex(@"^(?:Toldo_)?Casa_G(\d+)_")),
                                 ("Vila_Guarnicoes", new System.Text.RegularExpressions.Regex(@"^Guarnicao_G(\d+)_")) };
            foreach (var (nome, re) in grupos)
            {
                var t = vila.Find(nome); if (t == null) { Log("aviso: " + VILA + "/" + nome + " não existe"); continue; }
                foreach (Transform f in t)
                {
                    var m = re.Match(f.name); if (!m.Success || !f.gameObject.activeInHierarchy) continue;
                    if (f.name.Contains("EscadaMao") || f.name.Contains("Ramal")) continue;
                    int g = int.Parse(m.Groups[1].Value); if (!quero.Contains(g)) continue;
                    if (!d.ContainsKey(g)) d[g] = new List<Transform>();
                    d[g].Add(f);
                }
            }
            return d;
        }

        /// <summary>Casa nova = objeto próprio com cópias das peças. Matriz do pai = T(x,y,z)·R(giro)·T(−(cx0, y0, cz0)); cada peça guarda a sua matriz de mundo original como local.</summary>
        static GameObject Montar(Casa c, List<Transform> pecas, Transform pai)
        {
            var casa = new GameObject(NomeCasa(c)) { isStatic = true };
            casa.transform.SetParent(pai, false);
            var R = Quaternion.Euler(0f, c.giro, 0f);
            casa.transform.SetPositionAndRotation(new Vector3(c.x, c.y, c.z) - R * new Vector3(c.cx0, c.y0, c.cz0), R);
            casa.transform.localScale = Vector3.one;
            foreach (var p in pecas)
            {
                var n = Object.Instantiate(p.gameObject);
                n.name = p.name.Replace("Casa_G" + c.g + "_", "Casa_T09_" + c.i + "_").Replace("Guarnicao_G" + c.g + "_", "Guarnicao_T09_" + c.i + "_");
                n.transform.SetParent(casa.transform, false);
                n.transform.localPosition = p.position; n.transform.localRotation = p.rotation; n.transform.localScale = p.lossyScale;
                foreach (var t in n.GetComponentsInChildren<Transform>(true))
                {
                    var orig = t == n.transform ? p : p.Find(Relativo(n.transform, t));
                    if (orig != null) GameObjectUtility.SetStaticEditorFlags(t.gameObject, GameObjectUtility.GetStaticEditorFlags(orig.gameObject));
                }
            }
            return casa;
        }

        static string Relativo(Transform raiz, Transform t)
        {
            var p = new List<string>();
            for (var x = t; x != null && x != raiz; x = x.parent) p.Insert(0, x.name);
            return string.Join("/", p);
        }

        /// <summary>Troca tri_pedra por tri_concreto no renderer da malha do patamar. Outro renderer com a pedra é só relatado.</summary>
        static int TrocarMaterial(Scene cena, Material pedra, Material concreto)
        {
            int n = 0, jaConcreto = 0;
            foreach (var raiz in cena.GetRootGameObjects())
                foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mf = r.GetComponent<MeshFilter>();
                    string mp = mf != null && mf.sharedMesh != null ? AssetDatabase.GetAssetPath(mf.sharedMesh) : "";
                    var mats = r.sharedMaterials;
                    bool tem = mats.Any(m => m == pedra);
                    if (mp == MALHA_PATAMAR && !tem && mats.Any(m => m == concreto)) jaConcreto++;
                    if (!tem) continue;
                    if (mp != MALHA_PATAMAR) { Log($"concreto: {r.name} usa a pedra mas não é o patamar ({mp}) — não mexido"); continue; }
                    for (int i = 0; i < mats.Length; i++) if (mats[i] == pedra) mats[i] = concreto;
                    Undo.RecordObject(r, "T09 concreto"); r.sharedMaterials = mats; EditorUtility.SetDirty(r); n++;
                    Log("concreto: " + r.name + " (" + mp + ") " + pedra.name + " → " + concreto.name);
                }
            if (n == 0) Log(jaConcreto > 0 ? "concreto: patamar já está de concreto — pulado" : "AVISO: renderer do patamar com a pedra não encontrado");
            return n;
        }

        /// <summary>Cópia datada da origem em antes/ + md5 (antes de gravar).</summary>
        static bool Copia()
        {
            try
            {
                Directory.CreateDirectory(DIR + "antes");
                string dst = DIR + "antes/ReeloCity_antes_t09_" + System.DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".unity";
                File.Copy(Path.GetFullPath(FONTE), dst, true);
                string md5;
                using (var h = System.Security.Cryptography.MD5.Create()) using (var f = File.OpenRead(dst))
                    md5 = System.BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
                File.AppendAllText(DIR + "antes/md5.txt", md5 + "  " + dst + "  (cópia de " + FONTE + " feita pelo aplicador)\n");
                Log("backup: " + dst + " md5 " + md5);
                return true;
            }
            catch (System.Exception e) { Log("RECUSADO: backup falhou: " + e.Message); return false; }
        }
    }
}
#endif
