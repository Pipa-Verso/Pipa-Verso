// 12/11/2026 (agente o12a, tarefa O12A — colisores): troca MeshColliders que não precisam de forma exata por BoxCollider
// com o tamanho dos bounds da malha (no mesmo GameObject: nome, camada e material físico iguais), e tira os MeshColliders
// repetidos (LOD1+ quando o LOD0 já tem colisor; mesma malha duas vezes no mesmo objeto). NADA visual muda.
// MODO = "listar" só mede e grava a lista; "aplicar" troca e grava a cena (fora do Play, com a trava).
// Fica de fora (forma exata mantida): trigger, convexo, com Rigidbody acima, com script (no objeto, acima ou abaixo),
// referenciado por campo de script, procurado por nome nos scripts, objeto de rua da TabelaObjetosRua (a fratura lê a malha
// do MeshCollider), chão/rua/calçada/rampa/escada/telhado/laje/terreno/interior de loja, malha com piso (área virada para
// cima abaixo do topo — o box levantaria o piso), malha em L/diagonal (o box encheria vazio onde se anda), escala negativa.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement;

public static class Script
{
    // MODO vem de o12a/modo.txt ("listar", "simplificar" ou "aplicar"); sem o arquivo = "listar"
    static readonly string MODO = File.Exists("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12a/modo.txt") ? File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12a/modo.txt").Trim() : "listar";
    const int TRI_SIMP = 5000;           // malha que fica com a forma e tem pelo menos isto: tenta a colisão simplificada
    // LEI 02/12/2026 (lote 01/12, item 03): CHÃO NUNCA É SIMPLIFICADO PARA COLISÃO. A simplificação de 13/11 abriu 6,25 m² no
    // patamar da Vila (Pracinha) e o jogador caiu 6 m. "chão/anda" saiu daqui e Elegivel() recusa de vez qualquer motivo de chão.
    static readonly string[] SIMP_SIM = { "tem piso", "forma vazada", "volume com topo", "grande/plataforma", "perto de escada", "folhagem", "escala negativa", "inclinado" };
    static bool Elegivel(string motivo) { if (motivo.StartsWith("chão/anda")) return false; foreach (var x in SIMP_SIM) if (motivo.StartsWith(x)) return true; return false; }
    const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12a/";
    const int TRI_MIN = 24;              // abaixo disto o ganho é nada: deixa como está

