using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// 12/10/2026 (Eduardo: "as portas das torres têm um bloco travando a entrada, não dá para entrar"): lista, em cada torre com
    /// ElevadorTorre, os colisores no caminho da calçada (entrada) até 4 m para dentro da porta de vidro, na altura do corpo
    /// (0,3–1,8 m). Analisar() só escreve tools/ue/portas_torres.txt; Desligar() desliga esses colisores (não apaga) e salva a cena.
    /// </summary>
    public static class PortasTorres
    {
        const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/ue/portas_torres.txt";

        public static void Analisar() => Rodar(false);

        /// <summary>
        /// 12/10/2026: na T3 a malha Preenchimento_frestas sobe em cunha (0,28→0,6 m) bem na soleira da porta de vidro — é o "bloco".
        /// Copia a malha (asset novo ..._semPortaT3, o original fica), tira os triângulos acima de 0,25 m no vão da porta
        /// (±1,6 m de lado, de 1,5 m fora a 3 m dentro) e põe a cópia no MeshFilter e no MeshCollider. Salva a cena.
        /// </summary>
        public static void TirarBlocoT3()
        {
            var cena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity");
            var go = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas");
            var mf = go.GetComponent<MeshFilter>(); var mc = go.GetComponent<MeshCollider>();
            var orig = mf.sharedMesh;
            var porta = new Vector3(413.90f, 0f, 478.15f); var dir = new Vector3(0f, 0f, -1f); var lado = Vector3.right;
            // direção para dentro da T3: a recepção fica em z menor (porta z 478,15; entrada da calçada z 481,15)
            var m = Object.Instantiate(orig); m.name = orig.name + "_semPortaT3";
            var v = m.vertices; var w = go.transform.localToWorldMatrix; int tirados = 0;
            for (int sm = 0; sm < m.subMeshCount; sm++)
            {
                var tri = m.GetTriangles(sm); var novo = new System.Collections.Generic.List<int>(tri.Length);
                for (int i = 0; i < tri.Length; i += 3)
                {
                    var c = (w.MultiplyPoint3x4(v[tri[i]]) + w.MultiplyPoint3x4(v[tri[i + 1]]) + w.MultiplyPoint3x4(v[tri[i + 2]])) / 3f;
                    var d = c - porta; float fr = Vector3.Dot(d, dir), la = Vector3.Dot(d, lado);
                    if (fr > -1.5f && fr < 3f && Mathf.Abs(la) < 1.6f && c.y > 0.25f) { tirados++; continue; }
                    novo.Add(tri[i]); novo.Add(tri[i + 1]); novo.Add(tri[i + 2]);
                }
                m.SetTriangles(novo, sm);
            }
            var arq = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/" + m.name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(arq)) AssetDatabase.DeleteAsset(arq);
            AssetDatabase.CreateAsset(m, arq); AssetDatabase.SaveAssets();
            mf.sharedMesh = m; if (mc != null) mc.sharedMesh = m;
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
            Debug.Log($"[PortasTorres] T3: {tirados} triângulos tirados da soleira ({AssetDatabase.GetAssetPath(orig)} → {arq})");
        }

        /// <summary>Raios horizontais pelo meio da porta (de 3 m fora a 5 m dentro), alturas 0,05–1,65 m: o que cada um acerta.</summary>
        public static void Raios()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity");
            Physics.SyncTransforms();
            var sb = new StringBuilder();
            foreach (var el in Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var fs = el.vidro.Where(v => v.folha != null).Select(v => v.folha.GetComponentInChildren<Collider>()).Where(c => c != null).ToList();
                if (fs.Count == 0) continue;
                var porta = Vector3.zero; foreach (var c in fs) porta += c.bounds.center; porta /= fs.Count;
                float base0 = fs.Min(c => c.bounds.min.y);
                var tam = fs[0].bounds.size; var dir = tam.x < tam.z ? Vector3.right : Vector3.forward;
                var rs = el.GetComponentsInChildren<Renderer>(); var bt = rs[0].bounds; foreach (var r in rs) bt.Encapsulate(r.bounds);
                if (Vector3.Dot(bt.center - porta, dir) < 0f) dir = -dir;
                sb.AppendLine($"{el.name} porta {porta} base vidro {base0:F2}");
                foreach (var col in fs) col.enabled = false;
                for (float h = 0.05f; h < 1.7f; h += 0.1f)
                {
                    var o = new Vector3(porta.x, base0 + h, porta.z) - dir * 3f;
                    foreach (var hit in Physics.RaycastAll(o, dir, 8f, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance))
                    { sb.AppendLine($"   h {h:F2}: {hit.collider.name} ({hit.collider.GetType().Name}) a {hit.distance - 3f:F2} m da porta, ponto {hit.point}"); break; }
                }
                foreach (var col in fs) col.enabled = true;
            }
            System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/portas_raios.txt", sb.ToString());
        }

        /// <summary>Objetos (renderers e colisores) até 3 m para dentro da porta, no vão dela (±1,2 m), mais baixos que 1,5 m.</summary>
        public static void Achar()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity");
            var sb = new StringBuilder();
            foreach (var el in Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var fs = el.vidro.Where(v => v.folha != null).Select(v => v.folha.GetComponentInChildren<Collider>()).Where(c => c != null).ToList();
                if (fs.Count == 0) continue;
                var porta = Vector3.zero; foreach (var c in fs) porta += c.bounds.center; porta /= fs.Count;
                var tam = fs[0].bounds.size; var dir = tam.x < tam.z ? Vector3.right : Vector3.forward;
                var rs = el.GetComponentsInChildren<Renderer>(); var bt = rs[0].bounds; foreach (var r in rs) bt.Encapsulate(r.bounds);
                if (Vector3.Dot(bt.center - porta, dir) < 0f) dir = -dir;
                var lado = Vector3.Cross(Vector3.up, dir);
                sb.AppendLine(el.name);
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    var b = r.bounds; if (b.size.y > 1.5f || b.size.magnitude > 4f) continue;
                    var d = b.center - porta; float fr = Vector3.Dot(d, dir), la = Vector3.Dot(d, lado);
                    if (fr < -0.5f || fr > 3f || Mathf.Abs(la) > 1.2f) continue;
                    var t = r.transform; string cam = t.name; for (var p = t.parent; p != null; p = p.parent) cam = p.name + "/" + cam;
                    sb.AppendLine($"   {cam}  centro {b.center} tam {b.size} frente {fr:F2} lado {la:F2} colisor {(r.GetComponent<Collider>() != null)}");
                }
            }
            System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/portas_achar.txt", sb.ToString());
        }

        /// <summary>Foto da entrada de cada torre (câmera 6 m para fora, 1,6 m de altura) em tools/ue/fotos_portas.</summary>
        public static void Fotos()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity");
            var pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_portas/"; System.IO.Directory.CreateDirectory(pasta);
            var go = new GameObject("cam_foto"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            foreach (var el in Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var fs = el.vidro.Where(v => v.folha != null).Select(v => v.folha.GetComponentInChildren<Collider>()).Where(c => c != null).ToList();
                if (fs.Count == 0) continue;
                var porta = Vector3.zero; foreach (var c in fs) porta += c.bounds.center; porta /= fs.Count;
                var tam = fs[0].bounds.size; var dir = tam.x < tam.z ? Vector3.right : Vector3.forward;
                var rs = el.GetComponentsInChildren<Renderer>(); var bt = rs[0].bounds; foreach (var r in rs) bt.Encapsulate(r.bounds);
                if (Vector3.Dot(bt.center - porta, dir) < 0f) dir = -dir;
                cam.transform.position = porta - dir * 6f + Vector3.up * 0.6f;
                cam.transform.rotation = Quaternion.LookRotation(porta - cam.transform.position);
                cam.Render();
                RenderTexture.active = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); RenderTexture.active = null;
                System.IO.File.WriteAllBytes(pasta + el.name + ".png", tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            }
        }
        public static void Desligar() => Rodar(true);

        static void Rodar(bool desligar)
        {
            var cena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity");
            Physics.SyncTransforms();
            var sb = new StringBuilder(); int nDesl = 0;
            foreach (var el in Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // as folhas vêm do FBX com o pivô na origem: o centro é o dos colisores/renderers
                var folhas = el.vidro.Where(v => v.folha != null).Select(v => { var c = v.folha.GetComponentInChildren<Collider>(); var r = v.folha.GetComponentInChildren<Renderer>(); return c != null ? c.bounds.center : r != null ? r.bounds.center : v.folha.position; }).ToList();
                if (folhas.Count == 0) { sb.AppendLine($"{el.name}: sem folhas de vidro"); continue; }
                var porta = Vector3.zero; foreach (var f in folhas) porta += f; porta /= folhas.Count;
                // direção para dentro: eixo fino do vidro, apontando para o centro da torre
                var fc = el.vidro.First(v => v.folha != null).folha.GetComponentInChildren<Collider>();
                var tam = fc != null ? fc.bounds.size : Vector3.one;
                var dir = tam.x < tam.z ? Vector3.right : Vector3.forward;
                var rs = el.GetComponentsInChildren<Renderer>(); var bt = rs[0].bounds; foreach (var r in rs) bt.Encapsulate(r.bounds);
                if (Vector3.Dot(bt.center - porta, dir) < 0f) dir = -dir;
                var ent = porta - dir * 3f; ent.y = el.entrada.y; float L = 3f;
                var fim = porta + dir * 5f;
                sb.AppendLine($"{el.name}: entrada {ent} porta {porta} (dist {L:F1} m)");
                var rot = Quaternion.LookRotation(dir, Vector3.up);
                float comp = Vector3.Distance(new Vector3(ent.x, 0, ent.z), new Vector3(fim.x, 0, fim.z));
                var centro = (ent + fim) / 2f; centro.y = ent.y + 1.05f;
                var meia = new Vector3(0.35f, 0.75f, comp / 2f);
                foreach (var c in Physics.OverlapBox(centro, meia, rot, ~0, QueryTriggerInteraction.Ignore))
                {
                    var t = c.transform; string cam = t.name; for (var p = t.parent; p != null; p = p.parent) cam = p.name + "/" + cam;
                    bool folha = el.vidro.Any(v => v.folha != null && (t == v.folha || t.IsChildOf(v.folha)));
                    bool chao = c.bounds.max.y < ent.y + 0.35f;
                    sb.AppendLine($"   {(folha ? "[folha]" : chao ? "[chão]" : "[BLOQUEIA]")} {c.GetType().Name} {cam}  bounds {c.bounds.center} tam {c.bounds.size}");
                    if (desligar && !folha && !chao) { Undo.RecordObject(c, "porta"); c.enabled = false; nDesl++; }
                }
            }
            if (desligar && nDesl > 0) { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena); }
            sb.AppendLine($"desligados: {nDesl}");
            System.IO.File.WriteAllText(SAIDA, sb.ToString());
        }
    }
}
