# Gera ue/rs/t02_prova_montar15.cs = t02_prova_montar.cs (rodada14) + 4 mudanças do MEDIDOR (as medidas e os limites seguem iguais):
#  M1 malha ABERTA (Frameset 100 arestas de borda, Bars 72, Stem 24, Forks 15… — fbx_aberto.py): "dentro" por paridade de raios só vale em
#     malha fechada; nas abertas usa a face mais perto (lado da normal). A paridade antiga também é contada e aparece no log (comparação).
#  M2 pé de apoio ≤ 8 mm NÃO vale em q26–q32: a pose aprovada não tem pé no chão ali (passinho do pé E 26→32 sobe 9 cm e o pé D vai
#     suspenso no referencial da bike de q24 a q39 — montar_bmx_APROVADA_fonte.py, passo(PE_E, sobe_ate=0.09) e PD_BIKE). Fica no log.
#  M3 diagnóstico: peça de roupa/corpo (SkinnedMeshRenderer) do vértice mais fundo de cada par "dentro"; comprimentos dos ossos do braço e
#     da perna do avatar × Genies do Blender; correção do IK das mãos (Pedalar.CorrecaoMaoMm/Graus) por quadro.
#  M4 prova inválida se o Pedalar não tem a rodada15 (Play velho).
import sys
ORIG = r"D:/Pipa Verse/Pipa-Verse/tools/ue/rs/t02_prova_montar.cs"
DEST = r"D:/Pipa Verse/Pipa-Verse/tools/ue/rs/t02_prova_montar15.cs"
src = open(ORIG, encoding="utf-8").read()
def tr(a, b, n=1):
    global src
    c = src.count(a)
    if c != n: sys.exit(f"TRECHO {c}x: {a[:90]!r}")
    src = src.replace(a, b)

tr("rodada14_montar/", "rodada15_montar/", 2)
tr("// 15/11/2026 (t02 — RODADA 14, prova do MONTAR na BMX com o tênis).",
   "// 16/11/2026 (t02 — RODADA 15 = prova da rodada14 com o medidor corrigido: malha aberta pela face mais perto, pé de apoio fora de q26–q32\n"
   "// (a pose aprovada não tem pé no chão ali), peça de roupa do vértice dentro, ossos do avatar e correção das mãos no log).\n"
   "// Base: 15/11/2026 (t02 — RODADA 14, prova do MONTAR na BMX com o tênis).")
# M3: SMR de cada vértice
tr("static Mesh assada; static readonly List<Vector3>[] corpo = Enumerable.Range(0, 9).Select(_ => new List<Vector3>(20000)).ToArray();",
   "static Mesh assada; static readonly List<Vector3>[] corpo = Enumerable.Range(0, 9).Select(_ => new List<Vector3>(20000)).ToArray();\n"
   "  static readonly List<int>[] corpoSmr = Enumerable.Range(0, 9).Select(_ => new List<int>(20000)).ToArray(); static readonly List<string> smrNomes = new List<string>();")
tr("    foreach (var l in corpo) l.Clear();", "    foreach (var l in corpo) l.Clear(); foreach (var l in corpoSmr) l.Clear(); smrNomes.Clear();")
tr("      var tr = smr.transform; Vector3 p0 = tr.position - O; var rot = tr.rotation;\n      for (int i = 0; i < vs.Length; i++) corpo[g[i]].Add(p0 + rot * vs[i]);",
   "      var tr = smr.transform; Vector3 p0 = tr.position - O; var rot = tr.rotation; int si = smrNomes.Count; smrNomes.Add(smr.name);\n"
   "      for (int i = 0; i < vs.Length; i++) { corpo[g[i]].Add(p0 + rot * vs[i]); corpoSmr[g[i]].Add(si); }")