    static readonly string[] PISA = { "chao", "chão", "piso", "rua", "calcad", "calçad", "rampa", "escada", "degrau", "telhad",
        "telha", "laje", "terreno", "terrain", "ground", "floor", "road", "street", "stair", "step", "roof", "deck", "plataforma",
        "ponte", "passarela", "quadra", "campo", "gramado", "grama", "lago", "margem", "meio_fio", "meiofio", "meio-fio", "sarjeta",
        "asfalt", "viela", "beco", "pista", "caminho", "trilha", "passeio", "cobertura", "marquise", "sacada", "varanda", "terraco",
        "terraço", "mezanino", "palco", "arquibancada", "banco_praca", "estrada", "avenida", "alameda", "faixa", "tracejado",
        "preenchimento", "frestas", "malhaviaria", "ln_r1", "agua", "água", "water", "praia", "areia", "barranco", "morro", "encosta",
        "muro", "mureta", "corrimao", "corrimão", "guarda", "parapeito", "escalar", "elevador", "porta", "portao", "portão", "vidro",
        "glass", "crate", "caixote", "engradado", "colis", "collider", "nav", "bmx", "skate", "interior", "loja", "shop", "barbearia",
        "bicicletaria", "balcao", "balcão", "prateleira", "vitrine" };
    static readonly string[] FORTES = { "malhaviaria", "meiofio", "meio_fio", "patamar", "calcada", "calçada", "escada", "terreno", "rampa",
        "ponte", "passarela", "telhado", "laje_", "plataforma", "_chao", "chao_", "piso", "guarda_corpo", "guarda-corpo" };
    static readonly HashSet<string> NOMES_SCRIPTS = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        "assento","balcao","Bia","BMX_Azul_inicio","BMX_Lilas_campinho","Cabresto","Cachorro_Mandado","cadeira_barbeiro","Campinho_Interior",
        "Cap1_PistasVento","ChaoIrregular","chao","DegrausPedra","Digo","Empinador_Marreco","EscadasLaje","EscadasLaterais","EscadasPredios",
        "FaunaCidade","Hall_corpo","Interior_casa","Interior_prologo_adulto","Lojas_Rodas","letreiro","Oficina_Quintal_G125","Panorama",
        "papel","parede_fundo","PlacasTransito_GTA4","porta","prateleira_dir","prateleira_esq","Quadra_piso_tabelas","Rival","Skate_BMX_Azul_inicio",
        "Skates","Trave_1","Trave_2","Vasos","vendedor","crate_1","crate_1_crate_1","ColisorNav","Collider_Frente_Vidro","FlorestaColisores",
        "Oficina_Quintal_G125","quiosque_praca_corpo","Praca_redonda_poste","T15_caixote_laje","colisao" };

    class Info { public float[] proj = new float[3]; public float[] pisoAbaixo = new float[6]; public Vector3 min, max; public int tri; public bool ok; public List<Bounds> blocos; }
    static readonly Dictionary<Mesh, Info> cache = new Dictionary<Mesh, Info>();

    static Info Medir(Mesh m)
    {
        if (cache.TryGetValue(m, out var inf)) return inf;
        inf = new Info(); cache[m] = inf;
        try
        {
            var b = m.bounds; inf.min = b.min; inf.max = b.max;
            using (var arr = Mesh.AcquireReadOnlyMeshData(m))
            {
                var d = arr[0];
                var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp);
                d.GetVertices(v);
                List<int> todosIdx = m.GetIndexCount(0) < 450000 && d.vertexCount < 400000 ? new List<int>() : null;
                for (int s = 0; s < d.subMeshCount; s++)
                {
                    var sm = d.GetSubMesh(s);
                    if (sm.topology != MeshTopology.Triangles) continue;
                    var idx = new Unity.Collections.NativeArray<int>(sm.indexCount, Unity.Collections.Allocator.Temp);
                    d.GetIndices(idx, s);
                    for (int i = 0; i + 2 < idx.Length; i += 3)
                    {
                        var a = v[idx[i]]; var c1 = v[idx[i + 1]]; var c2 = v[idx[i + 2]];
                        var n = Vector3.Cross(c1 - a, c2 - a) * 0.5f;      // área × normal
                        inf.proj[0] += Mathf.Abs(n.x); inf.proj[1] += Mathf.Abs(n.y); inf.proj[2] += Mathf.Abs(n.z);
                        float ar = n.magnitude; if (ar < 1e-9f) continue;
                        // piso abaixo do topo, para cada eixo que pode ser o "para cima" (+x,-x,+y,-y,+z,-z)
                        for (int k = 0; k < 3; k++)
                        {
                            float nk = n[k] / ar; float cen = (a[k] + c1[k] + c2[k]) / 3f;
                            if (nk > 0.7f && cen < inf.max[k] - 0.15f) inf.pisoAbaixo[k * 2] += n[k];
                            if (nk < -0.7f && cen > inf.min[k] + 0.15f) inf.pisoAbaixo[k * 2 + 1] += -n[k];
                        }
                        inf.tri++;
                        if (todosIdx != null) { todosIdx.Add(idx[i]); todosIdx.Add(idx[i + 1]); todosIdx.Add(idx[i + 2]); }
                    }
                    idx.Dispose();
                }
                if (todosIdx != null) inf.blocos = Blocos(v, todosIdx);
                v.Dispose();
            }
            inf.ok = true;
        }
        catch (Exception) { inf.ok = false; }
        return inf;
    }

    // "poucos boxes": peças soltas da malha (vértices na mesma posição = ligados), juntando as que se encostam (2 cm).
    // Devolve null se der mais de MAX_BLOCOS.
    const int MAX_BLOCOS = 16;
    static List<Bounds> Blocos(Unity.Collections.NativeArray<Vector3> v, List<int> idx)
    {
        int n = v.Length; var pai = new int[n]; for (int i = 0; i < n; i++) pai[i] = i;
        int Raiz(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
        void Unir(int a, int b) { a = Raiz(a); b = Raiz(b); if (a != b) pai[a] = b; }
        var porPos = new Dictionary<long, int>(n);
        for (int i = 0; i < n; i++)
        {
            var p = v[i]; long k = ((long)Mathf.RoundToInt(p.x * 500f) * 73856093L) ^ ((long)Mathf.RoundToInt(p.y * 500f) * 19349663L) ^ ((long)Mathf.RoundToInt(p.z * 500f) * 83492791L);
            if (porPos.TryGetValue(k, out var j)) Unir(i, j); else porPos[k] = i;
        }
        for (int i = 0; i + 2 < idx.Count; i += 3) { Unir(idx[i], idx[i + 1]); Unir(idx[i], idx[i + 2]); }
        var caixas = new Dictionary<int, Bounds>();
        foreach (var vi in idx) { int r = Raiz(vi); if (caixas.TryGetValue(r, out var b)) { b.Encapsulate(v[vi]); caixas[r] = b; } else caixas[r] = new Bounds(v[vi], Vector3.zero); if (caixas.Count > 600) return null; }
        var l = caixas.Values.ToList();
        bool mudou = true;
        while (mudou)
        {
            mudou = false;
            for (int i = 0; i < l.Count && !mudou; i++)
                for (int j = i + 1; j < l.Count; j++)
                {
                    var a = l[i]; a.Expand(0.04f);
                    if (a.Intersects(l[j])) { var c = l[i]; c.Encapsulate(l[j]); l[i] = c; l.RemoveAt(j); mudou = true; break; }
                }
            if (l.Count > 400 && !mudou) return null;
        }
        return l.Count <= MAX_BLOCOS ? l : null;
    }

    static bool Pisa(string s)
    {
        s = s.ToLowerInvariant().Replace("casanova_quadras", "").Replace("caixadagua", "caixa").Replace("caixa_dagua", "caixa").Replace("caixa_d_agua", "caixa").Replace("lajenova", "").Replace("laje_nova", "").Replace("laje nova", "").Replace("lajenova_v2", "");
        foreach (var k in PISA) if (s.Contains(k)) return true;
        return false;
    }

    static string Caminho(Transform t) { var sb = new StringBuilder(t.name); for (var p = t.parent; p != null; p = p.parent) sb.Insert(0, p.name + "/"); return sb.ToString(); }

    static string Categoria(string cam)
    {
        var c = cam.ToLowerInvariant();
        if (c.Contains("frentespedra") || c.Contains("fachada") || c.Contains("floreira")) return "fachada";
        if (c.Contains("fer_forg") || c.Contains("ferro") || c.Contains("grade") || c.Contains("cerca") || c.Contains("alambrado")) return "grade/ferro";
        if (c.Contains("poste") || c.Contains("fio") || c.Contains("fiacao") || c.Contains("redeeletrica")) return "poste/fio";
        if (c.Contains("varal")) return "varal";
        if (c.Contains("estatua")) return "estatua";
        if (c.Contains("predio") || c.Contains("prédio") || c.Contains("torre")) return "predio";
        if (c.Contains("casa")) return "casa";
        if (c.Contains("arvore") || c.Contains("árvore") || c.Contains("vegeta") || c.Contains("planta") || c.Contains("vaso")) return "planta/vaso";
        return "prop";
    }

    public static string Run()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
        Scene cena = default;
        for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.name == "ReeloCity" && s.isLoaded) cena = s; }
        string voltar = null;
        if (!cena.IsValid())
        {
            var ativa = SceneManager.GetActiveScene();
            if (ativa.isDirty) return "ERRO: cena aberta (" + ativa.name + ") com mudança não gravada";
            voltar = ativa.path;
            cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
        }
        if (MODO == "aplicar" && cena.isDirty) return "ERRO: ReeloCity com mudança não gravada (de outro agente?) — não aplico por cima";
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var raizes = cena.GetRootGameObjects();
        var todos = raizes.SelectMany(r => r.GetComponentsInChildren<MeshCollider>(true)).ToList();

        // 1) objetos referenciados por campo de script (PortaAutomatica.folhaEsq etc.)
        var refs = new HashSet<int>();
        int nMb = 0;
        foreach (var mb in raizes.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
        {
            if (mb == null) continue; nMb++;
            var so = new SerializedObject(mb); var it = so.GetIterator(); bool entra = true;
            while (it.Next(entra))
            {
                entra = true;
                if (it.propertyType == SerializedPropertyType.String) { entra = false; continue; }
                if (it.isArray && it.propertyType == SerializedPropertyType.Generic && !it.arrayElementType.StartsWith("PPtr") && it.arrayElementType.Length < 12 && it.arraySize > 64) { entra = false; continue; }
                if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                var o = it.objectReferenceValue;
                if (o is Component cp) { refs.Add(cp.gameObject.GetInstanceID()); refs.Add(cp.GetInstanceID()); }
                else if (o is GameObject g) refs.Add(g.GetInstanceID());
            }
        }

        // 2) LOD: nível de cada renderer e se o LOD0 do grupo tem colisor de malha
        var nivel = new Dictionary<int, int>(); var lod0TemCol = new Dictionary<int, bool>();
        foreach (var lg in raizes.SelectMany(r => r.GetComponentsInChildren<LODGroup>(true)))
        {
            var lods = lg.GetLODs(); bool tem0 = false;
            if (lods.Length > 0) foreach (var r in lods[0].renderers) if (r != null && r.GetComponent<MeshCollider>() != null) tem0 = true;
            for (int l = 0; l < lods.Length; l++) foreach (var r in lods[l].renderers) if (r != null)
                    { var id = r.gameObject.GetInstanceID(); if (!nivel.ContainsKey(id) || nivel[id] > l) { nivel[id] = l; lod0TemCol[id] = tem0; } }
        }

        var tab = PipaVerse.GTA4.TabelaObjetosRua.Atual;
        // escadas (de agarrar, de laje, de prédio, degraus): nada perto delas vira caixa (o telhado/laje aonde levam fica exato)
        var escadas = new List<Bounds>();
        foreach (var r in raizes.SelectMany(x => x.GetComponentsInChildren<Renderer>(true)))
        {
            string n1 = r.name.ToLowerInvariant(), n2 = r.transform.parent != null ? r.transform.parent.name.ToLowerInvariant() : "";
            if (n1.Contains("escada") || n2.Contains("escada") || n1.Contains("ladder") || n1.Contains("stair") || n2.Contains("stair") || n1.Contains("degrau")) { var bb = r.bounds; bb.Expand(3f); escadas.Add(bb); }
        }
        var linhas = new StringBuilder("acao\tmotivo\tcategoria\ttri\tsize\tcaminho\tmalha\n");
        var porMotivo = new Dictionary<string, int>(); var porCat = new Dictionary<string, int[]>();
        long triAntes = 0, triDepois = 0; var malhasAntes = new HashSet<Mesh>(); var malhasDepois = new HashSet<Mesh>();
        var dec = Simplif.Ler();
        var cand = new Dictionary<string, (Mesh m, float esc, int tri)>(); var usos = new List<(MeshCollider mc, string k)>();
        var simpUsadas = new HashSet<string>(); int nSimpUsos = 0;
        int nBoxes = 0, nBox = 0, nRemov = 0, nFica = 0, falhas = 0;
        var visto = new Dictionary<string, int>();

        foreach (var mc in todos)
        {
            var go = mc.gameObject; var t = go.transform; var m = mc.sharedMesh;
            string motivo = null, acao = "fica";
            if (m == null) { motivo = "sem malha"; }
            var inf = m != null ? Medir(m) : null;
            int tri = inf != null && inf.ok ? inf.tri : 0;
            if (m != null) { malhasAntes.Add(m); triAntes += tri; }
            var cam = Caminho(t);
            var nomeLow = go.name;
            string cat = Categoria(cam);

            if (motivo == null && mc.isTrigger) motivo = "trigger";
            if (motivo == null && mc.convex) motivo = "convexo";
            if (motivo == null && go.GetComponentInParent<Rigidbody>(true) != null) motivo = "rigidbody";
            if (motivo == null && (go.GetComponentsInParent<MonoBehaviour>(true).Any(x => x != null) || go.GetComponentsInChildren<MonoBehaviour>(true).Any(x => x != null))) motivo = "script";
            if (motivo == null && (refs.Contains(go.GetInstanceID()) || refs.Contains(mc.GetInstanceID()))) motivo = "referenciado";
            if (motivo == null && (NOMES_SCRIPTS.Contains(go.name) || (t.parent != null && NOMES_SCRIPTS.Contains(t.parent.name)) || m.name.StartsWith("Combined Mesh"))) motivo = "nome em script";
            if (motivo == null) for (var p = t; p != null; p = p.parent) { var f = tab.Achar(p.name, null); if (f != null && f.Casa(p.name, Caminho(p))) { motivo = "objeto de rua"; break; } }

            // duplicado: mesma malha, mesmo objeto
            if (motivo == null || motivo == "script" || motivo == "referenciado") { }
            string chave = go.GetInstanceID() + ":" + (m != null ? m.GetInstanceID() : 0);
            bool dup = visto.ContainsKey(chave); visto[chave] = 1;

            if (motivo == null && dup) { acao = "remover"; motivo = "duplicado no objeto"; }
            if (motivo == null && nivel.TryGetValue(go.GetInstanceID(), out var lv) && lv >= 1 && lod0TemCol[go.GetInstanceID()]) { acao = "remover"; motivo = "LOD" + lv + " (LOD0 já colide)"; }
            if (motivo == null && tri < TRI_MIN) motivo = "malha pequena";
            if (motivo == null && (Pisa(go.name) || Pisa(m.name) || (t.parent != null && Pisa(t.parent.name)))) motivo = "chão/anda/escala (nome)";
            if (motivo == null && cam.ToLowerInvariant().Contains("interior")) motivo = "interior";
            if (motivo == null)
            {
                var cl = cam.ToLowerInvariant().Replace("lajenova", "").Replace("laje_nova", "");
                foreach (var k in FORTES) if (cl.Contains(k)) { motivo = "chão/anda/escala (caminho: " + k + ")"; break; }
            }
            if (motivo == null) { var nl = (go.name + "|" + m.name).ToLowerInvariant(); if (nl.Contains("leaves") || nl.Contains("leaf") || nl.Contains("folha") || nl.Contains("copa")) motivo = "folhagem"; }
            var ls = t.lossyScale;
            if (motivo == null && (ls.x <= 0 || ls.y <= 0 || ls.z <= 0)) motivo = "escala negativa";
            if (motivo == null && !inf.ok) motivo = "malha ilegível";
            Vector3 size = inf != null ? inf.max - inf.min : Vector3.zero;
            if (motivo == null)
            {
                // eixo local que aponta para cima no mundo
                int up = -1; int sinal = 1; float melhor = 0;
                for (int k = 0; k < 3; k++) { var ax = k == 0 ? t.right : k == 1 ? t.up : t.forward; float d = Vector3.Dot(ax.normalized, Vector3.up); if (Mathf.Abs(d) > melhor) { melhor = Mathf.Abs(d); up = k; sinal = d >= 0 ? 1 : -1; } }
                var sw3 = new Vector3(size.x * Mathf.Abs(ls.x), size.y * Mathf.Abs(ls.y), size.z * Mathf.Abs(ls.z));   // tamanho no mundo
                float maior = Mathf.Max(sw3.x, Mathf.Max(sw3.y, sw3.z));
                bool pequeno = maior <= 1.6f;
                if (!pequeno && melhor < 0.95f) motivo = "inclinado";
                if (motivo == null && !pequeno)
                {
                    int h1 = (up + 1) % 3, h2 = (up + 2) % 3;
                    float face(int k) { int a = (k + 1) % 3, b = (k + 2) % 3; return Mathf.Max(1e-6f, size[a] * size[b]); }
                    float cob1 = inf.proj[h1] * 0.5f / face(h1), cob2 = inf.proj[h2] * 0.5f / face(h2);
                    float esc(int a, int b) => Mathf.Abs(ls[a] * ls[b]);
                    float piso = inf.pisoAbaixo[up * 2 + (sinal > 0 ? 0 : 1)] * esc(h1, h2);
                    float topoArea = sw3[h1] * sw3[h2];
                    if (piso > Mathf.Max(1.0f, 0.08f * topoArea) && sw3[up] > 0.5f) motivo = $"tem piso abaixo do topo ({piso:F1} m²)";
                    else
                    {
                        bool fino1 = sw3[h1] <= 0.6f, fino2 = sw3[h2] <= 0.6f;
                        bool laje = sw3[up] <= 0.6f;   // placa deitada: a face de cima tem de cobrir
                        float cobUp = inf.proj[up] * 0.5f / face(up);
                        bool ok = (fino1 && cob1 >= 0.35f) || (fino2 && cob2 >= 0.35f) || (cob1 >= 0.6f && cob2 >= 0.6f) || (laje && cobUp >= 0.7f);
                        if (!ok)
                        {
                            motivo = $"forma vazada/L (cob {cob1:F2}/{cob2:F2})";
                            if (inf.blocos != null && inf.blocos.Count >= 2 && inf.blocos.All(bb => { var w = Vector3.Scale(bb.size, new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z))); return Mathf.Min(w.x, Mathf.Min(w.y, w.z)) <= 0.3f || Mathf.Max(w.x, Mathf.Max(w.y, w.z)) <= 1.6f; }))
                            { acao = "boxes"; motivo = "peças finas (" + inf.blocos.Count + " boxes)"; }
                        }
                    }
                }
                if (motivo == null && !pequeno)
                {
                    int h1 = (up + 1) % 3, h2 = (up + 2) % 3;
                    bool fino = Mathf.Min(sw3[h1], sw3[h2]) <= 0.6f;
                    if (!fino && sw3[h1] > 8f && sw3[h2] > 8f && !(Categoria(cam) == "predio" && sw3[up] > 8f)) motivo = "grande/plataforma";
                    // volume baixo (casa, quiosque, muro grosso): dá para subir no topo (escalada até 3,25 m, escadas, laje vizinha);
                    // a caixa poria o piso na altura da peça mais alta (mureta, caixa d'água) — fica exato
                    else if (!fino && Mathf.Min(sw3[h1], sw3[h2]) > 1.6f && sw3[up] < 8f) motivo = "volume com topo alcançável";
                }
                if (motivo == null || acao == "boxes")
                {
                    var wb = GeometryUtility.CalculateBounds(new[] { inf.min, inf.max, new Vector3(inf.min.x, inf.min.y, inf.max.z), new Vector3(inf.min.x, inf.max.y, inf.min.z), new Vector3(inf.max.x, inf.min.y, inf.min.z), new Vector3(inf.max.x, inf.max.y, inf.min.z), new Vector3(inf.max.x, inf.min.y, inf.max.z), new Vector3(inf.min.x, inf.max.y, inf.max.z) }, t.localToWorldMatrix);
                    foreach (var eb in escadas) if (eb.Intersects(wb)) { motivo = "perto de escada"; acao = "fica"; break; }
                }
                if (motivo == null) { acao = "box"; motivo = pequeno ? "pequeno" : "parede/caixa"; }
            }

            string chaveS = null;
            if (acao == "fica" && m != null && tri >= TRI_SIMP && Elegivel(motivo) && (chaveS = Simplif.Chave(m)) != null)
            {
                float esc = Mathf.Max(Mathf.Abs(ls.x), Mathf.Max(Mathf.Abs(ls.y), Mathf.Abs(ls.z)));
                if (!cand.TryGetValue(chaveS, out var cc) || cc.esc < esc) cand[chaveS] = (m, esc, tri);
                usos.Add((mc, chaveS));
            }
            if (acao == "fica" && chaveS != null && dec.TryGetValue(chaveS, out var dd) && dd.res == "ok")
            { nFica++; nSimpUsos++; simpUsadas.Add(chaveS); triDepois += dd.triDepois; motivo += " → simplificada " + dd.triDepois; }
            else if (acao == "fica") { nFica++; if (m != null) { malhasDepois.Add(m); triDepois += tri; } }
            else if (acao == "box") { nBox++; triDepois += 12; }
            else if (acao == "boxes") { nBox++; nBoxes += inf.blocos.Count; triDepois += 12 * inf.blocos.Count; }
            else nRemov++;
            porMotivo.TryGetValue(acao + ": " + (motivo.StartsWith("tem piso") ? "tem piso abaixo do topo" : motivo.StartsWith("forma vazada") ? "forma vazada/L" : motivo.StartsWith("peças") ? "peças finas" : motivo), out var q);
            porMotivo[acao + ": " + (motivo.StartsWith("tem piso") ? "tem piso abaixo do topo" : motivo.StartsWith("forma vazada") ? "forma vazada/L" : motivo.StartsWith("peças") ? "peças finas" : motivo)] = q + 1;
            if (acao != "fica") { if (!porCat.TryGetValue(cat, out var pc)) porCat[cat] = pc = new int[3]; pc[acao == "remover" ? 1 : 0]++; pc[2] += tri; }
            linhas.Append(acao).Append('\t').Append(motivo).Append('\t').Append(cat).Append('\t').Append(tri).Append('\t')
                  .Append($"{size.x:F2}x{size.y:F2}x{size.z:F2}").Append('\t').Append(cam).Append('\t').Append(m != null ? m.name : "-").Append('\n');

            if (MODO == "aplicar" && acao != "fica")
            {
                try
                {
                    if (acao == "boxes")
                        foreach (var bb in inf.blocos)
                        {
                            var bc = Undo.AddComponent<BoxCollider>(go);
                            bc.center = bb.center; bc.size = Vector3.Max(bb.size, Vector3.one * 0.01f);
                            bc.sharedMaterial = mc.sharedMaterial; bc.enabled = mc.enabled;
                            bc.includeLayers = mc.includeLayers; bc.excludeLayers = mc.excludeLayers; bc.layerOverridePriority = mc.layerOverridePriority;
                            bc.providesContacts = mc.providesContacts; bc.contactOffset = mc.contactOffset;
                        }
                    if (acao == "box")
                    {
                        var bc = Undo.AddComponent<BoxCollider>(go);
                        bc.center = (inf.min + inf.max) * 0.5f; bc.size = size;
                        bc.sharedMaterial = mc.sharedMaterial; bc.enabled = mc.enabled;
                        bc.includeLayers = mc.includeLayers; bc.excludeLayers = mc.excludeLayers; bc.layerOverridePriority = mc.layerOverridePriority;
                        bc.providesContacts = mc.providesContacts; bc.contactOffset = mc.contactOffset;
                    }
                    Undo.DestroyObjectImmediate(mc);
                }
                catch (Exception e) { falhas++; linhas.Append("FALHA\t" + e.Message.Replace('\n', ' ') + "\t\t\t\t" + cam + "\n"); }
            }
        }

        var rs = new StringBuilder();
        if (MODO == "simplificar")
        {
            var relogio = System.Diagnostics.Stopwatch.StartNew(); int feitas = 0, ok = 0;
            try
            {
                foreach (var kv in cand.OrderByDescending(x => x.Value.tri))
                {
                    if (dec.ContainsKey(kv.Key)) continue;
                    if (relogio.Elapsed.TotalMinutes > 8) break;
                    var d = Simplif.Fazer(kv.Value.m, kv.Key, kv.Value.esc); dec[kv.Key] = d; feitas++; if (d.res == "ok") ok++;
                }
            }
            finally { AssetDatabase.SaveAssets(); }
            rs.AppendLine($"simplificar: {feitas} malhas nesta chamada ({ok} ok, {relogio.Elapsed.TotalSeconds:F0} s); candidatas {cand.Count}, faltam {cand.Keys.Count(k => !dec.ContainsKey(k))}");
        }
        if (MODO == "aplicar")
        {
            int troc = 0, falt = 0; var aplicadas = new StringBuilder("caminho\tchave_original\tmalha_simplificada\n");
            foreach (var (mcU, k) in usos)
            {
                if (mcU == null || !dec.TryGetValue(k, out var d) || d.res != "ok") continue;
                var sm = AssetDatabase.LoadAssetAtPath<Mesh>(d.caminho);
                if (sm == null) { falt++; continue; }
                Undo.RecordObject(mcU, "o12a colisão simplificada"); mcU.sharedMesh = sm; troc++;
                aplicadas.Append(Caminho(mcU.transform)).Append('\t').Append(k).Append('\t').Append(d.caminho).Append('\n');
            }
            File.WriteAllText(SAIDA + "simplificadas_aplicadas.tsv", aplicadas.ToString(), new UTF8Encoding(false));
            rs.AppendLine($"aplicar: {troc} MeshColliders com a malha simplificada; {falt} sem o arquivo (não trocados)");
            if (falt > 0) falhas++;
        }
        {
            int ok = dec.Values.Count(d => d.res == "ok"), fic = dec.Values.Count(d => d.res != "ok");
            long a = dec.Values.Where(d => d.res == "ok").Sum(d => (long)d.triAntes), b = dec.Values.Where(d => d.res == "ok").Sum(d => (long)d.triDepois);
            rs.AppendLine($"simplificadas até agora: {ok} malhas ok ({a:N0} → {b:N0} tri), {fic} ficam como estão; candidatas {cand.Count} ({cand.Values.Sum(x => (long)x.tri):N0} tri), sem decisão {cand.Keys.Count(k => !dec.ContainsKey(k))}");
            rs.AppendLine($"usos com a simplificada: {nSimpUsos} MeshColliders, {simpUsadas.Count} malhas distintas ({simpUsadas.Sum(k => (long)dec[k].triDepois):N0} tri)");
        }
        File.WriteAllText(SAIDA + "lista_" + MODO + ".tsv", linhas.ToString(), new UTF8Encoding(false));
        long triMalhasDistAntes = malhasAntes.Sum(x => (long)(cache.TryGetValue(x, out var i) && i.ok ? i.tri : 0));
        long triMalhasDistDepois = malhasDepois.Sum(x => (long)(cache.TryGetValue(x, out var i) && i.ok ? i.tri : 0));
        var r2 = new StringBuilder();
        r2.AppendLine($"modo={MODO} MeshColliders={todos.Count} MonoBehaviours lidos={nMb} ({sw.ElapsedMilliseconds} ms)");
        r2.AppendLine($"box={nBox} (das quais {nBoxes} caixas em objetos de várias peças) remover={nRemov} fica={nFica} falhas={falhas} -> MeshColliders depois={nFica}");
        r2.AppendLine($"tri de colisão (por uso) antes={triAntes:N0} depois={triDepois:N0}");
        long simpTri = simpUsadas.Sum(k => (long)dec[k].triDepois);
        r2.AppendLine($"malhas distintas de colisão antes={malhasAntes.Count} ({triMalhasDistAntes:N0} tri)  depois={malhasDepois.Count + simpUsadas.Count} ({triMalhasDistDepois + simpTri:N0} tri; {simpUsadas.Count} delas simplificadas com {simpTri:N0})");
        r2.Append(rs);
        r2.AppendLine("por motivo:"); foreach (var kv in porMotivo.OrderByDescending(x => x.Value)) r2.AppendLine($"  {kv.Value,6}  {kv.Key}");
        r2.AppendLine("trocados por categoria (box / removidos / tri):"); foreach (var kv in porCat.OrderByDescending(x => x.Value[2])) r2.AppendLine($"  {kv.Key,-12} {kv.Value[0],6} {kv.Value[1],6} {kv.Value[2],11:N0}");
        if (MODO == "aplicar" && falhas == 0) { EditorSceneManager.MarkSceneDirty(cena); r2.AppendLine("gravou=" + EditorSceneManager.SaveScene(cena)); }
        File.WriteAllText(SAIDA + "resumo_" + MODO + ".txt", r2.ToString(), new UTF8Encoding(false));
        if (voltar != null && !cena.isDirty) { EditorSceneManager.OpenScene(voltar, OpenSceneMode.Single); r2.AppendLine("reaberta " + voltar); }
        else if (voltar != null) r2.AppendLine("ATENÇÃO: ReeloCity ficou aberta (suja) — não reabri " + voltar);
        return r2.ToString();
    }
}

