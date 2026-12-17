// P05 (24/11/2026) — MODO PARCIAL sem gerar os setores de novo: remenda as cenas JÁ geradas (Gerado/Cidade/Setores/*.unity e o
// núcleo Gerado/Cidade/ReeloCity.unity), UMA DE CADA VEZ, com as mesmas operações que o p05_aplicar3/4 fazem na fonte.
// @ARG@ = número do lote (linha "LOTE n:" de tools/pedidos_2026-11-23/p05_postes_fios/patch_cenas.txt) ou "medir n" (só confere).
// Nunca abre a cidade inteira: abre a cena do lote em modo aditivo, aplica, grava, fecha; a cena ativa fica a Abertura.
// Operações (patch_ops.txt, coordenadas de mundo):
//   MOV  — objeto <nome>, <nome>_medio e <nome>_colisor no lugar antigo (≤ 15 cm) anda d; ATIVAR liga o objeto
//   DEF  — cabo <nome> (ou <nome>_medio) casado pelas pontas (≤ 25 cm) ganha malha nova em Cenario/RedeEletrica/P05/ (reaproveitada
//          entre o perto e o médio; caminho anotado em malhas_P05I.txt para a fonte usar a mesma malha)
//   ORN  — pedaços Postes_ornamentais_c_*: vértices a ≤ raio do poste ornamental andam dy (malha nova em P05/)
//   LAMP — núcleo: lâmpadas do DadosSetoresCidade a ≤ raio do poste mexido (e até 14 m acima do pé) andam d
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Globalization;
public static class Script {
  const string ARG = "@ARG@";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/";
  const string PN = "Assets/PipaVerse/Cenario/RedeEletrica/P05", SET = "Assets/PipaVerse/Gerado/Cidade/Setores/", NUC = "Assets/PipaVerse/Gerado/Cidade/ReeloCity.unity";
  static CultureInfo IC = CultureInfo.InvariantCulture;
  static Vector3 V(string s) { var p = s.Split(','); return new Vector3(float.Parse(p[0], IC), float.Parse(p[1], IC), float.Parse(p[2], IC)); }
  static float H(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
  static void Pontas(Vector3[] w, Vector3 a0, Vector3 b0, out Vector3 a, out Vector3 b) {
    var u = new Vector3(b0.x - a0.x, 0, b0.z - a0.z).normalized; float mn = float.MaxValue, mx = float.MinValue;
    foreach (var p in w) { var s = Vector3.Dot(p, u); mn = Mathf.Min(mn, s); mx = Mathf.Max(mx, s); }
    float k = Mathf.Max(0.02f, 0.01f * (mx - mn)); Vector3 sa = Vector3.zero, sb = Vector3.zero; int na = 0, nb = 0;
    foreach (var p in w) { var s = Vector3.Dot(p, u); if (s <= mn + k) { sa += p; na++; } if (s >= mx - k) { sb += p; nb++; } }
    a = sa / Mathf.Max(1, na); b = sb / Mathf.Max(1, nb);
  }
  [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] class MEMST { public uint dwLength = 64; public uint dwMemoryLoad; public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual; }
  [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([System.Runtime.InteropServices.In, System.Runtime.InteropServices.Out] MEMST m);
  static long LivreMB() { var m = new MEMST(); GlobalMemoryStatusEx(m); return (long)(m.ullAvailPhys / (1024 * 1024)); }   // regra de 24/11: guarda pela memória LIVRE do PC
  static long MemMB() => LivreMB();
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool medir = ARG.StartsWith("medir"); int lote = int.Parse(ARG.Replace("medir", "").Trim());
    var linhaLote = File.ReadAllLines(DIR + "patch_cenas_luz.txt").FirstOrDefault(l => l.StartsWith($"LOTE {lote}:"));
    if (linhaLote == null) return "ERRO: lote " + lote + " não existe";
    var cenas = linhaLote.Substring(linhaLote.IndexOf(':') + 1).Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
    var ops = File.ReadAllLines(DIR + "patch_ops_luz.txt").Where(l => l.Length > 3).Select(l => l.Split('|')).ToList();
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "ERRO: cena suja aberta: " + SceneManager.GetSceneAt(i).name;
    if (!medir && !AssetDatabase.IsValidFolder(PN)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/RedeEletrica", "P05");
    var mapa = File.Exists(DIR + "malhas_P05I.txt") ? File.ReadAllLines(DIR + "malhas_P05I.txt").ToList() : new List<string>();
    var sb = new StringBuilder($"P05 patch lote {lote} ({(medir ? "medir" : "aplicar")}) {System.DateTime.Now:dd/MM HH:mm:ss} livre={MemMB()} MB\n");
    int tMov = 0, tDef = 0, tOrn = 0, tLamp = 0;
    foreach (var nomeCena in cenas) {
      var caminho = nomeCena == "ReeloCity" ? NUC : SET + nomeCena + ".unity";
      if (!File.Exists(caminho)) { sb.Append($"{nomeCena}: NÃO EXISTE\n"); continue; }
      var cena = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Additive);
      var trs = cena.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
      int nMov = 0, nDef = 0, nOrn = 0, nLamp = 0;
      foreach (var o in ops) {
        if (o[0] == "MOV") {
          var nome = o[1]; var de = V(o[2]); var d = V(o[3]); bool ativar = o.Length > 4 && o[4] == "ATIVAR";
          foreach (var t in trs.Where(t => (t.name == nome || t.name == nome + "_medio" || t.name == nome + "_colisor") && H(t.position, de) < 0.15f)) {
            if (!medir) { t.position += d; if (ativar && !t.name.EndsWith("_colisor")) t.gameObject.SetActive(true); }
            nMov++; sb.Append($"  MOV {t.name} {de:F2} +{d:F2}{(ativar ? " ligado" : "")}\n"); }
        } else if (o[0] == "DEF") {
          var nome = o[1]; var a0 = V(o[2]); var b0 = V(o[3]);
          var ctrl = o[4].Split(';').Select(x => { var q = x.Split(':'); return (s: float.Parse(q[0], IC), d: V(q[1])); }).OrderBy(x => x.s).ToList();
          foreach (var mf in trs.Where(t => t.name == nome || t.name == nome + "_medio").Select(t => t.GetComponent<MeshFilter>()).Where(m => m && m.sharedMesh)) {
            var lv = mf.sharedMesh.vertices; var w = lv.Select(v => mf.transform.TransformPoint(v)).ToArray(); if (w.Length < 4) continue;
            Pontas(w, a0, b0, out var a, out var b);
            if (Mathf.Min((a - a0).magnitude + (b - b0).magnitude, (a - b0).magnitude + (b - a0).magnitude) > 0.25f) continue;
            nDef++; if (medir) continue;
            var chave = $"{nome}|{a0.x:F2},{a0.y:F2},{a0.z:F2}"; var linha = mapa.FirstOrDefault(l => l.StartsWith(chave + "|"));
            Mesh nova = linha != null ? AssetDatabase.LoadAssetAtPath<Mesh>(linha.Split('|')[2]) : null;
            if (nova == null || nova.vertexCount != lv.Length) {
              var u = new Vector3(b0.x - a0.x, 0, b0.z - a0.z).normalized; float den = Mathf.Max(Vector3.Dot(b0 - a0, u), 1e-4f);
              var xs = new List<float>(); var vs = new List<Vector3>();
              if (ctrl[0].s > 0f) { xs.Add(0f); vs.Add(Vector3.zero); }
              foreach (var q in ctrl) { xs.Add(q.s); vs.Add(q.d); }
              if (ctrl[ctrl.Count - 1].s < 1f) { xs.Add(1f); vs.Add(Vector3.zero); }
              nova = Object.Instantiate(mf.sharedMesh); var nv = new Vector3[lv.Length];
              for (int i = 0; i < lv.Length; i++) {
                float s = Mathf.Clamp01(Vector3.Dot(w[i] - a0, u) / den); int j = 1; while (j < xs.Count - 1 && xs[j] < s) j++;
                nv[i] = mf.transform.InverseTransformPoint(w[i] + Vector3.Lerp(vs[j - 1], vs[j], Mathf.InverseLerp(xs[j - 1], xs[j], s))); }
              nova.vertices = nv; nova.RecalculateBounds(); nova.name = nome + "_P05I";
              var cam = AssetDatabase.GenerateUniqueAssetPath($"{PN}/{nome}_P05I.asset"); AssetDatabase.CreateAsset(nova, cam);
              mapa.Add($"{chave}|{cam}");
            }
            Undo.RecordObject(mf, "p05"); mf.sharedMesh = nova;
          }
        } else if (o[0] == "ORN") {
          var c = o[1].Split(','); var cx = float.Parse(c[0], IC); var cz = float.Parse(c[1], IC); var r = float.Parse(o[2], IC); var dy = float.Parse(o[3], IC);
          foreach (var mf in trs.Where(t => t.name.StartsWith("Postes_ornamentais")).Select(t => t.GetComponent<MeshFilter>()).Where(m => m && m.sharedMesh)) {
            var lv = mf.sharedMesh.vertices; bool toca = false;
            for (int i = 0; i < lv.Length && !toca; i++) { var w = mf.transform.TransformPoint(lv[i]); if (new Vector2(w.x - cx, w.z - cz).magnitude <= r) toca = true; }
            if (!toca) continue; nOrn++; if (medir) continue;
            var m0 = mf.sharedMesh; Mesh nova = AssetDatabase.GetAssetPath(m0).StartsWith(PN) ? m0 : Object.Instantiate(m0);
            var v = nova.vertices; int n = 0;
            for (int i = 0; i < v.Length; i++) { var w = mf.transform.TransformPoint(v[i]); if (new Vector2(w.x - cx, w.z - cz).magnitude <= r) { w.y += dy; v[i] = mf.transform.InverseTransformPoint(w); n++; } }
            nova.vertices = v; nova.RecalculateBounds();
            if (nova != m0) { nova.name = mf.name + "_P05I"; AssetDatabase.CreateAsset(nova, AssetDatabase.GenerateUniqueAssetPath($"{PN}/{mf.name}_{nomeCena}_P05I.asset"));
              Undo.RecordObject(mf, "p05"); mf.sharedMesh = nova; foreach (var mc in mf.GetComponents<MeshCollider>()) if (mc.sharedMesh == m0) { Undo.RecordObject(mc, "p05"); mc.sharedMesh = nova; } }
            else EditorUtility.SetDirty(nova);
            sb.Append($"  ORN {mf.name} ({cx:F1},{cz:F1}) {n} vértices dy={dy:F3}\n");
          }
        } else if (o[0] == "LAMPN" && nomeCena == "ReeloCity") {   // lâmpada de poste religado (não existia: o poste estava desligado na geração)
          var q = V(o[1]); bool led = o[2] == "1"; float alt = float.Parse(o[3], IC); var setor = o[4];
          foreach (var dsc in Object.FindObjectsByType<PipaVerse.Mundo.DadosSetoresCidade>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.gameObject.scene == cena)) {
            var L = dsc.dados.lampadas ?? new PipaVerse.Mundo.LampadaSetor[0];
            if (L.Any(l => (l.p - q).magnitude < 0.3f)) continue;
            nLamp++; if (medir) continue;
            var nova = L.ToList(); var ls = default(PipaVerse.Mundo.LampadaSetor); ls.p = q; ls.led = led; ls.altura = alt; ls.setor = setor; nova.Add(ls);
            dsc.dados.lampadas = nova.ToArray(); EditorUtility.SetDirty(dsc); sb.Append($"  LAMPN {q:F2} {setor}\n");
          }
        } else if (o[0] == "LAMP" && nomeCena == "ReeloCity") {
          var de = V(o[1]); var r = float.Parse(o[2], IC); var d = V(o[3]);
          foreach (var dsc in Object.FindObjectsByType<PipaVerse.Mundo.DadosSetoresCidade>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.gameObject.scene == cena)) {
            var L = dsc.dados.lampadas; if (L == null) continue;
            for (int i = 0; i < L.Length; i++) if (H(L[i].p, de) < r && L[i].p.y > de.y - 1f && L[i].p.y < de.y + 14f) { nLamp++; if (!medir) { L[i].p += d; EditorUtility.SetDirty(dsc); } }
          }
        }
      }
      tMov += nMov; tDef += nDef; tOrn += nOrn; tLamp += nLamp;
      sb.Append($"{nomeCena}: MOV {nMov}, DEF {nDef}, ORN {nOrn}, LAMP {nLamp} | livre={MemMB()} MB\n");
      if (!medir && (nMov + nDef + nOrn + nLamp) > 0) { EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); }
      EditorSceneManager.CloseScene(cena, true);
      if (LivreMB() < 6500) { sb.Append($"PARADA: livre {LivreMB()} MB < 6500 MB — reiniciar o Unity e rodar o lote de novo (as cenas já gravadas são puladas: o casamento pelo lugar antigo não acha mais nada)\n"); break; }
    }
    if (!medir) { AssetDatabase.SaveAssets(); File.WriteAllLines(DIR + "malhas_P05I.txt", mapa); }
    Resources.UnloadUnusedAssets(); System.GC.Collect();
    var res = $"lote {lote}: {cenas.Length} cenas | MOV {tMov}, DEF {tDef}, ORN {tOrn}, LAMP {tLamp} | livre fim={MemMB()} MB\n" + sb;
    File.WriteAllText(DIR + $"patch_luz_lote{lote}_{(medir ? "medir" : "aplicar")}.txt", res);
    return res.Length > 1500 ? res.Substring(0, 1500) : res;
  }
}
