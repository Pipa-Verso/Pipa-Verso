# -*- coding: utf-8 -*-
"""Leitor mínimo de .blend (só leitura do arquivo no disco; o Blender NÃO é aberto): blocos, SDNA e campos de structs.
Usado para ler onde o carretel t06_Carretel_Novo está preso (pai, osso, matrizes) no arquivo aprovado do item 14."""
import struct


class Blend:
    def __init__(self, caminho):
        b = open(caminho, 'rb').read(); self.b = b
        assert b[:7] == b'BLENDER'
        if b[7:9] == b'17':   # formato novo (Blender 5): "BLENDER17-01v0502"
            self.ptr = 8; self.end = '<'; o = 17; self.large = True
        else:
            self.ptr = 8 if b[7:8] == b'-' else 4; self.end = '<' if b[8:9] == b'v' else '>'; o = 12; self.large = False
        self.blocos = []
        while o < len(b):
            if self.large:
                code, sdna, old, ln, nr = struct.unpack_from(self.end + '4siQqq', b, o); o += 32
            else:
                code, ln, old, sdna, nr = struct.unpack_from(self.end + '4siQii', b, o); o += 24
            self.blocos.append((code.rstrip(b'\0'), sdna, old, ln, nr, o))
            if code == b'ENDB': break
            o += ln
        self.por_ptr = {blk[2]: blk for blk in self.blocos}
        dna = [blk for blk in self.blocos if blk[0] == b'DNA1'][0]
        self._ler_dna(dna[5], dna[3])

    def _ler_dna(self, o, ln):
        b = self.b; e = self.end; o0 = o
        assert b[o:o + 4] == b'SDNA'; o += 4

        def al(o): return o0 + ((o - o0 + 3) & ~3)
        assert b[o:o + 4] == b'NAME'; o += 4
        n = struct.unpack_from(e + 'i', b, o)[0]; o += 4
        self.nomes = []
        for _ in range(n):
            f = b.index(b'\0', o); self.nomes.append(b[o:f].decode()); o = f + 1
        o = al(o); assert b[o:o + 4] == b'TYPE', b[o:o + 4]; o += 4
        n = struct.unpack_from(e + 'i', b, o)[0]; o += 4
        self.tipos = []
        for _ in range(n):
            f = b.index(b'\0', o); self.tipos.append(b[o:f].decode()); o = f + 1
        o = al(o); assert b[o:o + 4] == b'TLEN'; o += 4
        self.tlen = list(struct.unpack_from(e + '%dh' % n, b, o)); o += 2 * n
        o = al(o); assert b[o:o + 4] == b'STRC'; o += 4
        ns = struct.unpack_from(e + 'i', b, o)[0]; o += 4
        self.structs = []
        for _ in range(ns):
            t, nf = struct.unpack_from(e + 'hh', b, o); o += 4
            campos = []
            for _ in range(nf):
                ft, fn = struct.unpack_from(e + 'hh', b, o); o += 4
                campos.append((self.tipos[ft], self.nomes[fn]))
            self.structs.append((self.tipos[t], campos))
        self.idx_struct = {nm: i for i, (nm, _) in enumerate(self.structs)}

    def tamanho_campo(self, tipo, nome):
        if nome.startswith('*') or nome.startswith('(*'): base = self.ptr
        else: base = self.tlen[self.tipos.index(tipo)]
        mult = 1
        for parte in nome.split('[')[1:]: mult *= int(parte.split(']')[0])
        return base * mult

    def layout(self, nome_struct):
        campos = self.structs[self.idx_struct[nome_struct]][1]; o = 0; lay = {}
        for t, n in campos:
            tam = self.tamanho_campo(t, n)
            chave = n.split('[')[0].lstrip('*').replace('(*', '').replace(')()', '')
            lay[chave] = (o, t, n, tam); o += tam
        return lay

    def campo(self, base, nome_struct, campo):
        lay = self.layout(nome_struct); o, t, n, tam = lay[campo]
        return self.b[base + o: base + o + tam], t, n

    def f(self, base, nome_struct, campo, fmt):
        raw, t, n = self.campo(base, nome_struct, campo)
        return struct.unpack_from(self.end + fmt, raw, 0)

    def ptr_de(self, base, nome_struct, campo):
        return self.f(base, nome_struct, campo, 'Q')[0]

    def blocos_tipo(self, nome_struct):
        i = self.idx_struct[nome_struct]
        return [blk for blk in self.blocos if blk[1] == i]

    def nome_id(self, base, nome_struct):
        lay = self.layout(nome_struct); o = lay['id'][0]
        raw, _, _ = self.campo(base + o, 'ID', 'name')
        return raw.split(b'\0')[0].decode('utf-8', 'replace')
