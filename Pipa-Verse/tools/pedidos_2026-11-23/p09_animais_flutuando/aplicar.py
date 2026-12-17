# -*- coding: utf-8 -*-
"""P09 (23/11/2026) — liga todos os bichos (e o chão das pessoas) à física única de apoio no chão (ChaoMundo + ApoioNoChao).
Edições PONTUAIS: relê cada arquivo do disco, exige exatamente 1 ocorrência de cada trecho; se algum não bater, NÃO grava nada.
Só rodar com tools/.trava_unity (e tools/.trava_codigo) na mão e FORA do Play.
Uso: python -I aplicar.py [--ensaio]   (--ensaio: só confere, não grava)
"""
import os, shutil, sys

RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
AQUI = os.path.dirname(os.path.abspath(__file__))
NOVOS = {"Mundo/ChaoMundo.cs": os.path.join(AQUI, "novo/Scripts/Mundo/ChaoMundo.cs"),
         "Mundo/ApoioNoChao.cs": os.path.join(AQUI, "novo/Scripts/Mundo/ApoioNoChao.cs")}

def L(s): return s.replace("\r\n", "\n")

# o LateUpdate antigo do cão (raio 0,6/0,8 m) é APAGADO inteiro (LEI: substituído = apagado): só esse método (chaves casadas)
CORTE_CAO = ("@CORTE@",
             "        void LateUpdate()\n        {\n            if (visual == null) return;\n            // assenta o visual no chão de verdade",
             "        // 23/11/2026 (P09): o LateUpdate do assentar do visual (raio próprio 0,6/0,8 m) foi APAGADO; agora é o ApoioNoChao (física única ChaoMundo)\n")

