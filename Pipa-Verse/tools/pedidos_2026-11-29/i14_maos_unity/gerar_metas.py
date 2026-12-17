# -*- coding: utf-8 -*-
"""ITEM 14 — .meta escritos por TEXTO (Unity fechado, lei 02/12):
 • genies_maos_pipa_i14.fbx.meta: ModelImporter Humanoid igual ao dos outros clipes Genies (modelo: genies_cadeira_sentar.fbx.meta,
   mesmo esqueleto e mapa), sem materiais/câmeras/luzes, com os 8 clipes i14_<take> separados pelo nome do take (takeName) e os
   quadros de cada take (a cena é de 24 q/s; cada take começa no 0): pinça 0–60, recolher 0–30, puxada 0–16, girar 0–48,
   pegar_fio 0–30, lançamento 0–36, chegada 0–36, emenda 0–120. Laço: pinça, recolher, puxada, girar.
 • .meta dos JSON novos (TextScriptImporter) para o GUID ficar fixo no commit.
Uso: python gerar_metas.py <pasta_saida>"""
import sys, os, uuid, random

MODELO = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Animacoes/Genies/genies_cadeira_sentar.fbx.meta"
TAKES = [("pinca", 60, True), ("recolher", 30, True), ("puxada", 16, True), ("girar", 48, True),
         ("pegar_fio", 30, False), ("lancamento", 36, False), ("chegada", 36, False), ("emenda", 120, False)]
CLIPE = """    - serializedVersion: 16
      name: i14_{t}
      takeName: {t}
      internalID: {iid}
      firstFrame: 0
      lastFrame: {u}
      wrapMode: 0
      orientationOffsetY: 0
      level: 0
      cycleOffset: 0
      loop: 0
      hasAdditiveReferencePose: 0
      loopTime: {lt}
      loopBlend: {lt}
      loopBlendOrientation: 1
      loopBlendPositionY: 1
      loopBlendPositionXZ: 1
      keepOriginalOrientation: 1
      keepOriginalPositionY: 1
      keepOriginalPositionXZ: 1
      heightFromFeet: 0
      mirror: 0
      bodyMask: 01000000010000000100000001000000010000000100000001000000010000000100000001000000010000000100000001000000
      curves: []
      events: []
      transformMask: []
      maskType: 3
      maskSource: {{instanceID: 0}}
      additiveReferencePoseFrame: 0
"""
TEXTO = """fileFormatVersion: 2
guid: {g}
TextScriptImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def guid(semente):
    return uuid.uuid5(uuid.NAMESPACE_URL, "pipaverse/item14/" + semente).hex


def main(saida):
    os.makedirs(saida, exist_ok=True)
    t = open(MODELO, encoding="utf-8").read()
    assert t.count("\r\n") == 0
    linhas = t.split("\n")
    assert linhas[1].startswith("guid: ")
    linhas[1] = "guid: " + guid("genies_maos_pipa_i14.fbx")
    t = "\n".join(linhas)
    i0 = t.index("    clipAnimations:\n") + len("    clipAnimations:\n"); i1 = t.index("    isReadable: 0\n")
    rnd = random.Random(14)
    clipes = "".join(CLIPE.format(t=k, u=u, lt=1 if laco else 0, iid=-rnd.randrange(10**17, 9 * 10**17)) for k, u, laco in TAKES)
    t = t[:i0] + clipes + t[i1:]
    n = t.count("genies_cadeira_sentar(Clone)"); assert n >= 2
    t = t.replace("genies_cadeira_sentar(Clone)", "genies_maos_pipa_i14(Clone)")
    for velho, novo in (("    materialImportMode: 2\n", "    materialImportMode: 0\n"), ("    importCameras: 1\n", "    importCameras: 0\n"),
                        ("    importLights: 1\n", "    importLights: 0\n")):
        assert t.count(velho) == 1, velho; t = t.replace(velho, novo)
    open(os.path.join(saida, "genies_maos_pipa_i14.fbx.meta"), "w", encoding="utf-8", newline="\n").write(t)
    for k, _, _ in TAKES:
        open(os.path.join(saida, f"pose_i14_{k}.json.meta"), "w", encoding="utf-8", newline="\n").write(TEXTO.format(g=guid("pose_i14_" + k)))
    open(os.path.join(saida, "i14_carretel.json.meta"), "w", encoding="utf-8", newline="\n").write(TEXTO.format(g=guid("i14_carretel")))
    print("metas em", saida)


if __name__ == "__main__":
    main(sys.argv[1])
