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
    const string MODO = "listar";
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

            if (acao == "fica") { nFica++; if (m != null) { malhasDepois.Add(m); triDepois += tri; } }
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

        File.WriteAllText(SAIDA + "lista_" + MODO + ".tsv", linhas.ToString(), new UTF8Encoding(false));
        long triMalhasDistAntes = malhasAntes.Sum(x => (long)(cache.TryGetValue(x, out var i) && i.ok ? i.tri : 0));
        long triMalhasDistDepois = malhasDepois.Sum(x => (long)(cache.TryGetValue(x, out var i) && i.ok ? i.tri : 0));
        var r2 = new StringBuilder();
        r2.AppendLine($"modo={MODO} MeshColliders={todos.Count} MonoBehaviours lidos={nMb} ({sw.ElapsedMilliseconds} ms)");
        r2.AppendLine($"box={nBox} (das quais {nBoxes} caixas em objetos de várias peças) remover={nRemov} fica={nFica} falhas={falhas} -> MeshColliders depois={nFica}");
        r2.AppendLine($"tri de colisão (por uso) antes={triAntes:N0} depois={triDepois:N0}");
        r2.AppendLine($"malhas distintas de colisão antes={malhasAntes.Count} ({triMalhasDistAntes:N0} tri)  depois={malhasDepois.Count} ({triMalhasDistDepois:N0} tri)");
        r2.AppendLine("por motivo:"); foreach (var kv in porMotivo.OrderByDescending(x => x.Value)) r2.AppendLine($"  {kv.Value,6}  {kv.Key}");
        r2.AppendLine("trocados por categoria (box / removidos / tri):"); foreach (var kv in porCat.OrderByDescending(x => x.Value[2])) r2.AppendLine($"  {kv.Key,-12} {kv.Value[0],6} {kv.Value[1],6} {kv.Value[2],11:N0}");
        if (MODO == "aplicar" && falhas == 0) { EditorSceneManager.MarkSceneDirty(cena); r2.AppendLine("gravou=" + EditorSceneManager.SaveScene(cena)); }
        File.WriteAllText(SAIDA + "resumo_" + MODO + ".txt", r2.ToString(), new UTF8Encoding(false));
        if (voltar != null && !cena.isDirty) { EditorSceneManager.OpenScene(voltar, OpenSceneMode.Single); r2.AppendLine("reaberta " + voltar); }
        else if (voltar != null) r2.AppendLine("ATENÇÃO: ReeloCity ficou aberta (suja) — não reabri " + voltar);
        return r2.ToString();
    }
}
