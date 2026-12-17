# t31 rodada 2 (12/11/2026): peças da BMX pelo nome-base. Só a BMX_Azul tem os nomes "Bars", "Grip", "Grip.001", "Front Wheel",
# "Peg.002"... que o GuidaoBike (GuidaoBike.cs:18-19) e os clipes de barspin (Resources/BMX/*_bike.json) usam; Vermelha (.001/.002/
# .003/.004-.007), Lilás (.002/.004/.005/.008-.011) e Preta (.003/.006/.007/.012-.015) têm sufixo → transform.Find/porNome não acham:
# guidão não esterça, mãos não seguem a manopla, barspin não gira o guidão.
# Correção mínima: Bicicleta.Awake registra, para cada nome canônico (o da Azul) que não existe na bike, a peça de mesmo nome-base
# (sem ".NNN") mais perta da posição local da peça na Azul (Grip esq./dir. e os 4 pegs frente/trás + lado); GuidaoBike.Capturar pega
# a peça pelo Bicicleta (exato primeiro, depois o apelido). A Azul não muda (todos os nomes canônicos já existem nela).
# Uso: python patch_pecas.py aplicar|conferir|desfazer <pasta Scripts>   (conferir não grava; desfazer troca de volta só os 3 trechos)
import sys, io, os
modo, S = sys.argv[1], sys.argv[2]
TROCAS = {
 "Bicicleta.cs": [
  ("""                else if (t.name.Contains("Wheel") || t.name.StartsWith("Hear hub")) rodas.Add(p);
            }
            col = GetComponent<Collider>();""",
   """                else if (t.name.Contains("Wheel") || t.name.StartsWith("Hear hub")) rodas.Add(p);
            }
            ApelidosDaAzul();
            col = GetComponent<Collider>();"""),
  ("""        /// <summary>Peça pelo nome numa posição/rotação local (manobras BMX); volta ao repouso com <see cref="PecasNoRepouso"/>.</summary>
        public void PorPeca(string nome, Vector3 pos, Quaternion rot)""",
   """        /// <summary>12/11/2026 (t31, "joga as mãozinhas para lá"): nomes das peças da BMX_Azul (os do GuidaoBike e dos clipes de
        /// barspin) e a posição local de cada uma nela (Objetos/BMX/BMX_Azul.prefab). As outras BMX têm o mesmo modelo com sufixo
        /// (Grip.002, Peg.004…, Bars.001…): cada nome que faltar aponta para a peça de mesmo nome-base mais perto desta posição
        /// (esquerda/direita, frente/trás). Na Azul nada muda: todos estes nomes já existem nela.</summary>
        static readonly (string nome, Vector3 pos)[] PECAS_AZUL = {
            ("Bars", new Vector3(-0.002f, 0.755f, 0.627f)), ("Forks", new Vector3(0f, 0.646f, 0.594f)), ("Front Wheel", new Vector3(-0.004f, 0.255f, 0.703f)),
            ("Grip", new Vector3(-0.165f, 0.920f, 0.571f)), ("Grip.001", new Vector3(0.161f, 0.921f, 0.571f)),
            ("Peg", new Vector3(0.098f, 0.257f, -0.408f)), ("Peg.001", new Vector3(-0.105f, 0.257f, -0.408f)),
            ("Peg.002", new Vector3(0.106f, 0.257f, 0.699f)), ("Peg.003", new Vector3(-0.114f, 0.257f, 0.699f)),
            ("Silver iron", new Vector3(-0.001f, 0.723f, 0.578f)), ("Stem", new Vector3(-0.001f, 0.740f, 0.567f)) };

        static string NomeBase(string n)
        {
            int k = n.LastIndexOf('.');
            if (k <= 0 || k == n.Length - 1) return n;
            for (int i = k + 1; i < n.Length; i++) if (!char.IsDigit(n[i])) return n;
            return n.Substring(0, k);
        }

        void ApelidosDaAzul()
        {
            var usadas = new HashSet<Peca>(porNome.Values);
            foreach (var (nome, pos) in PECAS_AZUL)
            {
                if (porNome.ContainsKey(nome)) continue;
                string b = NomeBase(nome); Peca melhor = null; float dMin = 0.06f;   // pegs/manoplas vizinhos ficam a ≥ 0,2 m
                foreach (Transform t in transform)
                {
                    if (NomeBase(t.name) != b) continue;
                    var p = porNome.TryGetValue(t.name, out var q) ? q : null; if (p == null) continue;
                    float d = Vector3.Distance(p.pos, pos);
                    if (d < dMin) { dMin = d; melhor = p; }
                }
                if (melhor != null) porNome[nome] = melhor;
            }
        }

        /// <summary>Peça pelo nome exato ou pelo nome da BMX_Azul (<see cref="PECAS_AZUL"/>); null se não houver.</summary>
        public Transform PecaPorNome(string nome) => porNome.TryGetValue(nome, out var p) ? p.t : null;

        /// <summary>Peça pelo nome numa posição/rotação local (manobras BMX); volta ao repouso com <see cref="PecasNoRepouso"/>.</summary>
        public void PorPeca(string nome, Vector3 pos, Quaternion rot)"""),
 ],
 "Bike/GuidaoBike.cs": [
  ("""for (int i = 0; i < lista.Length; i++) { tsT[i] = b.transform.Find(lista[i]); if (tsT[i] != null) n++; }""",
   """for (int i = 0; i < lista.Length; i++) { tsT[i] = b.PecaPorNome(lista[i]); if (tsT[i] != null) n++; }   // 12/11 (t31): também Grip.002 etc. (Bicicleta.PECAS_AZUL)"""),
 ],
}
ok = True; novos = {}
for arq, trocas in TROCAS.items():
    p = os.path.join(S, arq); txt = io.open(p, encoding="utf-8-sig", newline="").read(); bom = io.open(p, "rb").read(3) == b"\xef\xbb\xbf"
    eol = "\r\n" if "\r\n" in txt else "\n"   # mantém o fim de linha do arquivo
    for a, b in trocas:
        a, b = a.replace("\n", eol), b.replace("\n", eol)
        na, nb = txt.count(a), txt.count(b)
        if modo == "desfazer":
            if nb == 1: txt = txt.replace(b, a); print(f"{arq}: trecho desfeito")
            else: print(f"{arq}: trecho não está aplicado (achou {nb}) — nada a desfazer")
            continue
        if nb >= 1: print(f"{arq}: já aplicado"); continue
        if na != 1: print(f"{arq}: trecho não bate 1 vez (achou {na}) — NÃO aplico"); ok = False; continue
        txt = txt.replace(a, b); print(f"{arq}: trecho ok")
    novos[p] = (txt, bom)
if not ok: sys.exit(1)
if modo in ("aplicar", "desfazer"):
    for p, (txt, bom) in novos.items():
        with io.open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="") as f: f.write(txt)
    print("APLICADO" if modo == "aplicar" else "DESFEITO")
else:
    print("CONFERIDO (nada gravado)")
