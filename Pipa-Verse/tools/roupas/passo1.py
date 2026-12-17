# Passo 1: arquivo novo das roupas, corpos F e M e peças de referência do catálogo (camisa social, calça social, boné)
import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import importar_pecas as ip; importlib.reload(ip)
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.wm.save_as_mainfile(filepath=r"D:/Pipa Verse/Pipa-Verse/Roupas/Roupas_Profissoes.blend")
REF = [("WardrobeGear/b7a46051fd012ecf", "camisa_social"), ("WardrobeGear/ba7383afc44bfe0d", "calca_social"), ("WardrobeGear/reciAm7qw00Yc8L5c", "bone")]
for masc, suf, loc in ((False, "F", (0, 0, 0)), (True, "M", (1.2, 0, 0))):
    ip.MUNDO.clear()
    objs = ip.importar("AvatarBase/recmdZ4c4ENEO817" if masc else "AvatarBase/recmDqoKYpEG1TQV", "Corpo_" + suf, masc)
    for i, n in REF: objs += ip.importar(i, "Ref_" + n + "_" + suf, masc)
    ip.esqueleto(objs, "Esq_" + suf, loc)
bpy.ops.wm.save_mainfile()