PATCHES = {
 # ---- bichos da mata: só tinham a altura do NavMesh
 "Animais/BichoMata.cs": [(
  "            anim = GetComponentInChildren<Animator>();\n            if (anim != null && anim.runtimeAnimatorController != null)",
  "            anim = GetComponentInChildren<Animator>();\n"
  "            // 23/11/2026 (P09): a altura vem do chão real (física única ChaoMundo), não do NavMesh — capivara flutuando na foto\n"
  "            if (anim != null)\n            {\n                float comp = 0f; foreach (var r in GetComponentsInChildren<Renderer>()) comp = Mathf.Max(comp, Mathf.Max(r.bounds.size.x, r.bounds.size.z));\n"
  "                gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, comp * 0.6f);\n            }\n"
  "            if (anim != null && anim.runtimeAnimatorController != null)")],
 # ---- cão de rua: raio curto (0,6 acima/0,8 abaixo) próprio -> física única
 "Animais/AnimaisCidade.cs": [(
  "            var col = gameObject.AddComponent<CapsuleCollider>();\n            col.direction = 2; col.radius = 0.12f; col.height = 0.7f; col.center = new Vector3(0, 0.2f, 0.05f);\n            ySuave = transform.position.y;",
  "            var col = gameObject.AddComponent<CapsuleCollider>();\n            col.direction = 2; col.radius = 0.12f; col.height = 0.7f; col.center = new Vector3(0, 0.2f, 0.05f);\n            ySuave = transform.position.y;\n"
  "            gameObject.AddComponent<ApoioNoChao>().Usar(visual, true, 0.6f * esc);   // 23/11/2026 (P09): física única de apoio no chão"),
  ("        Quaternion inclinacao = Quaternion.identity;\n        Vector3 raioDe, chaoNormal = Vector3.up; float chaoY; bool temChao; int raioQuadro = -999;\n", ""),
  CORTE_CAO],
 # ---- galinha: raio curto e só andando
 "Animais/GalinhasMundo.cs": [(
  "            ySuave = transform.position.y;\n            Assentar(true);\n            anim.Play(\"Parada\", 0, Rand(0f, 1f));",
  "            ySuave = transform.position.y;\n            Assentar(true);\n"
  "            gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, false, 0.3f);   // 23/11/2026 (P09): parada também, gravidade\n"
  "            anim.Play(\"Parada\", 0, Rand(0f, 1f));"),
  ("            var o = transform.position + Vector3.up * 0.5f;\n            if (Physics.Raycast(o, Vector3.down, out var h, 1.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))\n            {\n                ySuave = imediato ? h.point.y : Mathf.Lerp(ySuave, h.point.y, 1f - Mathf.Exp(-20f * Time.deltaTime));",
   "            // 23/11/2026 (P09): chão pela física única (raio de 1 m acima a 40 m abaixo; antes 0,5/0,7 m e errava longe do chão)\n"
   "            if (ChaoMundo.Medir(transform.position, transform, out var chY))\n            {\n                ySuave = imediato ? chY : Mathf.Lerp(ySuave, chY, 1f - Mathf.Exp(-20f * Time.deltaTime));")],
 # ---- gato: idem
 "Animais/GatosMundo.cs": [(
  "            ySuave = transform.position.y; Assentar(true);\n",
  "            ySuave = transform.position.y; Assentar(true);\n"
  "            gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, 0.45f);   // 23/11/2026 (P09): parado também, gravidade\n"),
  ("            if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out var h, 1.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))\n            {\n                ySuave = imediato ? h.point.y : Mathf.Lerp(ySuave, h.point.y, 1f - Mathf.Exp(-20f * Time.deltaTime));",
   "            // 23/11/2026 (P09): chão pela física única (raio de 1 m acima a 40 m abaixo; antes 0,5/0,7 m e errava longe do chão)\n"
   "            if (ChaoMundo.Medir(transform.position, transform, out var chY))\n            {\n                ySuave = imediato ? chY : Mathf.Lerp(ySuave, chY, 1f - Mathf.Exp(-20f * Time.deltaTime));")],
 # ---- cachorro da missão: só NavMesh
 "Demo/Cachorro.cs": [(
  "            if (NavMesh.SamplePosition(transform.position, out var hit, 4f, NavMesh.AllAreas)) agente.Warp(hit.position);\n            casa = transform.position;",
  "            if (NavMesh.SamplePosition(transform.position, out var hit, 4f, NavMesh.AllAreas)) agente.Warp(hit.position);\n"
  "            gameObject.AddComponent<ApoioNoChao>().Usar(inst.transform, true, 0.6f);   // 23/11/2026 (P09): física única de apoio no chão\n"
  "            casa = transform.position;")],
 # ---- cachorro do dono (Arena/cidade): NavMesh ou raio próprio de 0,8/1,2 m só quando anda sem agente
 "Mundo/PovoarArena/CaoDoDono.cs": [(
  "            angulo = Random.value * 360f; donoAntes = d.position;\n",
  "            angulo = Random.value * 360f; donoAntes = d.position;\n"
  "            if (a != null) gameObject.AddComponent<ApoioNoChao>().Usar(a.transform, true, 0.6f);   // 23/11/2026 (P09): física única de apoio no chão\n"),
  ("                if (Physics.Raycast(transform.position + Vector3.up * 0.8f, Vector3.down, out var h, 2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore))\n"
   "                    transform.position = new Vector3(transform.position.x, h.point.y, transform.position.z);",
   "                if (ChaoMundo.Medir(transform.position, transform, out var chY))   // 23/11/2026 (P09): física única (era raio de 0,8/1,2 m)\n"
   "                    transform.position = new Vector3(transform.position.x, chY, transform.position.z);")],
 # ---- pessoas: o chão dos pés é a MESMA máscara da física única
 "Avatar/PesNoChaoNpc.cs": [(
  "        static readonly int MascaraChao = Tri.MascaraCenario & ~(1 << 13);",
  "        static readonly int MascaraChao = ChaoMundo.Mascara;   // 23/11/2026 (P09): física única (era Tri.MascaraCenario & ~(1 << 13), igual)")],
}

# ---- SÓ com --nav e SÓ DEPOIS de refazer Resources/NavMeshBairros/Vila e PracaVento (tools/ue/rs/p09_nav_vila.cs "assar ..."):
# o AssetDatabase.CreateAsset renomeia o NavMeshData para o nome do ARQUIVO ("Vila", "PracaVento"; conferido nos bytes dos .asset),
# então nomes.Contains("NavMesh_Vila") nunca valeu: no Play ficavam DOIS NavMesh sobrepostos na Vila e na Praça do Vento — o da cena
# (refeito 16/11) e o dos Recursos (Vila 11/11, PracaVento 13/11, de antes da O12). Com isto fica só o dos Recursos, refeito hoje.
PATCHES_NAV = {
 "Mundo/PovoarCidade.cs": [(
  "if ((s.name == \"Navegacao\" && nomes.Contains(\"NavMesh_Vila\")) || (s.name == \"Navegacao_PracaVento\" && nomes.Contains(\"NavMesh_PracaVento\")))",
  "// 23/11/2026 (P09): o CreateAsset dá ao NavMeshData o nome do arquivo (\"Vila\"), nunca \"NavMesh_Vila\" — a da cena nunca saía (2 NavMesh sobrepostos)\n"
  "                if ((s.name == \"Navegacao\" && (nomes.Contains(\"Vila\") || nomes.Contains(\"NavMesh_Vila\"))) || (s.name == \"Navegacao_PracaVento\" && (nomes.Contains(\"PracaVento\") || nomes.Contains(\"NavMesh_PracaVento\"))))")],
}
if "--nav" in sys.argv: PATCHES = PATCHES_NAV; NOVOS = {}

