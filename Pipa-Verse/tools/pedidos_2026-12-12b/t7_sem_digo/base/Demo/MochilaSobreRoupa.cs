using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// 06/12/2026 (item 6 do Eduardo, manchas azul-marinho atravessando a camisa clara nas costas e na axila andando de bike): a mochila
    /// do jogador (MochilasGenies, vestida por <see cref="RoupasGenies.Vestir"/>) veio do Blender encaixada no corpo; com uma camisa ou
    /// jaqueta mais grossa por cima, as alças ficavam DENTRO do tecido e apareciam através dele. LEI: nada entra em nada.
    /// Ao vestir, na pose do momento: assa a mochila e a roupa vestida (pele não conta), acha para cada vértice da mochila o ponto de
    /// tecido mais perto (até <see cref="Ajustes.alcance"/>) e, se ele está a menos de <see cref="Ajustes.folga"/> por fora do tecido
    /// (distância medida na normal do tecido), empurra para fora o que falta. O empurrão se espalha <see cref="Ajustes.aneis"/> anéis da
    /// malha (a seção inteira da alça anda junta, sem achatar a espessura) e é levado ao espaço da malha pela matriz de pele do próprio
    /// vértice (Σ peso·osso·bindpose)⁻¹ — por isso vale em qualquer pose: alça e camisa seguem os mesmos ossos do tronco e do ombro.
    /// </summary>
    public static class MochilaSobreRoupa
    {
        [System.Serializable]
        public class Ajustes
        {
            /// <summary>false = mochila como veio do Blender.</summary>
            public bool ativo = true;
            /// <summary>Distância mínima (m) entre a face de dentro da mochila e a superfície do tecido.</summary>
            public float folga = 0.006f;
            /// <summary>Até onde (m) procurar o tecido mais perto de cada vértice da mochila.</summary>
            public float alcance = 0.06f;
            /// <summary>Anéis da malha por onde o empurrão se espalha (a espessura da alça anda junto).</summary>
            public int aneis = 2;
            /// <summary>Empurrão máximo (m) num vértice (protege contra um ponto de tecido mal escolhido).</summary>
            public float maxEmpurrao = 0.03f;
            /// <summary>Só conta a camada de FORA do tecido: normal do tecido × normal da pele mais perto ≥ isto (o forro do moletom,
            /// com a normal virada para o corpo, não conta — medido no Play 06/12: ele puxava a alça para dentro, até 46 mm).</summary>
            public float cosCamadaFora = 0.2f;
            /// <summary>Até onde (m) procurar a pele embaixo de cada ponto de tecido (mais longe = peça solta, conta como de fora).</summary>
            public float alcancePele = 0.12f;
            /// <summary>Quantas vezes repetir medida + empurrão até ninguém ficar dentro.</summary>
            public int passes = 4;
        }

        static Ajustes atual;
        /// <summary>Valores de Resources/ajustes_mochila_roupa.json (sem o arquivo valem os padrões).</summary>
        public static Ajustes Atual
        {
            get
            {
                if (atual != null) return atual;
                atual = new Ajustes();
                var txt = Resources.Load<TextAsset>("ajustes_mochila_roupa");
                if (txt != null) JsonUtility.FromJsonOverwrite(txt.text, atual);
                return atual;
            }
        }

        struct PontoTecido { public Vector3 p, n; }

        /// <summary>Empurra a mochila <paramref name="mochila"/> para fora da roupa vestida no avatar <paramref name="raiz"/>.
        /// Devolve quantos vértices andaram.</summary>
        public static int Ajustar(GameObject mochila, Transform raiz)
        {
            var aj = Atual;
            if (!aj.ativo || mochila == null || raiz == null) return 0;
            float folga = Mathf.Max(0.001f, aj.folga), alcance = Mathf.Max(folga * 2f, aj.alcance);
            var grade = Tecido(mochila, raiz, aj, alcance, out var nomes, out int nTecido, out int forro);
            if (grade == null) { Debug.Log("[Mochila] sobre roupa: nenhuma roupa vestida (nada a afastar)"); return 0; }
            Vector3Int Chave(Vector3 p) => ChaveDe(p, alcance);
            var tmp = new Mesh();
            int movidos = 0, dentroDepois = 0, coladoDepois = 0, passesUsados = 0; float maior = 0f;
            foreach (var smr in mochila.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
                int n = smr.sharedMesh.vertexCount;
                var viz = Vizinhos(smr.sharedMesh, n);
                Mesh copia = null;
                var mudados = new bool[n];
                // 06/12/2026: repete medida + empurrão (no máx. aj.passes): na barra do moletom o tecido muda de direção e, depois do
                // 1º empurrão, o ponto de tecido mais perto passa a ser outro (medido no Play: 8 vértices ainda 1–3,6 mm dentro)
                for (int passe = 0; passe < Mathf.Max(1, aj.passes); passe++)
                {
                    smr.BakeMesh(tmp, false);
                    var m = smr.transform.localToWorldMatrix;
                    var vs = tmp.vertices;
                    if (vs.Length != n) break;
                    var precisa = new float[n]; var dir = new Vector3[n]; bool algum = false;
                    for (int i = 0; i < n; i++)
                    {
                        var p = m.MultiplyPoint3x4(vs[i]);
                        if (!MaisPerto(grade, Chave(p), p, alcance, out var g)) continue;
                        float sd = Vector3.Dot(p - g.p, g.n);
                        if (sd >= folga - 0.0005f) continue;
                        precisa[i] = Mathf.Min(folga - sd, Mathf.Max(folga, aj.maxEmpurrao)); dir[i] = g.n; algum = true;
                    }
                    if (!algum) break;
                    passesUsados = Mathf.Max(passesUsados, passe + 1);
                    // espalha o empurrão pelos anéis da malha (a seção da alça anda junta, sem achatar)
                    for (int a = 0; a < Mathf.Max(0, aj.aneis); a++)
                    {
                        var nv = (float[])precisa.Clone(); var nd = (Vector3[])dir.Clone();
                        for (int i = 0; i < n; i++)
                            foreach (int j in viz[i])
                                if (precisa[j] > nv[i]) { nv[i] = precisa[j]; nd[i] = dir[j]; }
                        precisa = nv; dir = nd;
                    }
                    // leva o deslocamento do mundo para o espaço da malha pela matriz de pele do próprio vértice
                    var malha = smr.sharedMesh;
                    var ossos = smr.bones; var binds = malha.bindposes; var pesos = malha.boneWeights;
                    var orig = malha.vertices;
                    for (int i = 0; i < n; i++)
                    {
                        if (precisa[i] <= 0f) continue;
                        var dMundo = dir[i] * precisa[i];
                        var dMalha = (pesos.Length == n && ossos.Length > 0) ? DaPele(pesos[i], ossos, binds).inverse.MultiplyVector(dMundo)
                                                                              : m.inverse.MultiplyVector(dMundo);
                        if (!float.IsFinite(dMalha.x) || !float.IsFinite(dMalha.y) || !float.IsFinite(dMalha.z)) continue;
                        orig[i] += dMalha; mudados[i] = true; maior = Mathf.Max(maior, precisa[i]);
                    }
                    if (copia == null) { copia = Object.Instantiate(malha); copia.name = malha.name + "_sobre_roupa"; }
                    copia.vertices = orig;
                    copia.RecalculateBounds();
                    smr.sharedMesh = copia;
                }
                foreach (bool b in mudados) if (b) movidos++;
                // conferência: dentro (abaixo da superfície de fora) tem que dar 0; colado = a menos de folga − 1 mm
                smr.BakeMesh(tmp, false);
                var mf = smr.transform.localToWorldMatrix;
                foreach (var v in tmp.vertices)
                {
                    var p = mf.MultiplyPoint3x4(v);
                    if (!MaisPerto(grade, Chave(p), p, alcance, out var g)) continue;
                    float sd = Vector3.Dot(p - g.p, g.n);
                    if (sd < 0f) dentroDepois++; else if (sd < folga - 0.001f) coladoDepois++;
                }
            }
            Object.Destroy(tmp);
            Debug.Log($"[Mochila] sobre roupa: {movidos} vértices afastados (maior {maior * 1000f:0.0} mm, folga {folga * 1000f:0} mm), " +
                      $"tecido {nomes.Count} malhas/{nTecido} pontos de fora (forro fora: {forro}) ({string.Join(", ", nomes)}), dentro depois={dentroDepois} colados<{(folga * 1000f - 1f):0}mm={coladoDepois} passes={passesUsados}");
            return movidos;
        }

        static Vector3Int ChaveDe(Vector3 p, float celula) => new Vector3Int(Mathf.FloorToInt(p.x / celula), Mathf.FloorToInt(p.y / celula), Mathf.FloorToInt(p.z / celula));

        /// <summary>Pontos da camada de FORA da roupa vestida (peças "roupa" do catálogo e roupa_genies_* da loja, nunca a pele nem a
        /// mochila), numa grade de célula <paramref name="alcance"/>. Ponto cuja normal não concorda com a da pele embaixo (forro, avesso)
        /// fica de fora. null = nenhuma roupa vestida.</summary>
        static Dictionary<Vector3Int, List<PontoTecido>> Tecido(GameObject mochila, Transform raiz, Ajustes aj, float alcance, out List<string> nomes, out int nTecido, out int forro)
        {
            nomes = new List<string>(); nTecido = 0; forro = 0;
            var montado = raiz.GetComponentInParent<AvatarProprio.AvatarMontado>();
            var tecidos = new List<SkinnedMeshRenderer>(); var peles = new List<SkinnedMeshRenderer>();
            foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                if (smr == null || smr.sharedMesh == null || (mochila != null && smr.transform.IsChildOf(mochila.transform))) continue;
                string papel = null;
                if (montado != null) montado.papeis.TryGetValue(smr, out papel);
                if (papel == "pele") { peles.Add(smr); continue; }
                bool roupa = papel == "roupa";
                if (!roupa)
                    for (var t = smr.transform; t != null && t != raiz; t = t.parent)
                        if (t.name.StartsWith("roupa_genies_") && !t.name.Contains("mochila")) { roupa = true; break; }
                if (roupa) { tecidos.Add(smr); nomes.Add(smr.name); }
            }
            if (tecidos.Count == 0) return null;
            var tmp = new Mesh();
            float cp = Mathf.Max(0.02f, aj.alcancePele);
            var pele = new Dictionary<Vector3Int, List<PontoTecido>>();
            foreach (var smr in peles) Assar(smr, tmp, (p, n) => { var k = ChaveDe(p, cp); if (!pele.TryGetValue(k, out var l)) pele[k] = l = new List<PontoTecido>(); l.Add(new PontoTecido { p = p, n = n }); });
            var grade = new Dictionary<Vector3Int, List<PontoTecido>>();
            int nT = 0, nF = 0;
            foreach (var smr in tecidos)
                Assar(smr, tmp, (p, n) =>
                {
                    if (pele.Count > 0 && MaisPerto(pele, ChaveDe(p, cp), p, cp, out var sp) && Vector3.Dot(n, sp.n) < aj.cosCamadaFora) { nF++; return; }
                    var k = ChaveDe(p, alcance);
                    if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<PontoTecido>();
                    l.Add(new PontoTecido { p = p, n = n }); nT++;
                });
            Object.Destroy(tmp);
            nTecido = nT; forro = nF;
            return grade;
        }

        static void Assar(SkinnedMeshRenderer smr, Mesh tmp, System.Action<Vector3, Vector3> cada)
        {
            smr.BakeMesh(tmp, false);
            var m = smr.transform.localToWorldMatrix;
            var vs = tmp.vertices; var ns = tmp.normals;
            if (ns == null || ns.Length != vs.Length) { tmp.RecalculateNormals(); ns = tmp.normals; }
            for (int i = 0; i < vs.Length; i++) cada(m.MultiplyPoint3x4(vs[i]), m.MultiplyVector(ns[i]).normalized);
        }

        /// <summary>Conferência (teste e log): na pose ATUAL, vértices da mochila perto do tecido, quantos DENTRO (abaixo da superfície de
        /// fora), quantos a menos de 3 mm, e o pior (mm; negativo = dentro).</summary>
        public static string Medir(GameObject mochila, Transform raiz)
        {
            var aj = Atual; float alcance = Mathf.Max(aj.folga * 2f, aj.alcance);
            var grade = Tecido(mochila, raiz, aj, alcance, out var nomes, out int nTecido, out int forro);
            if (grade == null) return "sem roupa";
            var tmp = new Mesh(); int total = 0, dentro = 0, colado = 0; float pior = 1f;
            foreach (var smr in mochila.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                Assar(smr, tmp, (p, n) =>
                {
                    if (!MaisPerto(grade, ChaveDe(p, alcance), p, alcance, out var g)) return;
                    total++; float sd = Vector3.Dot(p - g.p, g.n); pior = Mathf.Min(pior, sd);
                    if (sd < 0f) dentro++; else if (sd < 0.003f) colado++;
                });
            Object.Destroy(tmp);
            return $"roupa=[{string.Join(",", nomes)}] pontos de fora={nTecido} forro={forro} | mochila perto do tecido={total} DENTRO={dentro} colados<3mm={colado} pior={pior * 1000f:0.0} mm";
        }

        /// <summary>Ponto de tecido mais perto de <paramref name="p"/> (até <paramref name="alcance"/>), nas 27 células em volta.</summary>
        static bool MaisPerto(Dictionary<Vector3Int, List<PontoTecido>> grade, Vector3Int k, Vector3 p, float alcance, out PontoTecido melhor)
        {
            melhor = default; float best = alcance * alcance; bool achou = false;
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
            {
                if (!grade.TryGetValue(new Vector3Int(k.x + x, k.y + y, k.z + z), out var l)) continue;
                foreach (var c in l) { float d = (c.p - p).sqrMagnitude; if (d < best) { best = d; melhor = c; achou = true; } }
            }
            return achou;
        }

        /// <summary>Matriz de pele do vértice (malha → mundo): Σ peso · osso.localToWorld · bindpose.</summary>
        static Matrix4x4 DaPele(BoneWeight w, Transform[] ossos, Matrix4x4[] binds)
        {
            var r = new Matrix4x4();
            void Soma(int i, float p)
            {
                if (p <= 0f || i < 0 || i >= ossos.Length || i >= binds.Length || ossos[i] == null) return;
                var mm = ossos[i].localToWorldMatrix * binds[i];
                for (int c = 0; c < 16; c++) r[c] += mm[c] * p;
            }
            Soma(w.boneIndex0, w.weight0); Soma(w.boneIndex1, w.weight1); Soma(w.boneIndex2, w.weight2); Soma(w.boneIndex3, w.weight3);
            return r;
        }

        /// <summary>Vizinhos de cada vértice pelas arestas dos triângulos; vértices na mesma posição (costura de UV) contam juntos.</summary>
        static List<int>[] Vizinhos(Mesh malha, int n)
        {
            var viz = new List<int>[n];
            for (int i = 0; i < n; i++) viz[i] = new List<int>(6);
            var tris = malha.triangles;
            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                viz[a].Add(b); viz[a].Add(c); viz[b].Add(a); viz[b].Add(c); viz[c].Add(a); viz[c].Add(b);
            }
            var vs = malha.vertices; var mesmo = new Dictionary<Vector3, int>();
            for (int i = 0; i < n; i++)
            {
                if (mesmo.TryGetValue(vs[i], out int j)) { viz[i].Add(j); viz[j].Add(i); }
                else mesmo[vs[i]] = i;
            }
            return viz;
        }
    }
}