// ---------------------------------------------------------------------------------------------------------------------------
// 13/11/2026 (o12a): COLISÃO SIMPLIFICADA das peças pesadas que têm de ficar com a forma (chão, lajes, prédios com piso, estátua,
// ferro vazado...). Por malha distinta: solda os vértices (0,5 mm), simplifica (UnityMeshSimplifier, bordas presas) e só aceita se
// a superfície continuar no mesmo lugar: raios paralelos aos 3 eixos numa grade fina (≤ 25 cm no mundo, ≥ 40 por lado) cruzam a
// malha original e a simplificada, e TODO cruzamento de uma tem de ter um da outra a ≤ 2 cm (no mundo). Tolerância: até 0,3% das
// amostras fora (quinas em que o raio pega/raspa) e no máximo 0,05% com diferença > 6 cm. Tenta da mais leve para a mais pesada
// (8%, 15%, 25%, 40%, 60%); se nenhuma passa, a malha fica como está. A malha nova vai para Assets/PipaVerse/Otimizado/ColisaoO12A/
// (<guid>_<localId>.asset, só posições e triângulos, não legível) e a decisão para o12a/simplificar.tsv (dá para retomar).
static class Simplif
{
    public const string PASTA = "Assets/PipaVerse/Otimizado/ColisaoO12A";
    public const string LOG = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12a/simplificar.tsv";
    static readonly float[] RAZOES = { 0.08f, 0.15f, 0.25f, 0.4f, 0.6f };
    const float TOL = 0.02f, GRANDE = 0.06f, MAX_RUIM = 0.003f, MAX_GRANDE = 0.0005f;

