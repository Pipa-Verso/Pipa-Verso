# o12f (12/11/2026): porta as ferramentas de setores da cópia Web (tools/web/WebSetores*.cs) para o projeto principal,
# sem destruir a fonte: mesmo código, outro namespace/classe, pastas em Assets/PipaVerse/Gerado, sem MenuItem (o gerador tem o menu).
import re, os, io
SRC = r"D:\Pipa Verse\Pipa-Verse\tools\web"
DST = r"D:\Pipa Verse\Pipa-Verse\tools\agentes_2026-11-12\o12f_novo\Cidade"
ARQ = {"WebSetores.cs": "CidadeSetores.cs", "WebSetoresV6.cs": "CidadeSetoresV6.cs", "WebSetoresHlod.cs": "CidadeSetoresHlod.cs", "WebSetoresCenas.cs": "CidadeSetoresCenas.cs"}
CAB = "// o12f (12/11/2026): PORTADO de tools/web/{0} (pipeline da cópia Web) para o projeto principal por tools/agentes_2026-11-12/o12f_novo/portar.py.\n// Mesmo algoritmo; muda só: namespace/classe, pastas em Assets/PipaVerse/Gerado/, cena = núcleo gerado (a fonte ReeloCity.unity não é tocada),\n// sem MenuItem e, no Registrar, só as entradas de cena (Use Asset Database no editor). Ver GeradorCidade.cs.\n"
def troca(t, a, b, n=None):
    if a not in t: raise SystemExit("não achei: " + a[:80])
    return t.replace(a, b)
for o, d in ARQ.items():
    t = io.open(os.path.join(SRC, o), encoding="utf-8-sig").read()
    t = t.replace("namespace PipaVerse.Web", "namespace PipaVerse.EditorTools.Cidade")
    t = re.sub(r"\bWebSetoresCenas\b", "CidadeSetoresCenas", t)
    t = re.sub(r"\bWebSetores\b", "CidadeSetores", t)
    t = re.sub(r"^\s*\[MenuItem\([^\n]*\)\]\s*\n", "", t, flags=re.M)
    t = t.replace('"[Web] ', '"[Cidade] ')
    t = t.replace('const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";', 'static string Rel => GeradorCidade.Relatorios;')
    if o == "WebSetores.cs":
        t = troca(t, 'public const string Pasta = "Assets/WebGerado/Setores";', 'public const string Pasta = GeradorCidade.Gerado + "/Cidade/Distante";')
        t = troca(t, 'const string Cena = "Assets/PipaVerse/Cenas/ReeloCity.unity";', 'const string Cena = GeradorCidade.Nucleo;')
    if o == "WebSetoresCenas.cs":
        t = troca(t, 'const string CenaPrincipal = "Assets/PipaVerse/Cenas/ReeloCity.unity";', 'const string CenaPrincipal = GeradorCidade.Nucleo;')
        t = troca(t, 'const string CenaOriginal = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity";', 'static string CenaOriginal => GeradorCidade.FonteAbs;')
        t = troca(t, 'public const string PastaCenas = CidadeSetores.Pasta + "/Cenas";', 'public const string PastaCenas = GeradorCidade.Gerado + "/Cidade/Setores";')
        for p in ("MalhasSetor", "PisosCelula", "ColisorSo", "PlantasCelula"):
            t = troca(t, '"Assets/WebGerado/' + p + '"', 'GeradorCidade.Gerado + "/' + p + '"')
        # área de teste (um bairro): o que está fora fica no núcleo, como hoje
        t = troca(t, """            foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (vai.Contains(r.gameObject)) continue;""", """            foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (vai.Contains(r.gameObject)) continue;
                if (!GeradorCidade.NaArea(r.bounds.center)) { fica++; porqueFica["fora da área de teste"] = porqueFica.TryGetValue("fora da área de teste", out int qa) ? qa + 1 : 1; continue; }""")
        # Registrar: no projeto principal só as cenas (Use Asset Database; sem bundles). O resto do método fica para a build.
        t = troca(t, """            var usos = new Dictionary<string, List<int>>();
            int resNucleo = 0, resSetor = 0;""", """            if (GeradorCidade.SoEntradasDeCena)
            {
                foreach (var gx in new[] { gC, gE }) if (gx != null && gx.entries.Count == 0) aa.RemoveGroup(gx);
                aa.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
                AssetDatabase.SaveAssets();
                return $"Addressables (projeto principal, Use Asset Database): núcleo {CenaPrincipal} endereço ReeloCity ({GrupoNucleo}) + {setores.Count} cenas ({Grupo}); sem grupos compartilhados (só a build precisa)";
            }
            var usos = new Dictionary<string, List<int>>();
            int resNucleo = 0, resSetor = 0;""")
        # 13/11/2026 (coordenador: os 9 prédios encolhidos ficaram com o LOD1 velho nos setores): o cache de MalhasSetor era reaproveitado
        # sem conferir se o modelo mudou. A versão do ARTEFATO importado (AssetDatabase.GetAssetDependencyHash: arquivo .glb/.fbx + .meta +
        # importador) entra no nome do .asset; modelo mudou → nome novo → a cópia é refeita, e as versões velhas da mesma malha são apagadas.
        t = troca(t, """                    string arq = $"{PastaMalhas}/{guidM}_{lid}.asset";
                    var pronta = AssetDatabase.LoadAssetAtPath<Mesh>(arq);
                    if (pronta == null)
                    {""", """                    string versao = AssetDatabase.GetAssetDependencyHash(caminho).ToString();
                    if (versao.Length > 16) versao = versao.Substring(0, 16);
                    string arq = $"{PastaMalhas}/{guidM}_{lid}_v{versao}.asset";
                    var pronta = AssetDatabase.LoadAssetAtPath<Mesh>(arq);
                    if (pronta == null)
                    {
                        // versões velhas desta malha (o nome sem versão, de antes de 13/11, ou outra versão): apagadas
                        foreach (var velho in Directory.GetFiles(PastaMalhas, $"{guidM}_{lid}*.asset"))
                        {
                            var rel = velho.Replace('\\\\', '/'); var nome = Path.GetFileName(rel);
                            if (rel == arq || !(nome == $"{guidM}_{lid}.asset" || nome.StartsWith($"{guidM}_{lid}_v"))) continue;
                            AssetDatabase.DeleteAsset(rel); velhas++;
                        }""")
        t = troca(t, "int criadas = 0, reaproveitadas = 0;", "int criadas = 0, reaproveitadas = 0, velhas = 0;")
        t = troca(t, "({criadas} novas, {reaproveitadas} já existiam)", "({criadas} novas, {reaproveitadas} já existiam na mesma versão do modelo, {velhas} versões velhas apagadas)")
    io.open(os.path.join(DST, d), "w", encoding="utf-8", newline="\n").write(CAB.format(o) + t)
    print(d, len(t))
