# Gera tools/ue/rs/t18_prova3.cs e t23_prova3.cs a partir de matprova3_modelo.cs (mesma prova, dados diferentes).
import os
base = os.path.dirname(os.path.abspath(__file__))
mod = open(os.path.join(base, "matprova3_modelo.cs"), encoding="utf-8").read()
RS = r"D:/Pipa Verse/Pipa-Verse/tools/ue/rs/"

t18 = r'''  const string C = "Assets/PipaVerse/Cenario/CasasNovas/Comprimido/Praca_Casa1/", V = "Assets/PipaVerse/Cenario/CasasNovas/Materiais/";
  static readonly Dictionary<string, float[]> M = new Dictionary<string, float[]> {
    { C + "Wall_001_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { C + "Material_001_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
    { C + "Material_003_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { C + "Material_004_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
    { C + "material_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { C + "Concrete_compr.mat", new[] { 0f, 0.2f, 0f, 0.9f } },
    { C + "Root_compr.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { C + "Tile_compr.mat", new[] { 0f, 0.2f, 0f, 0.5f } },
    { C + "Roof_compr.mat", new[] { 0f, 0.35f, 0f, 0.7f } }, { C + "Tanque_001_compr.mat", new[] { 0f, 0.29f, 0f, 0.5f } },
    { C + "Fer_forgé_compr.mat", new[] { 0.49f, 0.17f, 0f, 0.55f } },
    { V + "Praca_Casa1_v1.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { V + "Praca_Casa1_v2.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
    { V + "Praca_Casa1_v3.mat", new[] { 0f, 0.2f, 0f, 0.85f } }, { V + "Praca_Casa1_v4.mat", new[] { 0f, 0.2f, 0f, 0.85f } },
    { V + "Praca_Casa1_v5.mat", new[] { 0f, 0.2f, 0f, 0.85f } } };
  static readonly (string, string)[] ALVOS = { ("parede_branca", "Wall_001"), ("parede_cor", "Praca_Casa1_v"), ("gradil", "Fer_forg") };
  static readonly float[] DISTS = { 70f, 15f };   // longe (rasante, onde virava espelho) e perto
  static void Carregar() { mats.Clear(); foreach (var kv in M) { var m = AssetDatabase.LoadAssetAtPath<Material>(kv.Key); if (!m) { L("FALTA " + kv.Key); continue; }
      bool g = m.HasProperty("metallicFactor"); mats.Add(new Mat { m = m, pMet = g ? "metallicFactor" : "_Metallic", pRou = g ? "roughnessFactor" : "_Smoothness",
        met0 = kv.Value[0], rou0 = g ? kv.Value[1] : 1f - kv.Value[1], met1 = kv.Value[2], rou1 = g ? kv.Value[3] : 1f - kv.Value[3] }); } }
'''
t23 = r'''  static readonly (string, string)[] ALVOS = { ("grade_predio", "Grade_ferro"), ("porta_aco", "Porta_aco"), ("grade_favela", "CF_Ferro_grade") };
  static readonly float[] DISTS = { 9f, 30f };    // perto (grade/porta de enrolar) e média
  static void Carregar() { mats.Clear(); var antes = new Dictionary<string, string[]>();
    foreach (var l in File.ReadAllLines(DIR + "materiais_antes.tsv")) { var p = l.Split('\t'); if (p.Length >= 5) antes[p[0]] = p; }
    foreach (var l in File.ReadAllLines(DIR + "lista.txt")) { var p = l.Split('\t'); if (p.Length < 5 || !antes.TryGetValue(p[0], out var a)) continue;
      var m = AssetDatabase.LoadAssetAtPath<Material>(p[0]); if (!m) continue; bool g = p[1] == "gltf";
      var x = new Mat { m = m, pMet = g ? "metallicFactor" : "_Metallic", pRou = g ? "roughnessFactor" : "_Smoothness", met0 = float.Parse(a[2], IC), rou0 = float.Parse(a[3], IC), tira = g && p[4] == "1" };
      x.met1 = p[2] != "" ? float.Parse(p[2], IC) : x.met0; x.rou1 = p[3] != "" ? (g ? float.Parse(p[3], IC) : 1f - float.Parse(p[3], IC)) : x.rou0;
      if (g && a[4] != "-") x.tex0 = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(a[4]));
      mats.Add(x); } }
'''
for top, d, car in (("t18", "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t18_casas_distancia/", t18), ("t23", "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t23_texturas/", t23)):
    s = mod.replace("@TOPICO@", top).replace("@DIR@", d).replace("@CARREGAR@", car)
    open(RS + top + "_prova3.cs", "w", encoding="utf-8", newline="\n").write(s)
print("ok")
