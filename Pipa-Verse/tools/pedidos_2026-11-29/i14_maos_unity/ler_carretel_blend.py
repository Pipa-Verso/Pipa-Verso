# -*- coding: utf-8 -*-
"""Lê do .blend aprovado (só o arquivo; Blender fechado) a animação do objeto t06_Carretel_Novo: ação, faixas NLA e F-Curves."""
import sys, os, json, struct
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import blend_leitor as B

bl = B.Blend(r"D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/APROVAR_maos_pipa_item14_2026-12-01.blend")
CB = ['ActionChannelBag']
print("structs channel:", CB)
nomes = {blk[2]: bl.nome_id(blk[5], 'Object') for blk in bl.blocos_tipo('Object')}
acoes = {blk[2]: bl.nome_id(blk[5], 'bAction') for blk in bl.blocos_tipo('bAction')}
print("ações:", list(acoes.values())[:40])


def bloco(ptr): return bl.por_ptr.get(ptr)


def str_ptr(ptr):
    blk = bloco(ptr)
    if blk is None: return None
    o = blk[5]; return bl.b[o:bl.b.index(b'\0', o)].decode()


def ptrs(ptr, n):
    blk = bloco(ptr); o = blk[5]
    return list(struct.unpack_from('<%dQ' % n, bl.b, o))


def anim(nome_obj):
    for blk in bl.blocos_tipo('Object'):
        if nomes[blk[2]] == nome_obj:
            adt = bl.ptr_de(blk[5], 'Object', 'adt'); return bloco(adt)


def fcurves_da_acao(act_ptr, slot):
    blk = bloco(act_ptr); base = blk[5]
    nsk = bl.f(base, 'bAction', 'strip_keyframe_data_array_num', 'i')[0]
    arr = bl.ptr_de(base, 'bAction', 'strip_keyframe_data_array')
    res = []
    for kd in ptrs(arr, nsk):
        kb = bloco(kd)[5]
        ncb = bl.f(kb, 'ActionStripKeyframeData', 'channelbag_array_num', 'i')[0]
        for cbp in ptrs(bl.ptr_de(kb, 'ActionStripKeyframeData', 'channelbag_array'), ncb):
            cbb = bloco(cbp)[5]; st = CB[0]
            lay = bl.layout(st)
            sh = bl.f(cbb, st, 'slot_handle', 'i')[0]
            if slot is not None and sh != slot: continue
            nfc = bl.f(cbb, st, 'fcurve_array_num', 'i')[0]
            for fcp in ptrs(bl.ptr_de(cbb, st, 'fcurve_array'), nfc):
                fb = bloco(fcp)[5]
                path = str_ptr(bl.ptr_de(fb, 'FCurve', 'rna_path')); idx = bl.f(fb, 'FCurve', 'array_index', 'i')[0]
                nv = bl.f(fb, 'FCurve', 'totvert', 'i')[0]; bz = bloco(bl.ptr_de(fb, 'FCurve', 'bezt'))
                tam = bl.tlen[bl.tipos.index('BezTriple')]
                keys = []
                for k in range(nv):
                    o = bz[5] + k * tam
                    v = struct.unpack_from('<9f', bl.b, o)
                    ipo = bl.b[o + bl.layout('BezTriple')['ipo'][0]]
                    keys.append((v[3], v[4], v[0], v[1], v[6], v[7], ipo))
                res.append((path, idx, keys))
    return res


if __name__ == "__main__":
    print(bl.layout(CB[0]).keys())
    for nm in ("OBt06_Carretel_Novo", "OBGenies"):
        a = anim(nm)
        base = a[5]
        act = bl.ptr_de(base, 'AnimData', 'action'); slot = bl.f(base, 'AnimData', 'slot_handle', 'i')[0]
        print(nm, "ação", acoes.get(act), "slot", slot)
        # faixas NLA
        first, last = bl.f(base, 'AnimData', 'nla_tracks', 'QQ')
        t = first
        while t:
            tb = bloco(t)[5]; nmt = bl.campo(tb, 'NlaTrack', 'name')[0].split(b'\0')[0]
            s, _ = bl.f(tb, 'NlaTrack', 'strips', 'QQ')
            while s:
                sb = bloco(s)[5]
                print("  faixa", nmt, "strip", bl.campo(sb, 'NlaStrip', 'name')[0].split(b'\0')[0], "ação", acoes.get(bl.ptr_de(sb, 'NlaStrip', 'act')),
                      "slot", bl.f(sb, 'NlaStrip', 'action_slot_handle', 'i')[0],
                      "start/end", bl.f(sb, 'NlaStrip', 'start', 'f')[0], bl.f(sb, 'NlaStrip', 'end', 'f')[0],
                      "act", bl.f(sb, 'NlaStrip', 'actstart', 'f')[0], bl.f(sb, 'NlaStrip', 'actend', 'f')[0])
                s = bl.ptr_de(sb, 'NlaStrip', 'next')
            t = bl.ptr_de(tb, 'NlaTrack', 'next')
        if nm == "OBt06_Carretel_Novo" and act:
            fcs = fcurves_da_acao(act, slot)
            out = []
            for path, idx, keys in fcs:
                print("   fc", path, idx, len(keys), "q", keys[0][0], "…", keys[-1][0], "ipo", set(k[6] for k in keys))
                out.append(dict(path=path, idx=idx, keys=keys))
            json.dump(out, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "carretel_fcurves.json"), "w"))