MARCA = "23/11/2026 (P09)"

def arg(nome):
    return sys.argv[sys.argv.index(nome) + 1] if nome in sys.argv else None

def cortar_metodo(t, ini):
    """Apaga SÓ o método que começa em `ini` (casa as chaves); o resto da classe (inclusive o que outro agente pôs depois) fica."""
    i = t.find(ini); k = t.find("{", i); nivel = 0
    for j in range(k, len(t)):
        if t[j] == "{": nivel += 1
        elif t[j] == "}":
            nivel -= 1
            if nivel == 0:
                fim = t.find("\n", j); return t[:i], t[fim + 1 if fim >= 0 else len(t):]
    raise ValueError("chaves sem par")

def main():
    """--ensaio: só confere. --fonte DIR: lê os .cs de DIR (mesma árvore de Scripts) em vez do Assets.
    --copia DIR: grava o resultado em DIR (mesma árvore) em vez do Assets — para ensaio/compilação a seco."""
    ensaio = "--ensaio" in sys.argv
    fonte = arg("--fonte") or RAIZ; destino = arg("--copia") or RAIZ
    if destino == RAIZ and not ensaio and not os.path.isdir(os.path.join(os.path.dirname(AQUI), "..", ".trava_unity")):
        print("FALHA: gravar no Assets exige tools/.trava_unity"); return 1
    novos = {}
    for rel, pares in PATCHES.items():
        p = os.path.join(fonte, rel)
        if not os.path.exists(p): p = os.path.join(RAIZ, rel)   # --fonte com só os arquivos do outro patch: o resto vem do Assets
        with open(p, "r", encoding="utf-8-sig") as f: txt = f.read()
        with open(p, "rb") as f: bom = f.read(3) == b"\xef\xbb\xbf"
        crlf = "\r\n" in txt; t = L(txt)
        if MARCA in t:   # todo trecho novo do P09 leva a MARCA: rodar de novo não duplica (o P04 não usa este texto)
            print(f"já aplicado: {rel} (pulado)"); continue
        for par in pares:
            if par[0] == "@CORTE@":
                _, ini, fim = par
                if t.count(L(ini)) != 1: print(f"FALHA {rel}: corte não achado ({t.count(L(ini))}x)"); return 1
                antes, depois = cortar_metodo(t, L(ini))
                t = antes + L(fim) + depois; continue
            a, b = par
            n = t.count(L(a))
            if n != 1: print(f"FALHA {rel}: trecho encontrado {n}x: {a[:70]!r}"); return 1
            t = t.replace(L(a), L(b))
        novos[rel] = (os.path.join(destino, rel), t.replace("\n", "\r\n") if crlf else t, bom)
    for rel in list(NOVOS):
        q = os.path.join(fonte, rel)
        if os.path.exists(q):
            if open(q, "rb").read() == open(NOVOS[rel], "rb").read(): print(f"já aplicado: {rel} (pulado)"); NOVOS.pop(rel); continue
            print(f"já existe (outra versão do P09; os aplicadores da 2ª volta cuidam dela): {rel} (pulado)"); NOVOS.pop(rel); continue
    print("conferido:", ", ".join(list(novos) + list(NOVOS)))
    if ensaio: return 0
    for rel, (p, t, bom) in novos.items():
        os.makedirs(os.path.dirname(p), exist_ok=True)
        with open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="") as f: f.write(t)
    for rel, src in NOVOS.items():
        os.makedirs(os.path.dirname(os.path.join(destino, rel)), exist_ok=True); shutil.copyfile(src, os.path.join(destino, rel))
    print("gravado em", destino)
    return 0

if __name__ == "__main__": sys.exit(main())