    public class Decisao { public string chave, res, caminho; public int triAntes, triDepois; public float razao, ruim, grande; }

    public static string Chave(Mesh m)
    {
        if (m == null || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string guid, out long lid) || string.IsNullOrEmpty(guid)) return null;
        return guid + "_" + lid;
    }

    public static Dictionary<string, Decisao> Ler()
    {
        var d = new Dictionary<string, Decisao>();
        if (!File.Exists(LOG)) return d;
        foreach (var l in File.ReadAllLines(LOG))
        {
            var c = l.Split('\t'); if (c.Length < 8 || c[0] == "chave") continue;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            d[c[0]] = new Decisao { chave = c[0], res = c[1], triAntes = int.Parse(c[2]), triDepois = int.Parse(c[3]), razao = float.Parse(c[4], ci), ruim = float.Parse(c[5], ci), grande = float.Parse(c[6], ci), caminho = c[7] };
        }
        return d;
    }

    static void Gravar(Decisao x)
    {
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        if (!File.Exists(LOG)) File.WriteAllText(LOG, "chave\tres\ttriAntes\ttriDepois\trazao\truim\tgrande\tcaminho\tnome\n", new UTF8Encoding(false));
        File.AppendAllText(LOG, $"{x.chave}\t{x.res}\t{x.triAntes}\t{x.triDepois}\t{x.razao.ToString(ci)}\t{x.ruim.ToString("F5", ci)}\t{x.grande.ToString("F5", ci)}\t{x.caminho}\n", new UTF8Encoding(false));
    }

    /// <summary>Solda e devolve posições + triângulos (todas as submalhas), sem degenerados.</summary>
    public static bool LerMalha(Mesh m, float solda, out Vector3[] pos, out int[] tris)
    {
        pos = null; tris = null;
        using (var arr = Mesh.AcquireReadOnlyMeshData(m))
        {
            var d = arr[0];
            var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(v);
            var mapa = new Dictionary<(int, int, int), int>(); var novo = new int[v.Length]; var lp = new List<Vector3>();
            float q = 1f / Mathf.Max(solda, 1e-6f);
            for (int i = 0; i < v.Length; i++)
            {
                var p = v[i]; var k = (Mathf.RoundToInt(p.x * q), Mathf.RoundToInt(p.y * q), Mathf.RoundToInt(p.z * q));
                if (!mapa.TryGetValue(k, out int j)) { j = lp.Count; lp.Add(p); mapa[k] = j; }
                novo[i] = j;
            }
            var lt = new List<int>();
            for (int s = 0; s < d.subMeshCount; s++)
            {
                var sm = d.GetSubMesh(s); if (sm.topology != MeshTopology.Triangles) continue;
                var idx = new Unity.Collections.NativeArray<int>(sm.indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(idx, s);
                for (int i = 0; i + 2 < idx.Length; i += 3)
                {
                    int a = novo[idx[i]], b = novo[idx[i + 1]], c = novo[idx[i + 2]];
                    if (a == b || b == c || a == c) continue;
                    lt.Add(a); lt.Add(b); lt.Add(c);
                }
                idx.Dispose();
            }
            v.Dispose();
            pos = lp.ToArray(); tris = lt.ToArray();
        }
        return tris.Length > 0;
    }

    /// <summary>Grade 2D de triângulos para raios paralelos ao eixo k (cruzamentos ao longo de k).</summary>
    public class Grade
    {
        int k, a, b, na, nb; float a0, b0, g; int[] ini, lista; Vector3[] p; int[] t;
        public bool ok;
        public Grade(Vector3[] pos, int[] tris, int eixo, Vector2 min, Vector2 max, float celula)
        {
            p = pos; t = tris; k = eixo; a = (k + 1) % 3; b = (k + 2) % 3; g = celula; a0 = min.x; b0 = min.y;
            na = Mathf.Max(1, Mathf.CeilToInt((max.x - min.x) / g)); nb = Mathf.Max(1, Mathf.CeilToInt((max.y - min.y) / g));
            if ((long)na * nb > 4_000_000) { g *= Mathf.Sqrt((float)((long)na * nb) / 4_000_000f); na = Mathf.Max(1, Mathf.CeilToInt((max.x - min.x) / g)); nb = Mathf.Max(1, Mathf.CeilToInt((max.y - min.y) / g)); }
            var cont = new int[na * nb + 1]; long total = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) { ini = new int[na * nb + 1]; for (int i = 0; i < na * nb; i++) ini[i + 1] = ini[i] + cont[i]; lista = new int[total]; Array.Clear(cont, 0, cont.Length); }
                for (int ti = 0; ti < t.Length / 3; ti++)
                {
                    var p0 = p[t[ti * 3]]; var p1 = p[t[ti * 3 + 1]]; var p2 = p[t[ti * 3 + 2]];
                    int ia0 = Cel(Mathf.Min(p0[a], Mathf.Min(p1[a], p2[a])) - a0, na), ia1 = Cel(Mathf.Max(p0[a], Mathf.Max(p1[a], p2[a])) - a0, na);
                    int ib0 = Cel(Mathf.Min(p0[b], Mathf.Min(p1[b], p2[b])) - b0, nb), ib1 = Cel(Mathf.Max(p0[b], Mathf.Max(p1[b], p2[b])) - b0, nb);
                    for (int x = ia0; x <= ia1; x++) for (int y = ib0; y <= ib1; y++)
                        {
                            int c = x * nb + y;
                            if (pass == 0) { cont[c]++; total++; if (total > 60_000_000) { ok = false; return; } }
                            else lista[ini[c] + cont[c]++] = ti;
                        }
                }
            }
            ok = true;
        }
        int Cel(float v, int n) => Mathf.Clamp((int)(v / g), 0, n - 1);
        public void Cruzar(float pa, float pb, List<float> saida) { Cruzar(pa, pb, saida, null); }
        public void Cruzar(float pa, float pb, List<float> saida, List<float> nk)
        {
            saida.Clear(); nk?.Clear();
            int x = (int)((pa - a0) / g), y = (int)((pb - b0) / g);
            if (x < 0 || y < 0 || x >= na || y >= nb) return;
            int c = x * nb + y;
            for (int i = ini[c]; i < ini[c + 1]; i++)
            {
                int ti = lista[i]; var p0 = p[t[ti * 3]]; var p1 = p[t[ti * 3 + 1]]; var p2 = p[t[ti * 3 + 2]];
                float x0 = p0[a], y0 = p0[b], x1 = p1[a] - x0, y1 = p1[b] - y0, x2 = p2[a] - x0, y2 = p2[b] - y0, px = pa - x0, py = pb - y0;
                float det = x1 * y2 - x2 * y1; if (Mathf.Abs(det) < 1e-12f) continue;
                float u = (px * y2 - x2 * py) / det, w = (x1 * py - px * y1) / det;
                if (u < -1e-5f || w < -1e-5f || u + w > 1f + 1e-5f) continue;
                saida.Add(p0[k] + u * (p1[k] - p0[k]) + w * (p2[k] - p0[k]));
                if (nk != null) { var n = Vector3.Cross(p1 - p0, p2 - p0); float mg = n.magnitude; nk.Add(mg > 1e-12f ? Mathf.Abs(n[k]) / mg : 0f); }
            }
        }
    }

    /// <summary>Compara as duas superfícies com raios nos 3 eixos. Devolve (fração ruim, fração grande, amostras).</summary>
    public static (float ruim, float grande, int n) Comparar(Vector3[] po, int[] to, Grade[] go, Vector3[] ps, int[] ts, Bounds bo, float escala)
    {
        float tol = TOL / escala, gra = GRANDE / escala; int n = 0, ruim = 0, grande = 0;
        var lo = new List<float>(); var ls = new List<float>(); var no = new List<float>(); var ns = new List<float>();
        for (int k = 0; k < 3; k++)
        {
            int a = (k + 1) % 3, b = (k + 2) % 3;
            float ea = bo.size[a], eb = bo.size[b];
            float s = Mathf.Min(0.25f / escala, Mathf.Max(ea, eb) / 40f); s = Mathf.Max(s, Mathf.Max(ea, eb) / 400f, 1e-4f);
            var gs = new Grade(ps, ts, k, new Vector2(bo.min[a] - 0.01f, bo.min[b] - 0.01f), new Vector2(bo.max[a] + 0.01f, bo.max[b] + 0.01f), s * 3f);
            if (!gs.ok || !go[k].ok) return (1f, 1f, 0);
            for (float pa = bo.min[a] + s * 0.37f; pa < bo.max[a]; pa += s)
                for (float pb = bo.min[b] + s * 0.61f; pb < bo.max[b]; pb += s)
                {
                    go[k].Cruzar(pa, pb, lo, no); gs.Cruzar(pa, pb, ls, ns);
                    if (lo.Count == 0 && ls.Count == 0) continue;
                    // distância medida na perpendicular da superfície (Δ ao longo do raio × |n·eixo|): raio rasante não exagera o erro;
                    // cruzamento rasante (|n·eixo| < 0,3) sem par do outro lado é quina/silhueta, não conta
                    float pior = 0f; bool ambos = lo.Count > 0 && ls.Count > 0, conta = false;
                    for (int i = 0; i < lo.Count; i++)
                    {
                        if (ls.Count == 0) { if (no[i] >= 0.3f) { pior = float.MaxValue; conta = true; } continue; }
                        float mm = float.MaxValue; foreach (var q in ls) mm = Mathf.Min(mm, Mathf.Abs(lo[i] - q));
                        pior = Mathf.Max(pior, mm * Mathf.Max(no[i], 0.05f)); conta = true;
                    }
                    for (int i = 0; i < ls.Count; i++)
                    {
                        if (lo.Count == 0) { if (ns[i] >= 0.3f) { pior = float.MaxValue; conta = true; } continue; }
                        float mm = float.MaxValue; foreach (var o in lo) mm = Mathf.Min(mm, Mathf.Abs(ls[i] - o));
                        pior = Mathf.Max(pior, mm * Mathf.Max(ns[i], 0.05f)); conta = true;
                    }
                    if (!conta) continue;
                    n++;
                    if (pior > tol) { ruim++; if (ambos && pior > gra) grande++; }
                }
        }
        return n == 0 ? (1f, 1f, 0) : ((float)ruim / n, (float)grande / n, n);
    }

    /// <summary>Tira triângulos repetidos (mesmos 3 vértices, em qualquer ordem). dupla = ≥ 30% eram repetidos.</summary>
    public static (int[] tris, bool dupla) SemRepetidas(int[] t)
    {
        var vistos = new HashSet<(int, int, int)>(); var l = new List<int>(t.Length); int rep = 0;
        for (int i = 0; i + 2 < t.Length; i += 3)
        {
            int a = t[i], b = t[i + 1], c = t[i + 2];
            int x = Math.Min(a, Math.Min(b, c)), z = Math.Max(a, Math.Max(b, c)), y = a + b + c - x - z;
            if (!vistos.Add((x, y, z))) { rep++; continue; }
            l.Add(a); l.Add(b); l.Add(c);
        }
        return (l.ToArray(), rep * 3 >= t.Length * 0.3f / 1f && rep > 0 && rep * 3.0 / t.Length >= 0.3);
    }
    public static int[] ComVerso(int[] t)
    {
        var r = new int[t.Length * 2]; Array.Copy(t, r, t.Length);
        for (int i = 0; i + 2 < t.Length; i += 3) { r[t.Length + i] = t[i]; r[t.Length + i + 1] = t[i + 2]; r[t.Length + i + 2] = t[i + 1]; }
        return r;
    }

    /// <summary>Tenta as razões da mais leve para a mais pesada; devolve a primeira que passa na comparação (ou ps = null).</summary>
    public static (Vector3[] ps, int[] ts, float razao, float ruim, float grande) Tentar(Vector3[] po, int[] to, float escala)
    {
        float ultRuim = 0, ultGrande = 0; bool falhouBase = false;
        var bo = new Bounds(po[0], Vector3.zero); foreach (var p in po) bo.Encapsulate(p);
        var go = new Grade[3];
        for (int k = 0; k < 3; k++)
        {
            int a = (k + 1) % 3, b = (k + 2) % 3; float ea = bo.size[a], eb = bo.size[b];
            float s = Mathf.Max(Mathf.Min(0.25f / escala, Mathf.Max(ea, eb) / 40f), Mathf.Max(ea, eb) / 400f, 1e-4f);
            go[k] = new Grade(po, to, k, new Vector2(bo.min[a] - 0.01f, bo.min[b] - 0.01f), new Vector2(bo.max[a] + 0.01f, bo.max[b] + 0.01f), s * 3f);
        }
        int triAntes = to.Length / 3;
        // ordem: 25%; se passou, tenta mais leve (8%, 15%); se não, mais pesado (40%, 60%) — 2 a 3 tentativas em vez de 5
        (Vector3[] ps, int[] ts, float r, float ruim, float grande)? melhor = null;
        foreach (var r in new[] { 0.25f, 0.08f, 0.15f, 0.4f, 0.6f })
        {
            if (melhor != null && r > melhor.Value.r) break;              // já tem uma que passou e esta é mais pesada
            if (r < 0.25f && falhouBase) continue;   // 25% falhou: mais leve não adianta
            var ms = new UnityMeshSimplifier.MeshSimplifier();
            ms.SimplificationOptions = new UnityMeshSimplifier.SimplificationOptions
            {
                PreserveBorderEdges = true, PreserveUVSeamEdges = false, PreserveUVFoldoverEdges = false, PreserveSurfaceCurvature = false,
                EnableSmartLink = true, VertexLinkDistance = double.Epsilon, MaxIterationCount = 100, Agressiveness = 7.0
            };
            ms.Vertices = po; ms.AddSubMeshTriangles(to);
            ms.SimplifyMesh(r);
            var ps = ms.Vertices; var ts = ms.GetSubMeshTriangles(0);
            if (ts == null || ts.Length < 3 || ts.Length / 3 > triAntes * 0.7f) continue;
            var (ruim, grande, n) = Comparar(po, to, go, ps, ts, bo, escala);
            ultRuim = ruim; ultGrande = grande;
            if (ruim > MAX_RUIM || grande > MAX_GRANDE) { if (r == 0.25f) falhouBase = true; continue; }
            if (melhor == null || r < melhor.Value.r) melhor = (ps, ts, r, ruim, grande);
            if (r == 0.08f) break;
        }
        if (melhor != null) return melhor.Value;
        return (null, null, 1f, ultRuim, ultGrande);
    }

    /// <summary>Simplifica uma malha (com a maior escala absoluta entre os usos) e grava a decisão.</summary>
    public static Decisao Fazer(Mesh m, string chave, float escala)
    {
        var x = new Decisao { chave = chave, res = "fica", caminho = "", razao = 1f, ruim = 0, grande = 0 };
        try
        {
            escala = Mathf.Max(escala, 1e-4f);
            if (!LerMalha(m, 0.0005f / escala, out var po, out var to)) { x.res = "ilegivel"; Gravar(x); return x; }
            x.triAntes = to.Length / 3; x.triDepois = x.triAntes;
            // malha "dupla" (_T14dupla: cada face também ao contrário, para colidir dos dois lados): simplifica um lado só (as faces
            // repetidas travam o simplificador) e devolve o verso no fim
            var (to1, dupla) = SemRepetidas(to);
            var (ps, ts, r, ruim, grande) = Tentar(po, to1, escala);
            if (ps != null && dupla) ts = ComVerso(ts);
            x.ruim = ruim; x.grande = grande;
            if (ps != null)
            {
                var nm = new Mesh { name = m.name + "_col_o12a", indexFormat = ps.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                nm.SetVertices(ps); nm.SetTriangles(ts, 0); nm.RecalculateBounds();
                if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Otimizado", "ColisaoO12A");
                var cam = PASTA + "/" + chave + ".asset";
                AssetDatabase.CreateAsset(nm, cam);
                var so = new SerializedObject(nm); var pr = so.FindProperty("m_IsReadable");   // não legível: sem cópia na CPU na build
                if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                EditorUtility.SetDirty(nm);
                x.res = "ok"; x.triDepois = ts.Length / 3; x.razao = r; x.caminho = cam;
            }
        }
        catch (Exception e) { x.res = "erro " + e.GetType().Name; }
        Gravar(x);
        return x;
    }
}
