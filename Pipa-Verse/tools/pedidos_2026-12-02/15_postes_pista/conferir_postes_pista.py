# Item 15 (02/12/2026, Eduardo: "Esses postes na pista nem deveriam existir."): conferência contra regressão, pelo disco.
# REPROVA se em qualquer instância do FBX SM_Pista_PISTA_SkateReelo (guid 7734...) das cenas fonte/núcleo o filho
# SM_Postes_PISTA_SkateReelo (fileID 5170680909294860032) NÃO estiver em m_RemovedGameObjects, ou se sobrar algum componente
# ligado a ele (stripped / colisor acrescentado). Uso: python conferir_postes_pista.py
import re, sys
GUID = "773401946f7b8a74abc82e8f57eb4d0e"; POSTE = "5170680909294860032"
CENAS = [r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenas\ReeloCity.unity",
         r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Gerado\Cidade\ReeloCity.unity"]
falha = 0
for c in CENAS:
    txt = open(c, encoding="utf-8", errors="replace").read()
    blocos = re.split(r"\n(?=--- !u!)", txt)
    inst = [b for b in blocos if b.startswith("--- !u!1001 ") and f"m_SourcePrefab: {{fileID: 100100000, guid: {GUID}" in b]
    for b in inst:
        rem = b[b.find("m_RemovedGameObjects:"):b.find("m_AddedGameObjects:")]
        ok = f"fileID: {POSTE}, guid: {GUID}" in rem
        pai = re.search(r"m_TransformParent: \{fileID: (-?\d+)\}", b).group(1)
        print(("OK   " if ok else "FALHA"), c.split("\\")[-2], "instância pai", pai, "poste removido" if ok else "POSTE AINDA NA INSTÂNCIA")
        falha += 0 if ok else 1
    sobra = [b.split("\n")[0] for b in blocos if f"m_CorrespondingSourceObject: {{fileID: {POSTE}, guid: {GUID}" in b]
    add = len(re.findall(rf"targetCorrespondingSourceObject: \{{fileID: {POSTE}, guid: {GUID}", txt))
    print("     objetos stripped do poste:", len(sobra), "| componentes acrescentados no poste:", add, "| instâncias:", len(inst))
    falha += len(sobra) + add + (0 if len(inst) >= 3 else 1)
print("RESULTADO:", "APROVADO" if falha == 0 else f"REPROVADO ({falha})"); sys.exit(1 if falha else 0)
