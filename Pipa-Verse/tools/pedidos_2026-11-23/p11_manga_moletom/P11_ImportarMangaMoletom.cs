// P11 (25/11/2026) — SÓ DEPOIS DO "APROVADO" DO EDUARDO, com a trava do Unity na mão e FORA do Play.
// Este arquivo fica em tools/ (fora de Assets). Na vaga do Unity: copiar para Assets/Editor/, rodar o menu, conferir o log e APAGAR
// o arquivo de Assets/Editor (ele não faz parte do jogo).
//
// O que faz: troca a GEOMETRIA dentro dos dois assets de malha do moletom rec7sgn6 (mesmo arquivo, mesmo GUID, mesmo fileID
// 4300000 — todo NPC, loja e PecaAvatar continuam apontando para o mesmo asset):
//   Assets/PipaVerse/AvatarProprio/Malhas/WardrobeGear_rec7sgn6TKR4EGZHs_m_10.asset
//   Assets/PipaVerse/AvatarProprio/Malhas/WardrobeGear_rec7sgn6TKR4EGZHs_10.asset
// a partir de tools/pedidos_2026-11-23/p11_manga_moletom/saida_unity/<nome>.malha.json (gerado por p11_gerar_unity.py).
// Bindposes (25, mesma ordem), nome e material não mudam. Confere: 25 bindposes, pesos somando 1, índices de osso < 25,
// contagem de vértices/triângulos igual à do JSON; qualquer diferença aborta sem gravar.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class P11_ImportarMangaMoletom
{
    [System.Serializable]
    class Linha { public float[] v; }

    const string Pasta = "Assets/PipaVerse/AvatarProprio/Malhas/";
    static readonly string[] Nomes = { "WardrobeGear_rec7sgn6TKR4EGZHs_m_10", "WardrobeGear_rec7sgn6TKR4EGZHs_10" };

    [MenuItem("PipaVerse/P11/Importar manga do moletom (aprovada)")]
    public static void Importar()
    {
        if (Application.isPlaying) { Debug.LogError("P11: não rodar em Play."); return; }
        string raiz = Path.GetFullPath(Path.Combine(Application.dataPath, "../../tools/pedidos_2026-11-23/p11_manga_moletom/saida_unity"));
        foreach (var nome in Nomes)
        {
            string arq = Path.Combine(raiz, nome + ".malha.json");
            if (!File.Exists(arq)) { Debug.LogError("P11: falta " + arq); return; }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Pasta + nome + ".asset");
            if (mesh == null) { Debug.LogError("P11: asset não encontrado: " + nome); return; }
            var d = MiniJson.Ler(File.ReadAllText(arq));
            var bind = mesh.bindposes;
            if (bind.Length != 25 || (int)(double)d["bindposes"] != 25) { Debug.LogError("P11: bindposes != 25 em " + nome); return; }
            var V = Vetores3(d["vertices"]); var N = Vetores3(d["normals"]); var T = Vetores4(d["tangents"]); var U = Vetores4(d["uv0"]);
            var C = Cores(d["colors"]); var W = Pesos(d["weights"], d["bones"]); var tri = Inteiros(d["triangles"]);
            if (N.Length != V.Length || T.Length != V.Length || U.Length != V.Length || C.Length != V.Length || W.Length != V.Length || tri.Length % 3 != 0)
            { Debug.LogError("P11: tamanhos diferentes no JSON de " + nome); return; }
            foreach (var w in W)
            {
                float s = w.weight0 + w.weight1 + w.weight2 + w.weight3;
                if (Mathf.Abs(s - 1f) > 1e-3f || w.boneIndex0 >= 25 || w.boneIndex1 >= 25 || w.boneIndex2 >= 25 || w.boneIndex3 >= 25)
                { Debug.LogError("P11: peso/osso inválido em " + nome); return; }
            }
            int nvAntes = mesh.vertexCount, ntAntes = mesh.triangles.Length / 3; string nomeMesh = mesh.name;
            Undo.RecordObject(mesh, "P11 manga do moletom");
            mesh.Clear();
            mesh.indexFormat = V.Length > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = V; mesh.normals = N; mesh.tangents = T; mesh.colors32 = C;
            mesh.SetUVs(0, new List<Vector4>(U));
            mesh.boneWeights = W; mesh.bindposes = bind;
            mesh.triangles = tri; mesh.name = nomeMesh;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            Debug.Log($"P11: {nome}: {nvAntes} v / {ntAntes} tri -> {mesh.vertexCount} v / {mesh.triangles.Length / 3} tri; bindposes {mesh.bindposes.Length}; legível {mesh.isReadable}");
        }
        AssetDatabase.SaveAssets();
        Debug.Log("P11: assets gravados. Conferir em Play por setor com p07_medir (manga×tronco e roupa×pele) antes de commitar.");
    }

    static Vector3[] Vetores3(object o) { var l = (List<object>)o; var r = new Vector3[l.Count]; for (int i = 0; i < r.Length; i++) { var a = (List<object>)l[i]; r[i] = new Vector3(F(a[0]), F(a[1]), F(a[2])); } return r; }
    static Vector4[] Vetores4(object o) { var l = (List<object>)o; var r = new Vector4[l.Count]; for (int i = 0; i < r.Length; i++) { var a = (List<object>)l[i]; r[i] = new Vector4(F(a[0]), F(a[1]), F(a[2]), F(a[3])); } return r; }
    static Color32[] Cores(object o) { var l = (List<object>)o; var r = new Color32[l.Count]; for (int i = 0; i < r.Length; i++) { var a = (List<object>)l[i]; r[i] = new Color32((byte)F(a[0]), (byte)F(a[1]), (byte)F(a[2]), (byte)F(a[3])); } return r; }
    static int[] Inteiros(object o) { var l = (List<object>)o; var r = new int[l.Count]; for (int i = 0; i < r.Length; i++) r[i] = (int)F(l[i]); return r; }
    static BoneWeight[] Pesos(object pw, object pb)
    {
        var lw = (List<object>)pw; var lb = (List<object>)pb; var r = new BoneWeight[lw.Count];
        for (int i = 0; i < r.Length; i++)
        {
            var w = (List<object>)lw[i]; var b = (List<object>)lb[i];
            r[i] = new BoneWeight { weight0 = F(w[0]), weight1 = F(w[1]), weight2 = F(w[2]), weight3 = F(w[3]),
                                    boneIndex0 = (int)F(b[0]), boneIndex1 = (int)F(b[1]), boneIndex2 = (int)F(b[2]), boneIndex3 = (int)F(b[3]) };
        }
        return r;
    }
    static float F(object o) => (float)(double)o;

    /// <summary>Leitor de JSON mínimo (objetos, listas, números, textos): o JsonUtility do Unity não lê listas de listas.</summary>
    static class MiniJson
    {
        public static Dictionary<string, object> Ler(string s) { int i = 0; return (Dictionary<string, object>)Valor(s, ref i); }
        static void Esp(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Valor(string s, ref int i)
        {
            Esp(s, ref i); char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++; Esp(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Esp(s, ref i); string k = (string)Valor(s, ref i); Esp(s, ref i); i++; d[k] = Valor(s, ref i); Esp(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return d;
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++; Esp(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Valor(s, ref i)); Esp(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return l;
                }
            }
            if (c == '"') { int f = s.IndexOf('"', i + 1); string t = s.Substring(i + 1, f - i - 1); i = f + 1; return t; }
            int j = i; while (j < s.Length && ("+-0123456789.eE".IndexOf(s[j]) >= 0)) j++;
            double v = double.Parse(s.Substring(i, j - i), System.Globalization.CultureInfo.InvariantCulture); i = j; return v;
        }
    }
}
#endif