# M1: peça aberta + normais das faces
tr("class Peca { public string nome; public Transform t; public Vector3[] lv, w, tmn, tmx; public int[] tri; public Vector3 mn, mx; }",
   "class Peca { public string nome; public Transform t; public Vector3[] lv, w, tmn, tmx, ln, fn; public int[] tri; public Vector3 mn, mx; public bool aberta; public int borda; }\n"
   "  /// <summary>Arestas com uma face só (vértices soldados pela posição): malha aberta = paridade de raios não serve.</summary>\n"
   "  static int Borda(Vector3[] v, int[] tri) {\n"
   "    var id = new Dictionary<Vector3Int, int>(); var m = new int[v.Length];\n"
   "    for (int i = 0; i < v.Length; i++) { var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 1e5f), Mathf.RoundToInt(v[i].y * 1e5f), Mathf.RoundToInt(v[i].z * 1e5f)); if (!id.TryGetValue(k, out int x)) { x = id.Count; id[k] = x; } m[i] = x; }\n"
   "    var e = new Dictionary<long, int>();\n"
   "    for (int t = 0; t < tri.Length; t += 3) for (int s = 0; s < 3; s++) { int a = m[tri[t + s]], b = m[tri[t + (s + 1) % 3]]; if (a == b) continue; long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; e[k] = e.TryGetValue(k, out int c) ? c + 1 : 1; }\n"
   "    return e.Values.Count(c => c == 1);\n"
   "  }")
tr("        var p = new Peca { nome = mf.name, t = mf.transform, lv = mf.sharedMesh.vertices, tri = mf.sharedMesh.triangles };",
   "        var p = new Peca { nome = mf.name, t = mf.transform, lv = mf.sharedMesh.vertices, tri = mf.sharedMesh.triangles, ln = mf.sharedMesh.normals };\n"
   "        p.borda = Borda(p.lv, p.tri); p.aberta = p.borda > 0; p.fn = new Vector3[p.tri.Length / 3];")
tr('    log.AppendLine($"peças da BMX ({pecas.Count}): " + string.Join(", ", pecas.Select(p => $"{p.nome}[{p.tri.Length / 3} tri]")));',
   '    log.AppendLine($"peças da BMX ({pecas.Count}): " + string.Join(", ", pecas.Select(p => $"{p.nome}[{p.tri.Length / 3} tri{(p.aberta ? $", ABERTA {p.borda} bordas: dentro pela face mais perto" : "")}]")));')
tr("      p.tmn[k] = Vector3.Min(a, Vector3.Min(b, c)); p.tmx[k] = Vector3.Max(a, Vector3.Max(b, c));\n    }\n  }",
   "      p.tmn[k] = Vector3.Min(a, Vector3.Min(b, c)); p.tmx[k] = Vector3.Max(a, Vector3.Max(b, c));\n"
   "      if (p.aberta) {   // normal da face, virada para o lado das normais dos vértices (vale com escala negativa)\n"
   "        var nf = Vector3.Cross(b - a, c - a); var nv = Vector3.zero;\n"
   "        if (p.ln != null && p.ln.Length == p.lv.Length) nv = IT.MultiplyVector(p.ln[p.tri[t]] + p.ln[p.tri[t + 1]] + p.ln[p.tri[t + 2]]);\n"
   "        if (nv.sqrMagnitude > 1e-12f && Vector3.Dot(nf, nv) < 0f) nf = -nf; p.fn[k] = nf.normalized;\n"
   "      }\n    }\n  }\n"
   "  /// <summary>Malha aberta: dentro = atrás da face mais perto (até 6 cm); empate (aresta/vértice) = a face mais de frente para o ponto.</summary>\n"
   "  static bool DentroAssinado(Peca p, Vector3 q, out float prof) {\n"
   "    float m2 = 0.06f * 0.06f; int melhor = -1; float melhorCos = 0f; prof = 0f;\n"
   "    for (int t = 0, k = 0; t < p.tri.Length; t += 3, k++) {\n"
   "      Vector3 mn = p.tmn[k], mx = p.tmx[k];\n"
   "      float dx = Mathf.Max(0f, Mathf.Max(mn.x - q.x, q.x - mx.x)), dy = Mathf.Max(0f, Mathf.Max(mn.y - q.y, q.y - mx.y)), dz = Mathf.Max(0f, Mathf.Max(mn.z - q.z, q.z - mx.z));\n"
   "      if (dx * dx + dy * dy + dz * dz > m2 + 1e-9f) continue;\n"
   "      var c = Perto(q, p.w[p.tri[t]], p.w[p.tri[t + 1]], p.w[p.tri[t + 2]]); var v = q - c; float d2 = v.sqrMagnitude;\n"
   "      float cs = d2 > 1e-14f ? Vector3.Dot(v, p.fn[k]) / Mathf.Sqrt(d2) : 0f;\n"
   "      bool maisPerto = d2 < m2 - 1e-9f, empate = !maisPerto && d2 <= m2 + 1e-9f && Mathf.Abs(cs) > Mathf.Abs(melhorCos);\n"
   "      if (maisPerto || empate) { if (maisPerto) m2 = d2; melhor = k; melhorCos = cs; }\n"
   "    }\n"
   "    if (melhor < 0 || melhorCos >= 0f) return false;\n"
   "    prof = Mathf.Sqrt(m2); return true;\n"
   "  }")
