"""Gera os NPCs do Pipa Verse com Hunyuan3D-2mv (forma) + Hunyuan3D-Paint (textura).

Uso (no venv do C:\\Hunyuan3D-2):
    python gerar_npcs.py shape   [NPC ...]   # etapa 1: malha a partir das vistas
    python gerar_npcs.py texture [NPC ...]   # etapa 2: textura a partir da Frente
Sem nomes = todos os NPCs da pasta Npcs/. Saida em Novos NPCs/_trabalho/<NPC>/.
As etapas sao separadas para caber na VRAM de 8 GB.
"""
import os
import sys
import gc

sys.path.insert(0, r'C:\Hunyuan3D-2')
os.chdir(r'C:\Hunyuan3D-2')

import torch
import trimesh
from PIL import Image

RAIZ = r'D:\Pipa Verse\Pipa-Verse'
NPCS = os.path.join(RAIZ, 'Npcs')
TRAB = os.path.join(RAIZ, 'Novos NPCs', '_trabalho')

# Frente/Costas estao em T-pose; as laterais tem braco abaixado, entao
# so entram para quadrupedes (onde as quatro vistas concordam).
QUADRUPEDES = {'Cachorro'}
VISTAS = {'front': ['Frente'], 'back': ['Costas', 'Verso'], 'left': ['Esquerda'], 'right': ['Direita']}


def achar_vista(npc, nomes):
    for n in nomes:
        for ext in ('jpg', 'png', 'jpeg'):
            p = os.path.join(NPCS, npc, f'{n}.{ext}')
            if os.path.exists(p):
                return p
    return None


def preparar(npc, rembg):
    """Remove o fundo de cada vista e grava em _trabalho/<npc>/vistas."""
    out = os.path.join(TRAB, npc, 'vistas')
    os.makedirs(out, exist_ok=True)
    usar = VISTAS if npc in QUADRUPEDES else {k: VISTAS[k] for k in ('front', 'back')}
    imgs = {}
    for chave, nomes in usar.items():
        dst = os.path.join(out, f'{chave}.png')
        if not os.path.exists(dst):
            src = achar_vista(npc, nomes)
            if src is None:
                continue
            rembg(Image.open(src).convert('RGB')).save(dst)
        imgs[chave] = Image.open(dst).convert('RGBA')
    return imgs


def etapa_shape(npcs):
    from hy3dgen.rembg import BackgroundRemover
    from hy3dgen.shapegen import Hunyuan3DDiTFlowMatchingPipeline, FloaterRemover, DegenerateFaceRemover, FaceReducer

    rembg = BackgroundRemover()
    pipe = Hunyuan3DDiTFlowMatchingPipeline.from_pretrained(
        'tencent/Hunyuan3D-2mv', subfolder='hunyuan3d-dit-v2-mv', use_safetensors=True, device='cuda')
    pipe.enable_flashvdm()
    # 8 GB de VRAM com Unity aberto: condicionador (DINOv2, 2.3 GB) e VAE so
    # ficam na GPU durante o proprio uso.
    pipe.conditioner.to('cpu')
    pipe.vae.to('cpu')
    torch.cuda.empty_cache()
    enc, exp = pipe.encode_cond, pipe._export

    def encode_cond(*a, **k):
        pipe.conditioner.to('cuda')
        try:
            return enc(*a, **k)
        finally:
            pipe.conditioner.to('cpu')
            torch.cuda.empty_cache()

    def export(*a, **k):
        pipe.model.to('cpu')
        torch.cuda.empty_cache()
        pipe.vae.to('cuda')
        try:
            return exp(*a, **k)
        finally:
            pipe.vae.to('cpu')
            pipe.model.to('cuda')
            torch.cuda.empty_cache()

    pipe.encode_cond, pipe._export = encode_cond, export
    for npc in npcs:
        dst = os.path.join(TRAB, npc, 'shape.glb')
        if os.path.exists(dst):
            print(f'[shape] {npc}: ja existe, pulando')
            continue
        imgs = preparar(npc, rembg)
        print(f'[shape] {npc}: vistas {list(imgs)}')
        mesh = pipe(image=imgs, num_inference_steps=50, octree_resolution=380, num_chunks=20000,
                    generator=torch.manual_seed(12345), output_type='trimesh')[0]
        mesh = FloaterRemover()(mesh)
        mesh = DegenerateFaceRemover()(mesh)
        mesh = FaceReducer()(mesh, max_facenum=40000)
        mesh.export(dst)
        print(f'[shape] {npc}: {len(mesh.faces)} faces -> {dst}')
        torch.cuda.empty_cache()


def etapa_texture(npcs):
    from hy3dgen.texgen import Hunyuan3DPaintPipeline

    pipe = Hunyuan3DPaintPipeline.from_pretrained('tencent/Hunyuan3D-2')
    pipe.enable_model_cpu_offload()
    for npc in npcs:
        src = os.path.join(TRAB, npc, 'shape.glb')
        dst = os.path.join(TRAB, npc, 'textured.glb')
        if not os.path.exists(src):
            print(f'[tex] {npc}: sem shape.glb, pulando')
            continue
        if os.path.exists(dst):
            print(f'[tex] {npc}: ja existe, pulando')
            continue
        mesh = trimesh.load(src, force='mesh')
        front = Image.open(os.path.join(TRAB, npc, 'vistas', 'front.png')).convert('RGBA')
        mesh = pipe(mesh, image=front)
        mesh.export(dst)
        print(f'[tex] {npc}: -> {dst}')
        gc.collect()
        torch.cuda.empty_cache()


if __name__ == '__main__':
    etapa = sys.argv[1]
    npcs = sys.argv[2:] or sorted(d for d in os.listdir(NPCS) if os.path.isdir(os.path.join(NPCS, d)))
    {'shape': etapa_shape, 'texture': etapa_texture}[etapa](npcs)
