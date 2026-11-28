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
    /// Põe na cena as escadas de ferro modeladas no Blender (tools/escadas_ferro_blender.py, plano de EscadasFerro):
    /// malha de ferro e de chapa, colisão degrau a degrau (chapa de 12 cm, dá para passar por baixo), patamares,
    /// guarda-corpo com colisão dos dois lados de cada lance e na borda dos patamares, registro dos lances em
    /// Resources/escadas_novas.json (animação de subir) e retirada dos vasos que ficariam no caminho.
    /// </summary>
    public static class EscadasFerroImportar
    {
        const string Pasta = "Assets/PipaVerse/Cenario/EscadasFerro";

        static Material Mat(string nome, Color cor, float liso, float metal)
        {
            var caminho = $"{Pasta}/{nome}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, caminho); }
            m.SetColor("_BaseColor", cor); m.SetFloat("_Smoothness", liso); m.SetFloat("_Metallic", metal);
            m.enableInstancing = true; EditorUtility.SetDirty(m);
            return m;
        }

        [MenuItem("Pipa Verse/Escadas/Colocar escadas de ferro")]
        public static void Colocar()
        {
            var plano = JObject.Parse(File.ReadAllText("../tools/escadas_ferro_plano.json"));
            var velho = GameObject.Find("EscadasFerro"); if (velho != null) Object.DestroyImmediate(velho);
            var raiz = new GameObject("EscadasFerro") { isStatic = true };
            var mFerro = Mat("ferro_escada", new Color(0.16f, 0.17f, 0.18f), 0.45f, 0.8f);
            var mPiso = Mat("chapa_xadrez", new Color(0.33f, 0.34f, 0.35f), 0.55f, 0.85f);
            var camCol = GameObject.Find("ColisaoCamera");
            var definicoes = new JArray(); int vasos = 0, n = 0;
            foreach (JObject e in plano["escadas"])
            {
                int eid = (int)e["id"]; float piso = (float)e["piso"];
                var go = new GameObject("EscadaFerro_" + eid) { isStatic = true };
                go.transform.SetParent(raiz.transform, false);
                foreach (var (nome, mat) in new[] { ("ferro", mFerro), ("piso", mPiso) })
                {
                    var arq = $"{Pasta}/escada_{eid}_{nome}.bytes";
                    if (!File.Exists(arq)) { Debug.LogWarning("sem " + arq); continue; }
                    var mesh = Ler(arq); mesh.name = $"escada_ferro_{eid}_{nome}";
                    var cam = $"{Pasta}/{mesh.name}.asset"; AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(mesh, cam);
                    var parte = new GameObject(nome) { isStatic = true }; parte.transform.SetParent(go.transform, false);
                    parte.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = parte.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.On;
                    if (nome == "piso" && camCol != null)
                    {
                        var c = new GameObject("cam_escada_ferro_" + eid) { layer = 12, isStatic = true }; c.transform.SetParent(camCol.transform, false);
                        c.AddComponent<MeshCollider>().sharedMesh = mesh;
                    }
                }
                var col = new GameObject("colisao") { isStatic = true }; col.transform.SetParent(go.transform, false);
                foreach (JObject s in e["segmentos"])
                {
                    var a = new Vector3((float)s["ax"], (float)s["ay"], (float)s["az"]);
                    var d = new Vector3((float)s["dx"], 0, (float)s["dz"]); var f = new Vector3((float)s["fx"], 0, (float)s["fz"]);
                    float comp = (float)s["comp"], larg = (float)s["largura"];
                    var rot = Quaternion.LookRotation(d, Vector3.up);
                    if ((bool)s["lance"])
                    {
                        int nd = (int)s["degraus"]; float esp = (float)s["espelho"];
                        for (int i = 0; i < nd; i++)
                        {
                            float yt = a.y + (i + 1) * esp;
                            // sem vão entre os degraus (a chapa solta deixava a cápsula presa na quina do degrau de cima)
                            Caixa(col, a + d * ((i + 0.5f) * piso), rot, new Vector3(larg, 0, piso), yt - esp - 0.03f, yt);
                        }
                        // guarda-corpo dos dois lados do lance
                        foreach (float sl in new[] { -1f, 1f })
                        {
                            var ini = a + f * (sl * (larg * 0.5f - 0.03f)); var fim = ini + d * comp;
                            ini.y = a.y; fim.y = a.y + nd * esp;
                            Grade(col, ini, fim, 1.0f);
                        }
                        definicoes.Add(new JObject
                        {
                            ["ox"] = a.x, ["oz"] = a.z, ["dx"] = d.x, ["dz"] = d.z, ["meia"] = larg * 0.5f, ["baseY"] = a.y,
                            ["sIni"] = 0f, ["sFim"] = nd * piso, ["degraus"] = nd, ["espelho"] = esp, ["piso"] = piso, ["gerada_por"] = "EscadasFerro"
                        });
                    }
                    else
                    {
                        bool entrada = a.y - (float)e["base"] < 0.3f;         // degrau de entrada: maciço até o chão
                        Caixa(col, a + d * (comp * 0.5f), rot, new Vector3(larg, 0, comp), entrada ? (float)e["base"] : a.y - 0.08f, a.y);
                        var g0 = a + f * (larg * 0.5f - 0.03f); var g1 = g0 + d * comp; g0.y = g1.y = a.y;
                        Grade(col, g0, g1, 1.0f);
                    }
                }
                Physics.SyncTransforms();
                foreach (var bc in col.GetComponentsInChildren<BoxCollider>())
                    vasos += EscadasLajeImportar.TirarVasos(bc.bounds.center, bc.bounds.extents + Vector3.up * 0.9f);
                var sgs = (JArray)e["segmentos"];
                vasos += EscadasLajeImportar.TirarVasosChegada((JObject)sgs[sgs.Count - 1], (float)e["topo"]);
                n++;
            }
            var caminho = "Assets/PipaVerse/Resources/escadas_novas.json";
            var man = JObject.Parse(File.ReadAllText(caminho)); var lst = (JArray)man["escadas"];
            for (int i = lst.Count - 1; i >= 0; i--) if ((string)lst[i]["gerada_por"] == "EscadasFerro") lst.RemoveAt(i);
            int nid = 0; foreach (JObject it in lst) nid = Mathf.Max(nid, (int)it["id"]);
            foreach (JObject it in definicoes) { it["id"] = ++nid; lst.Add(it); }
            File.WriteAllText(caminho, man.ToString(Newtonsoft.Json.Formatting.Indented));
            AssetDatabase.ImportAsset(caminho); AssetDatabase.SaveAssets(); Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(raiz.scene); EditorSceneManager.SaveScene(raiz.scene);
            // fotos de cada escada
            var lista = new List<FachadasBlocos.Bloco>();
            foreach (JObject e in plano["escadas"])
            {
                var c = new Vector3((float)e["cx"], ((float)e["base"] + (float)e["topo"]) * 0.5f, (float)e["cz"]);
                lista.Add(new FachadasBlocos.Bloco { normal = new Vector3((float)e["nx"], 0, (float)e["nz"]), caixa = new Bounds(c, new Vector3(4f, (float)e["topo"] - (float)e["base"], 2f)), bloco = null });
            }
            FotosEscadas(lista);
            Debug.Log($"ESCADAS_FERRO_OK escadas={n} lances={definicoes.Count} vasos_retirados={vasos}");
        }

        static void FotosEscadas(List<FachadasBlocos.Bloco> lista)
        {
            var dir = Path.GetFullPath("../production/qa/evidence/escadas_ferro"); Directory.CreateDirectory(dir);
            var go = new GameObject("camera_foto"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = 0.1f;
            var rt = new RenderTexture(800, 900, 24); cam.targetTexture = rt; var tex = new Texture2D(800, 900, TextureFormat.RGB24, false);
            int k = 0;
            foreach (var b in lista)
            {
                var c = b.caixa.center; var lado = Vector3.Cross(Vector3.up, b.normal);
                float dist = b.caixa.size.y * 1.1f + 4f;
                go.transform.position = c + b.normal * dist + lado * 3f + Vector3.up * 1.0f; go.transform.LookAt(c);
                cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 800, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, $"escada_{k++}.png"), tex.EncodeToPNG());
            }
            Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }

        static void Caixa(GameObject pai, Vector3 centroXZ, Quaternion rot, Vector3 tam, float y0, float y1)
        {
            var g = new GameObject("c") { isStatic = true }; g.transform.SetParent(pai.transform, false);
            g.transform.SetPositionAndRotation(new Vector3(centroXZ.x, (y0 + y1) * 0.5f, centroXZ.z), rot);
            var b = g.AddComponent<BoxCollider>(); b.size = new Vector3(tam.x, Mathf.Max(0.02f, y1 - y0), tam.z);
        }

        static void Grade(GameObject pai, Vector3 ini, Vector3 fim, float altura)
        {
            var d = fim - ini; float compr = new Vector3(d.x, 0, d.z).magnitude; if (compr < 0.05f) return;
            int n = Mathf.CeilToInt(compr / 0.25f);
            for (int i = 0; i < n; i++)
            {
                var p0 = Vector3.Lerp(ini, fim, i / (float)n); var p1 = Vector3.Lerp(ini, fim, (i + 1) / (float)n);
                var g = new GameObject("grade") { isStatic = true }; g.transform.SetParent(pai.transform, false);
                var c = (p0 + p1) * 0.5f; float yb = Mathf.Min(p0.y, p1.y);
                g.transform.SetPositionAndRotation(new Vector3(c.x, yb + altura * 0.5f + 0.1f, c.z), Quaternion.LookRotation(new Vector3(d.x, 0, d.z), Vector3.up));
                var b = g.AddComponent<BoxCollider>(); b.size = new Vector3(0.05f, altura, compr / n);
            }
        }

        static Mesh Ler(string arq)
        {
            using var br = new BinaryReader(File.OpenRead(arq));
            int nv = br.ReadInt32(), nt = br.ReadInt32();
            var v = new Vector3[nv]; var nn = new Vector3[nv]; var t = new int[nt];
            for (int i = 0; i < nv; i++) v[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            for (int i = 0; i < nv; i++) nn[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
            for (int i = 0; i < nt; i++) t[i] = br.ReadInt32();
            var m = new Mesh { indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.vertices = v; m.normals = nn; m.triangles = t;
            m.uv = System.Array.ConvertAll(v, p => new Vector2(p.x + p.y, p.z + p.y));
            m.RecalculateBounds();
            return m;
        }
    }
}
