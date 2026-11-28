using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Coloca na cena as escadas das lajes modeladas no Blender (tools/escadas_laje_blender.py) com colisão
    /// exata degrau a degrau, guarda-corpo com colisão, registro em Resources/escadas_novas.json e remoção dos
    /// vasos que ficariam dentro delas. Apaga as escadas de prédio do Codex.
    /// </summary>
    public static class EscadasLajeImportar
    {
        const string Pasta = "Assets/PipaVerse/Cenario/EscadasLaje";

        static Material Mat(string contem)
        {
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials) if (m != null && m.name.Contains(contem)) return m;
            return null;
        }

        [MenuItem("Pipa Verse/Escadas/Colocar escadas das lajes")]
        public static void Colocar()
        {
            var plano = JObject.Parse(File.ReadAllText("../tools/escadas_laje_plano.json"));
            var log = new System.Text.StringBuilder();
            // remove as escadas de prédio do Codex (desligadas) e a versão anterior desta
            var eb = GameObject.Find("EscadasBlender");
            int apagadas = 0;
            if (eb != null)
            {
                var lista = new List<GameObject>();
                foreach (Transform t in eb.GetComponentsInChildren<Transform>(true))
                {
                    if (t == eb.transform) continue;
                    var i = t.name.LastIndexOf('_');
                    if (i > 0 && int.TryParse(t.name.Substring(i + 1), out var id) && id >= 1467) lista.Add(t.gameObject);
                }
                foreach (var g in lista) { Object.DestroyImmediate(g); apagadas++; }
            }
            var velho = GameObject.Find("EscadasLaje"); if (velho != null) Object.DestroyImmediate(velho);
            var raiz = new GameObject("EscadasLaje") { isStatic = true };
            var mAlv = Mat("tri_reboco_e3ddd2") ?? Mat("tri_reboco"); var mPiso = Mat("tri_concreto") ?? mAlv; var mFerro = Mat("tri_metal_pintado_2a2d31") ?? Mat("metal_pintado");
            var camCol = GameObject.Find("ColisaoCamera");
            var definicoes = new JArray(); int vasos = 0;
            foreach (JObject e in plano["escadas"])
            {
                int eid = (int)e["id"]; float baseY = (float)e["base"], larg = (float)e["largura"], piso = (float)e["piso"];
                var go = new GameObject("EscadaLaje_" + eid) { isStatic = true };
                go.transform.SetParent(raiz.transform, false);
                foreach (var (nome, mat) in new[] { ("alvenaria", mAlv), ("piso", mPiso), ("ferro", mFerro) })
                {
                    var mesh = Ler($"{Pasta}/escada_{eid}_{nome}.bytes"); mesh.name = $"escada_laje_{eid}_{nome}";
                    var cam = $"{Pasta}/{mesh.name}.asset"; AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(mesh, cam);
                    var parte = new GameObject(nome) { isStatic = true }; parte.transform.SetParent(go.transform, false);
                    parte.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = parte.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
                    r.shadowCastingMode = nome == "ferro" ? ShadowCastingMode.On : ShadowCastingMode.On;
                    if (nome == "alvenaria" && camCol != null)
                    {
                        var c = new GameObject("cam_escada_" + eid) { layer = 12, isStatic = true }; c.transform.SetParent(camCol.transform, false);
                        c.AddComponent<MeshCollider>().sharedMesh = mesh;
                    }
                }
                // colisão: cada degrau é uma caixa maciça do chão até o piso; patamares; guarda-corpo no lado aberto
                var col = new GameObject("colisao") { isStatic = true }; col.transform.SetParent(go.transform, false);
                var segs = (JArray)e["segmentos"];
                for (int k = 0; k < segs.Count; k++)
                {
                    var s = (JObject)segs[k];
                    var a = new Vector3((float)s["ax"], (float)s["ay"], (float)s["az"]);
                    var d = new Vector3((float)s["dx"], 0, (float)s["dz"]); var f = new Vector3((float)s["fx"], 0, (float)s["fz"]);
                    var rot = Quaternion.LookRotation(d, Vector3.up);
                    bool lance = (bool)s["lance"]; float comp = (float)s["comp"];
                    if (lance)
                    {
                        int n = (int)s["degraus"]; float esp = (float)s["espelho"];
                        for (int i = 0; i < n; i++)
                        {
                            float yt = a.y + (i + 1) * esp;
                            Caixa(col, a + d * ((i + 0.5f) * piso), rot, new Vector3(larg, yt - baseY, piso), baseY, yt);
                        }
                        definicoes.Add(new JObject
                        {
                            ["ox"] = a.x, ["oz"] = a.z, ["dx"] = d.x, ["dz"] = d.z, ["meia"] = larg * 0.5f, ["baseY"] = a.y,
                            ["sIni"] = 0f, ["sFim"] = n * piso, ["degraus"] = n, ["espelho"] = esp, ["piso"] = piso, ["gerada_por"] = "EscadasLaje"
                        });
                    }
                    else Caixa(col, a + d * (comp * 0.5f), rot, new Vector3(larg, a.y - baseY, comp), baseY, a.y);
                    // guarda-corpo (lado aberto): caixa fina de 1 m acima da linha dos degraus
                    float y0 = lance ? a.y : a.y; float y1 = lance ? a.y + (int)s["degraus"] * (float)s["espelho"] : a.y;
                    var ini = a + f * (larg * 0.5f - 0.035f); var fim = ini + d * comp;
                    ini.y = y0; fim.y = y1;
                    Grade(col, ini, fim, 1.0f);
                    // guia invisível rente à parede (01/10/2026): o beiral da laje avança ~15 cm sobre a escada e a cabeça
                    // batia nele perto do topo; a guia segura o corpo fora dele. O patamar de cima fica aberto (saída para a laje)
                    // e no patamar de quina só o trecho junto à parede (a quina leva ao lance seguinte).
                    if (k < segs.Count - 1)
                    {
                        // só onde a cabeça alcança o beiral (degrau a menos de 2,3 m da laje); 15 cm de espessura
                        float topoL = (float)e["topo"], sIni = 0f, compGuia = comp;
                        if (lance)
                        {
                            float esp = (float)s["espelho"];
                            int i0 = Mathf.Max(0, Mathf.CeilToInt((topoL - 2.3f - a.y) / esp) - 1);
                            sIni = Mathf.Min(comp, i0 * piso);
                        }
                        else
                        {
                            if (a.y < topoL - 2.3f) compGuia = 0f;
                            var sn = (JObject)segs[k + 1];
                            if (Mathf.Abs((float)sn["dx"] - d.x) > 0.01f || Mathf.Abs((float)sn["dz"] - d.z) > 0.01f) compGuia = Mathf.Min(compGuia, comp - larg);
                        }
                        if (compGuia - sIni > 0.05f)
                        {
                            var gi = a - f * (larg * 0.5f - 0.075f) + d * sIni; var gf = a - f * (larg * 0.5f - 0.075f) + d * compGuia;
                            gi.y = lance ? y0 + (y1 - y0) * sIni / comp : y0; gf.y = lance ? y0 + (y1 - y0) * compGuia / comp : y1;
                            Grade(col, gi, gf, 2.2f, "guia", 0.15f);
                        }
                    }
                    if (k == segs.Count - 1)
                    {
                        var p0 = a + d * (comp - 0.035f) + f * (larg * 0.5f); var p1 = a + d * (comp - 0.035f) - f * (larg * 0.5f - 0.1f);
                        p0.y = p1.y = a.y; Grade(col, p0, p1, 1.0f);
                    }
                }
                // vasos que ficariam dentro da escada ou na chegada à laje saem
                Physics.SyncTransforms();
                foreach (var bc in col.GetComponentsInChildren<BoxCollider>())
                    vasos += TirarVasos(bc.bounds.center, bc.bounds.extents + Vector3.up * 0.9f);
                vasos += TirarVasosChegada((JObject)segs[segs.Count - 1], (float)e["topo"]);
            }
            // registro das escadas para a animação/IK de subir
            var caminho = "Assets/PipaVerse/Resources/escadas_novas.json";
            var man = JObject.Parse(File.ReadAllText(caminho)); var lst = (JArray)man["escadas"];
            for (int i = lst.Count - 1; i >= 0; i--) { var g = (string)lst[i]["gerada_por"]; if (g == "ImportadorEscadasPredios" || g == "EscadasLaje") lst.RemoveAt(i); }
            int nid = 0; foreach (JObject it in lst) nid = Mathf.Max(nid, (int)it["id"]);
            foreach (JObject it in definicoes) { it["id"] = ++nid; lst.Add(it); }
            File.WriteAllText(caminho, man.ToString(Newtonsoft.Json.Formatting.Indented));
            AssetDatabase.ImportAsset(caminho);
            AssetDatabase.SaveAssets(); Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(raiz.scene);
            log.Append($"ESCADAS_LAJE_OK escadas={((JArray)plano["escadas"]).Count} lances={definicoes.Count} codex_apagados={apagadas} vasos_retirados={vasos}");
            Debug.Log(log.ToString());
        }

        /// <summary>Desliga os vasos (móveis) que estiverem na caixa dada.</summary>
        public static int TirarVasos(Vector3 centro, Vector3 meia)
        {
            int n = 0;
            foreach (var h in Physics.OverlapBox(centro, meia, Quaternion.identity))
            {
                var rt = h.transform; while (rt.parent != null && rt.parent.name != "Vasos") rt = rt.parent;
                if (rt.parent != null && rt.parent.name == "Vasos" && rt.gameObject.activeSelf) { Undo.RecordObject(rt.gameObject, "vaso"); rt.gameObject.SetActive(false); n++; }
            }
            return n;
        }

        /// <summary>Área de chegada na laje (1,8 m para dentro do patamar de cima) livre de vasos.</summary>
        public static int TirarVasosChegada(JObject ultimo, float topo)
        {
            var a = new Vector3((float)ultimo["ax"], topo, (float)ultimo["az"]);
            var d = new Vector3((float)ultimo["dx"], 0, (float)ultimo["dz"]); var f = new Vector3((float)ultimo["fx"], 0, (float)ultimo["fz"]);
            float comp = (float)ultimo["comp"], larg = ultimo["largura"] != null ? (float)ultimo["largura"] : 0.9f;
            var c = a + d * (comp * 0.5f) - f * (larg * 0.5f + 0.9f) + Vector3.up * 1.0f;
            var meia = new Vector3(Mathf.Abs(d.x) * comp * 0.5f + Mathf.Abs(f.x) * 0.9f + 0.3f, 1.0f, Mathf.Abs(d.z) * comp * 0.5f + Mathf.Abs(f.z) * 0.9f + 0.3f);
            return TirarVasos(c, meia);
        }

        static void Caixa(GameObject pai, Vector3 centroXZ, Quaternion rot, Vector3 tam, float y0, float y1)
        {
            var g = new GameObject("c") { isStatic = true };
            g.transform.SetParent(pai.transform, false);
            g.transform.SetPositionAndRotation(new Vector3(centroXZ.x, (y0 + y1) * 0.5f, centroXZ.z), rot);
            var b = g.AddComponent<BoxCollider>(); b.size = new Vector3(tam.x, Mathf.Max(0.02f, y1 - y0), tam.z);
        }

        static void Grade(GameObject pai, Vector3 ini, Vector3 fim, float altura) => Grade(pai, ini, fim, altura, "grade", -1f);
        static void Grade(GameObject pai, Vector3 ini, Vector3 fim, float altura, string nome, float espessura)
        {
            var d = fim - ini; float compr = new Vector3(d.x, 0, d.z).magnitude; if (compr < 0.05f) return;
            // uma caixa por trecho de 0,25 m acompanhando a inclinação (colisão sem rampa invisível)
            int n = Mathf.CeilToInt(compr / 0.25f);
            for (int i = 0; i < n; i++)
            {
                var p0 = Vector3.Lerp(ini, fim, i / (float)n); var p1 = Vector3.Lerp(ini, fim, (i + 1) / (float)n);
                var g = new GameObject(nome) { isStatic = true }; g.transform.SetParent(pai.transform, false);
                var c = (p0 + p1) * 0.5f; float yb = Mathf.Min(p0.y, p1.y);
                g.transform.SetPositionAndRotation(new Vector3(c.x, yb + altura * 0.5f + 0.1f, c.z), Quaternion.LookRotation(new Vector3(d.x, 0, d.z), Vector3.up));
                var b = g.AddComponent<BoxCollider>(); b.size = new Vector3(espessura > 0f ? espessura : 0.05f, altura, compr / n);
            }
        }

        static Mesh Ler(string arq)
        {
            using var br = new BinaryReader(File.OpenRead(arq));
            int nv = br.ReadInt32(), nt = br.ReadInt32();
            var v = new Vector3[nv]; var n = new Vector3[nv]; var t = new int[nt];
            for (int i = 0; i < nv; i++) v[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            for (int i = 0; i < nv; i++) n[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            for (int i = 0; i < nt; i++) t[i] = br.ReadInt32();
            var m = new Mesh { indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.vertices = v; m.normals = n; m.triangles = t;
            m.uv = System.Array.ConvertAll(v, p => new Vector2(p.x + p.y, p.z + p.y));
            m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }
    }
}

namespace PipaVerse.Editor
{
    public static class NavegacaoMenu
    {
        [UnityEditor.MenuItem("Pipa Verse/Navegação/Assar e salvar")]
        public static void Assar()
        {
            MontarTudo.AssarNavMesh();
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            UnityEngine.Debug.Log("NAVMESH_SALVO");
        }
    }
}