tr("    var M = p.t.localToWorldMatrix; Vector3 mn = Vector3.one * 1e9f, mx = -mn;",
   "    var M = p.t.localToWorldMatrix; var IT = M.inverse.transpose; Vector3 mn = Vector3.one * 1e9f, mx = -mn;")
# Medir: "dentro"
tr("        float fundo = 0f; int n = 0;\n        foreach (var q in corpo[g]) {\n          if (!NaCaixa(p, q, 0f) || !Dentro(p, q)) continue;\n          n++; if (n <= 300) fundo = Mathf.Max(fundo, Dist(p, q, 0.06f) * 1000f);\n        }\n        if (n == 0) continue;\n        dentroQ.Add($\"{GRUPO[g]}×{p.nome} {fundo:F1}mm({n}v)\");",
   "        float fundo = 0f; int n = 0, nPar = 0, sFundo = -1; var lg = corpo[g]; var ls = corpoSmr[g];\n"
   "        for (int vi = 0; vi < lg.Count; vi++) {\n"
   "          var q = lg[vi]; if (!NaCaixa(p, q, 0f)) continue;\n"
   "          float prof = -1f; bool par = Dentro(p, q);\n"
   "          if (p.aberta) { if (par) nPar++; if (!DentroAssinado(p, q, out prof)) continue; } else if (!par) continue;\n"
   "          n++; if (n <= 300) { float fm = (prof >= 0f ? prof : Dist(p, q, 0.06f)) * 1000f; if (fm > fundo) { fundo = fm; sFundo = ls[vi]; } }\n"
   "        }\n"
   "        if (p.aberta && nPar > 0) parAntiga.Add($\"{GRUPO[g]}×{p.nome} {nPar}v\");\n"
   "        if (n == 0) continue;\n"
   "        dentroQ.Add($\"{GRUPO[g]}×{p.nome} {fundo:F1}mm({n}v; {(sFundo >= 0 && sFundo < smrNomes.Count ? smrNomes[sFundo] : \"?\")})\");")
tr("    var dentroQ = new List<string>();", "    var dentroQ = new List<string>(); var parAntiga = new List<string>();")
tr('    sb.Append(" | dentro: " + (dentroQ.Count == 0 ? "nada" : string.Join(", ", dentroQ)));',
   '    sb.Append(" | dentro: " + (dentroQ.Count == 0 ? "nada" : string.Join(", ", dentroQ)));\n'
   '    if (parAntiga.Count > 0) sb.Append(" [paridade antiga (malha aberta): " + string.Join(", ", parAntiga) + "]");')
