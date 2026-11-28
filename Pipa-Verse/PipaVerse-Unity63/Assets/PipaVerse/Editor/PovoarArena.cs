using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// 03/11/2026 (Eduardo, vídeos "Arena" e "NPCs"): povoa a praça amarela vazia ao lado do estádio (Bairro_Arena) e o Campão da
    /// Praça do Vento. Arena: 4 barracas de comida (cópias das barracas da cena, nome "Barraca_arena_*" → LugaresCidade/AgendaNpc
    /// mandam moradores comprar) com vendedor, chafariz de chão com jatos d'água e 4 crianças brincando, 1 família de piquenique,
    /// 1 pessoa com cachorro e 1 criança com cachorro. Praça do Vento: 2 famílias de piquenique, 2 pessoas com cachorro, 1 criança
    /// com cachorro. Gente = marcadores PontoPovoar (vira morador no Play, PovoarArenaRuntime). Tudo no chão por raio; cada peça só
    /// entra onde a caixa dela fica livre de colisor. Refazível: apaga a raiz "PovoarArena" e monta de novo.
    /// </summary>
    public static class PovoarArena
    {
        const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
        const string RAIZ = "PovoarArena";
        static readonly Vector3 ARENA = new Vector3(371f, 0f, 30f);
        static readonly Vector3 PRACA_VENTO = new Vector3(775f, 0f, 36f);
        static StringBuilder log;
        static Transform raiz;
        static readonly List<Vector3> ocupados = new List<Vector3>();
        /// <summary>Na Arena a grama da cidade (fora dos muros) não conta como praça.</summary>
        static bool semGrama;

        [MenuItem("Pipa Verse/Povoar arena e praça")]
        public static void Menu() { Debug.Log(Executar()); }

        public static string Executar()
        {
            if (EditorApplication.isPlaying) return "ERRO: em Play";
            var cena = EditorSceneManager.GetActiveScene();
            if (cena.path != CENA) cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Single);
            log = new StringBuilder(); ocupados.Clear();
            var velha = GameObject.Find(RAIZ); if (velha != null) Object.DestroyImmediate(velha);
            Physics.SyncTransforms();
            raiz = new GameObject(RAIZ).transform;

            // ---------------- praça amarela da Arena: o ponto mais aberto (maior folga até qualquer obstáculo)
            semGrama = true;
            if (!MaisAberto(ARENA, 190f, 4f, out var centro, out var folga, out string chao)) return "ERRO: não achei a praça aberta da Arena";
            log.AppendLine($"praça da Arena: centro {centro:F1}, folga {folga:F0} m, chão '{chao}'");
            var gArena = Grupo("Arena");
            Chafariz(centro, gArena);
            Barracas(centro, Mathf.Clamp(folga * 0.7f, 12f, 22f), gArena);
            Piquenique(Perto(centro, 14f, Mathf.Min(folga, 26f), 3.2f), gArena, 0);
            ComCao(centro, gArena, "Moradora alegre", "Moradora com o cachorro (Arena)", "corgi", 1);
            ComCao(centro, gArena, "Adolescente do campinho", "Menino com o cachorro (Arena)", "pug", 2);

            // ---------------- Campão da Praça do Vento (vídeo NPCs): piquenique e cães longe da fileira das pipas (centro)
            semGrama = false;
            var gVento = Grupo("PracaDoVento");
            if (MaisAberto(PRACA_VENTO, 70f, 3f, out var cv, out var fv, out var chv))
            {
                log.AppendLine($"Campão: centro {cv:F1}, folga {fv:F0} m, chão '{chv}'");
                for (int i = 0; i < 2; i++) Piquenique(Perto(cv, 18f, 40f, 3.2f), gVento, i + 1);
                ComCao(cv, gVento, "Malandro da praça", "Moço com o cachorro (Praça do Vento)", "germanshepherd", 1);
                ComCao(cv, gVento, "Seu Zé (idoso)", "Senhor com o cachorro (Praça do Vento)", "cur", 1);
                ComCao(cv, gVento, "Adolescente do campinho", "Menina com o cachorro (Praça do Vento)", "chihuahua", 2);
            }
            else log.AppendLine("Campão: sem lugar aberto (pulei)");

            EditorSceneManager.MarkSceneDirty(cena);
            bool salvo = EditorSceneManager.SaveScene(cena);
            log.AppendLine($"marcadores {raiz.GetComponentsInChildren<PontoPovoar>().Length}, cena salva: {salvo}");
            return log.ToString();
        }

        static Transform Grupo(string n) { var g = new GameObject(n).transform; g.SetParent(raiz, false); return g; }

        // ------------------------------------------------------------------ chão e espaço livre
        static bool Chao(Vector3 p, out RaycastHit h)
        {
            if (!Physics.Raycast(new Vector3(p.x, p.y + 60f, p.z), Vector3.down, out h, 140f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;
            var n = h.collider.name.ToLowerInvariant();
            if (h.normal.y < 0.97f) return false;
            if (n.Contains("asfalt") || n.StartsWith("rua") || n.Contains("calc") || n.Contains("tracejado") || n.Contains("campo_grama") || n.Contains("agua") || n.Contains("lago") || (semGrama && n.Contains("grama"))) return false;
            return true;
        }

        /// <summary>Livre: chão plano e nenhum colisor numa caixa de meia-largura r de 0,15 a altura m acima do chão.</summary>
        static bool Livre(Vector3 p, float r, float altura, out Vector3 noChao)
        {
            noChao = p;
            if (!Chao(p, out var h)) return false;
            noChao = h.point;
            for (int i = 0; i < 4; i++)
            {
                var q = h.point + new Vector3(i % 2 == 0 ? -r : r, 0f, i < 2 ? -r : r);
                if (!Chao(q + Vector3.up * 0.5f, out var hq) || Mathf.Abs(hq.point.y - h.point.y) > 0.12f) return false;
            }
            var meio = h.point + Vector3.up * (0.15f + altura * 0.5f);
            if (Physics.CheckBox(meio, new Vector3(r, altura * 0.5f, r), Quaternion.identity, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;
            foreach (var o in ocupados) if ((o - h.point).sqrMagnitude < (r + 1.2f) * (r + 1.2f)) return false;
            return true;
        }

        /// <summary>Grade em volta de c (meia-largura m, passo s): a célula livre com mais folga até a primeira célula ocupada.</summary>
        static bool MaisAberto(Vector3 c, float meia, float s, out Vector3 melhor, out float folga, out string nomeChao)
        {
            int n = Mathf.CeilToInt(meia * 2f / s);
            var livre = new bool[n, n]; var pos = new Vector3[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                var p = c + new Vector3(-meia + i * s, 0f, -meia + j * s);
                livre[i, j] = Livre(p, 1.5f, 2.4f, out pos[i, j]);
            }
            // distância (em células) até a ocupada mais perto — duas passadas (chamfer)
            var d = new float[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) d[i, j] = livre[i, j] ? 1e6f : 0f;
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                if (i == 0 || j == 0) { if (livre[i, j]) d[i, j] = Mathf.Min(d[i, j], 1f); continue; }
                d[i, j] = Mathf.Min(d[i, j], Mathf.Min(d[i - 1, j] + 1f, Mathf.Min(d[i, j - 1] + 1f, d[i - 1, j - 1] + 1.414f)));
            }
            for (int i = n - 1; i >= 0; i--) for (int j = n - 1; j >= 0; j--)
            {
                if (i == n - 1 || j == n - 1) { if (livre[i, j]) d[i, j] = Mathf.Min(d[i, j], 1f); continue; }
                d[i, j] = Mathf.Min(d[i, j], Mathf.Min(d[i + 1, j] + 1f, Mathf.Min(d[i, j + 1] + 1f, d[i + 1, j + 1] + 1.414f)));
            }
            int bi = -1, bj = -1; float bd = 0f;
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (d[i, j] > bd) { bd = d[i, j]; bi = i; bj = j; }
            melhor = bi >= 0 ? pos[bi, bj] : c; folga = bd * s; nomeChao = "";
            if (bi < 0 || folga < 10f) return false;
            if (Chao(melhor, out var hc)) nomeChao = hc.collider.name + " / " + (hc.collider.GetComponent<Renderer>()?.sharedMaterial?.name ?? "?");
            return true;
        }

        /// <summary>Ponto livre a dMin..dMax de c (sorteio fixo), com raio r livre.</summary>
        static Vector3 Perto(Vector3 c, float dMin, float dMax, float r)
        {
            var rnd = new System.Random(Mathf.RoundToInt(c.x * 7 + c.z * 13) + ocupados.Count * 31);
            for (int k = 0; k < 300; k++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = dMin + (float)rnd.NextDouble() * (dMax - dMin);
                if (Livre(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d, r, 2.2f, out var q)) return q;
            }
            return new Vector3(float.NaN, 0, 0);
        }

        // ------------------------------------------------------------------ gente (marcadores)
        static PontoPovoar Pessoa(Transform pai, string baseNome, string nome, Vector3 p, Vector3 olhar, string espera = "", string kind = "parado")
        {
            var go = new GameObject("Ponto_" + nome);
            go.transform.SetParent(pai, false);
            olhar.y = 0f;
            go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(olhar.sqrMagnitude > 1e-4f ? olhar.normalized : Vector3.forward));
            var pt = go.AddComponent<PontoPovoar>();
            pt.baseNome = baseNome; pt.nome = nome; pt.espera = espera; pt.kind = kind;
            return pt;
        }

        static bool PessoaLivre(Vector3 p) =>
            !Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.6f, 0.28f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);

        // ------------------------------------------------------------------ chafariz de chão + crianças
        static void Chafariz(Vector3 c, Transform pai)
        {
            var g = new GameObject("Chafariz_chao").transform; g.SetParent(pai, false); g.position = c;
            ocupados.Add(c);
            // piso molhado: disco fino de água (sem colisor), 3 cm acima do chão
            var disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(disco.GetComponent<Collider>());
            disco.name = "Chafariz_piso_molhado"; disco.transform.SetParent(g, false);
            disco.transform.localPosition = new Vector3(0f, 0.03f, 0f); disco.transform.localScale = new Vector3(7f, 0.005f, 7f);
            var agua = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Agua_lago_real.mat");
            if (agua != null) disco.GetComponent<MeshRenderer>().sharedMaterial = agua;
            disco.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var gota = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Resources/Clima/GotaChuva.mat");
            // 7 jatos: um no meio (alto) e 6 em anel (raio 2,2 m)
            for (int i = 0; i < 7; i++)
            {
                var j = new GameObject("Jato_" + i);
                j.transform.SetParent(g, false);
                float a = i * Mathf.PI * 2f / 6f;
                j.transform.localPosition = i == 6 ? new Vector3(0f, 0.04f, 0f) : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.2f + Vector3.up * 0.04f;
                j.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                var ps = j.AddComponent<ParticleSystem>();
                var m = ps.main; m.loop = true; m.startLifetime = i == 6 ? 1.3f : 0.95f; m.startSpeed = new ParticleSystem.MinMaxCurve(i == 6 ? 6.5f : 4.6f, i == 6 ? 7.2f : 5.2f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f); m.gravityModifier = 1f; m.maxParticles = 220;
                m.startColor = new Color(0.85f, 0.93f, 1f, 0.75f); m.simulationSpace = ParticleSystemSimulationSpace.World;
                var e = ps.emission; e.rateOverTime = i == 6 ? 110f : 70f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 5f; sh.radius = 0.04f;
                var col = ps.collision; col.enabled = false;   // sem colisão de partícula (custo): a gota some ao cair (vida curta)
                var r = j.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.06f; r.lengthScale = 1.2f;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                if (gota != null) r.sharedMaterial = gota;
            }
            g.gameObject.AddComponent<ChafarizChao>();
            // 4 crianças pulando entre os jatos (clipe aprovado "amarelinha" da criança da Vila) e olhando o jato do meio
            string[] nomes = { "Criança no chafariz 1", "Criança no chafariz 2", "Criança no chafariz 3", "Criança no chafariz 4" };
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 30f) * Mathf.Deg2Rad;
                var p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.3f;
                if (!Chao(p + Vector3.up, out var h) || !PessoaLivre(h.point)) continue;
                Pessoa(pai, i % 2 == 0 ? "Criança na amarelinha 2" : "Criança na amarelinha 1", nomes[i], h.point, c - h.point, "amarelinha");
            }
            log.AppendLine($"chafariz de chão em {c:F1} (7 jatos, 4 crianças)");
        }

        // ------------------------------------------------------------------ barracas
        static readonly string[] ModelosBarraca = { "Barraca_cachorro_quente", "Barraca_bebidas", "Barraca_08", "Barraca_conserto_pipa", "Barraca_10" };
        static readonly string[] Vendedores = { "Vendedor da loja de pipas", "Vendedora da loja de roupas" };

        static Bounds? Caixa(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return null;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        static void Barracas(Vector3 c, float dist, Transform pai)
        {
            var todos = Resources.FindObjectsOfTypeAll<Transform>();
            int feitas = 0;
            for (int k = 0; k < ModelosBarraca.Length && feitas < 4; k++)
            {
                GameObject orig = null;
                foreach (var t in todos) if (t.name == ModelosBarraca[k] && t.gameObject.scene.IsValid() && !t.IsChildOf(raiz)) { orig = t.gameObject; break; }
                if (orig == null) { log.AppendLine($"  barraca '{ModelosBarraca[k]}' não existe na cena"); continue; }
                bool posta = false;
                for (int tent = 0; tent < 16 && !posta; tent++)
                {
                    // em arco num lado da praça (de frente para o chafariz), começando a −60°
                    float a = (-60f + feitas * 38f + (tent % 2 == 0 ? 1 : -1) * (tent / 2) * 9f) * Mathf.Deg2Rad;
                    var alvo = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (dist + (tent / 6) * 3f);
                    if (!Chao(alvo + Vector3.up, out var h)) continue;
                    var copia = Object.Instantiate(orig, pai);
                    copia.name = "Barraca_arena_" + (feitas + 1) + "_" + ModelosBarraca[k].Replace("Barraca_", "");
                    GameObjectUtility.SetStaticEditorFlags(copia, 0);
                    foreach (var t in copia.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    // frente da barraca = o lado comprido virado para o chafariz
                    copia.transform.rotation = Quaternion.identity;
                    var b0 = Caixa(copia); if (b0 == null) { Object.DestroyImmediate(copia); break; }
                    bool longoX = b0.Value.size.x >= b0.Value.size.z;
                    var paraCentro = c - h.point; paraCentro.y = 0f;
                    float yaw = Quaternion.LookRotation(paraCentro).eulerAngles.y;
                    copia.transform.rotation = Quaternion.Euler(0f, yaw + (longoX ? 0f : 90f), 0f);
                    copia.transform.position += h.point - new Vector3(Caixa(copia).Value.center.x, 0f, Caixa(copia).Value.center.z) - new Vector3(0f, copia.transform.position.y, 0f);
                    Physics.SyncTransforms();
                    var b = Caixa(copia).Value;
                    copia.transform.position += Vector3.up * (h.point.y - b.min.y);   // pés da barraca no chão
                    Physics.SyncTransforms();
                    b = Caixa(copia).Value;
                    // a caixa não pode encostar em nada da cena (fora a própria barraca e o chão)
                    bool bate = false;
                    foreach (var col in Physics.OverlapBox(b.center + Vector3.up * 0.1f, b.extents - new Vector3(0.05f, 0.1f, 0.05f), Quaternion.identity, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                        if (!col.transform.IsChildOf(copia.transform)) { bate = true; break; }
                    bool cantos = true;
                    foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                        if (!Chao(new Vector3(b.center.x + sx * b.extents.x, h.point.y + 0.5f, b.center.z + sz * b.extents.z), out var hq) || Mathf.Abs(hq.point.y - h.point.y) > 0.1f) cantos = false;
                    foreach (var o in ocupados) if ((o - h.point).sqrMagnitude < Mathf.Pow(b.extents.magnitude + 2f, 2)) bate = true;
                    if (bate || !cantos) { Object.DestroyImmediate(copia); continue; }
                    ocupados.Add(h.point);
                    // vendedor atrás do balcão (lado oposto ao chafariz), olhando para a praça
                    var dir = paraCentro.normalized; float fundo = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(dir.x), 0f, Mathf.Abs(dir.z))));
                    var pv = new Vector3(b.center.x, h.point.y, b.center.z) - dir * (fundo + 0.45f);
                    if (Chao(pv + Vector3.up, out var hv) && PessoaLivre(hv.point))
                        Pessoa(pai, Vendedores[feitas % 2], $"Vendedor{(feitas % 2 == 1 ? "a" : "")} da barraca {feitas + 1} (Arena)", hv.point, dir);
                    else log.AppendLine($"  vendedor da barraca {feitas + 1}: sem lugar livre atrás");
                    // freguês fixo na 1ª e na 3ª (os outros vêm pela agenda: LugaresCidade.Barraca)
                    if (feitas % 2 == 0)
                    {
                        var pf = new Vector3(b.center.x, h.point.y, b.center.z) + dir * (fundo + 1.0f) + Vector3.Cross(Vector3.up, dir) * 0.6f;
                        if (Chao(pf + Vector3.up, out var hf) && PessoaLivre(hf.point))
                            Pessoa(pai, "Rapaz bebendo refrigerante", $"Freguês da barraca {feitas + 1} (Arena)", hf.point, -dir, "beber").props.Add("lata");
                    }
                    log.AppendLine($"barraca {copia.name} em {h.point:F1}");
                    feitas++; posta = true;
                }
            }
            log.AppendLine($"{feitas} barracas");
        }

        // ------------------------------------------------------------------ piquenique
        static void Piquenique(Vector3 p, Transform pai, int idx)
        {
            if (float.IsNaN(p.x)) { log.AppendLine($"piquenique {idx + 1}: sem lugar livre"); return; }
            ocupados.Add(p);
            var g = new GameObject("Piquenique_" + (idx + 1)).transform; g.SetParent(pai, false); g.position = p;
            g.rotation = Quaternion.Euler(0f, idx * 37f + 15f, 0f);
            var toalha = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(toalha.GetComponent<Collider>());
            toalha.name = "Toalha_piquenique"; toalha.transform.SetParent(g, false);
            toalha.transform.localPosition = new Vector3(0f, 0.025f, 0f); toalha.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            toalha.transform.localScale = new Vector3(2.0f, 1.6f, 1f);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(idx % 2 == 0 ? "Assets/PipaVerse/Cenario/Vila/Comprimido/Varal_Vento/Toalha_Xadrez_compr.mat"
                                                                              : "Assets/PipaVerse/Cenario/Vila/Comprimido/Varal_Vento/Toalha_Atoalhada_compr.mat");
            if (mat != null) toalha.GetComponent<MeshRenderer>().sharedMaterial = mat;
            // 2 adultos sentados no banquinho (morador sentado da Vila: sentar/sentado/levantar aprovados) nas pontas da toalha,
            // de frente um para o outro; 2 crianças em pé brincando do lado (espera_adolescente / amarelinha)
            var f = g.forward; var l = g.right;
            var lugares = new[] { (p + f * 1.35f, -f, "Morador sentado", "sentado", "Pai no piquenique"), (p - f * 1.35f, f, "Morador sentado", "sentado", "Mãe no piquenique"),
                                  (p + l * 1.6f, -l, "Adolescente do campinho", "", "Filho no piquenique"), (p - l * 1.7f + f * 0.4f, l, "Criança na amarelinha 2", "amarelinha", "Filha no piquenique") };
            int n = 0;
            foreach (var (q, olhar, bas, esp, nome) in lugares)
            {
                if (!Chao(q + Vector3.up, out var h) || !PessoaLivre(h.point)) continue;
                var pt = Pessoa(g, bas, $"{nome} {idx + 1}", h.point, olhar, esp);
                if (bas == "Morador sentado") pt.props.Add("banquinho");
                n++;
            }
            log.AppendLine($"piquenique {idx + 1} em {p:F1}: toalha + {n} pessoas");
        }

        // ------------------------------------------------------------------ gente com cachorro
        static void ComCao(Vector3 c, Transform pai, string baseNome, string nome, string raca, int modo)
        {
            var p = Perto(c, modo == 1 ? 10f : 8f, modo == 1 ? 30f : 22f, 2.4f);
            if (float.IsNaN(p.x)) { log.AppendLine($"{nome}: sem lugar"); return; }
            ocupados.Add(p);
            var pt = Pessoa(pai, baseNome, nome, p, c - p, modo == 1 ? "" : (baseNome.StartsWith("Criança") ? "amarelinha" : ""), modo == 1 ? "pedestre" : "parado");
            pt.caoRaca = raca; pt.caoModo = modo;
            if (modo == 1)
            {
                // volta de passeio: quadrado de 9 m em volta do ponto, só com cantos livres
                pt.velocidade = 1.0f;
                for (int i = 0; i < 4; i++)
                {
                    float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                    var q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 6.4f;
                    if (Chao(q + Vector3.up, out var h) && PessoaLivre(h.point)) pt.rota.Add(h.point);
                }
                if (pt.rota.Count < 2) { pt.kind = "parado"; pt.rota.Clear(); }
            }
            log.AppendLine($"{nome} + {raca} em {p:F1} ({(pt.kind == "pedestre" ? "passeando" : "brincando")})");
        }
    }
}