# M2: pé de apoio fora de q26–q32
tr('    if (apoio > apoioMax) { apoioMax = apoio; apoioOnde = tag; }\n    if (apoio > LIM_APOIO) Falha($"{tag}: pé de apoio {apoio:F1} mm acima do chão (> {LIM_APOIO} mm)");',
   "    bool semApoio = qM > 26f && qM < 32f;   // pose aprovada sem pé no chão (passinho E + pé D suspenso na bike)\n"
   "    if (semApoio) { if (apoio > semApoioMax) semApoioMax = apoio; }\n"
   "    else {\n"
   "      if (apoio > apoioMax) { apoioMax = apoio; apoioOnde = tag; }\n"
   '      if (apoio > LIM_APOIO) Falha($"{tag}: pé de apoio {apoio:F1} mm acima do chão (> {LIM_APOIO} mm)");\n'
   "    }")
tr('    sb.Append($"sola E/D {sola[0]:F1}/{sola[1]:F1} mm");',
   '    sb.Append($"sola E/D {sola[0]:F1}/{sola[1]:F1} mm{(semApoio ? " (q26–32: pose sem pé no chão)" : "")}");')
tr("static float solaMin,", "static float semApoioMax, solaMin,")
tr("    solaMin = 9999f;", "    semApoioMax = -9999f; solaMin = 9999f;")
# M3: correção das mãos e ossos
tr("      string md = Medir(j, ped, an, tag, qM);",
   '      string md = Medir(j, ped, an, tag, qM) + $" | IK mão {ped.CorrecaoMaoMm:F1} mm {ped.CorrecaoMaoGraus:F1}°";\n'
   "      if (montando) { corrMaoMax = Mathf.Max(corrMaoMax, ped.CorrecaoMaoMm); corrMaoGMax = Mathf.Max(corrMaoGMax, ped.CorrecaoMaoGraus); }\n"
   '      if (montando && !ossosLogados) { ossosLogados = true; log.AppendLine("  ossos do avatar (mm) × Genies do Blender (avatar_jogo.json 21/10): " + Ossos(an)); }')
tr("  static List<string> falhas = new List<string>(); static string acaoJson;",
   "  static List<string> falhas = new List<string>(); static string acaoJson; static float corrMaoMax, corrMaoGMax; static bool ossosLogados;\n"
   "  static string Ossos(Animator an) {\n"
   "    (HumanBodyBones a, HumanBodyBones b, float r)[] L = { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, 206.5f), (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 202.0f),\n"
   "      (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 206.5f), (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 202.0f), (HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, 123.3f),\n"
   "      (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, 358.3f), (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 309.5f) };\n"
   '    return string.Join(", ", L.Select(x => { var ta = an.GetBoneTransform(x.a); var tb = an.GetBoneTransform(x.b); return ta && tb ? $"{x.a}→{x.b} {(ta.position - tb.position).magnitude * 1000f:F1}/{x.r:F1}" : $"{x.a} ?"; }));\n'
   "  }")
tr("    fase = 0; montagem = 0;", "    corrMaoMax = 0f; corrMaoGMax = 0f; ossosLogados = false; fase = 0; montagem = 0;")
# M4: Pedalar com a rodada15
tr("    if (acaoJson != ACAO_APROVADA) {",
   '    if (typeof(PipaVerse.Pedalar).GetProperty("CorrecaoMaoMm") == null) { Fim("PROVA INVÁLIDA: o Pedalar.cs deste Play não tem a rodada15 (aplicar.sh + Play NOVO)"); return "INVÁLIDA: sem rodada15"; }\n'
   "    if (acaoJson != ACAO_APROVADA) {")
# resumo
tr('    sb.AppendLine($"PÉ × PEDAL:',
   '    sb.AppendLine($"SEM APOIO NA POSE (q26–q32, não conta no pé de apoio): pé mais baixo até {semApoioMax:F1} mm acima do chão | IK das mãos no montar: até {corrMaoMax:F1} mm / {corrMaoGMax:F1}°");\n'
   '    sb.AppendLine($"PÉ × PEDAL:')
tr("=== t02 prova do MONTAR na BMX {System.DateTime.Now:HH:mm:ss}", "=== t02 prova15 do MONTAR na BMX {System.DateTime.Now:HH:mm:ss}")
open(DEST, "w", encoding="utf-8").write(src)
print("ok", DEST)
