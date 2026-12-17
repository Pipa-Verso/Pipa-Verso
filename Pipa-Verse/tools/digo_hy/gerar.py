"""Digo do zero (21/10/2026): forma pelo Hunyuan3D-2mv a partir das fotos do Eduardo (nada do Meshy).
Uso no venv do C:\Hunyuan3D-2:  python gerar.py shape | texture
corpo  = Frente + Costas (T-pose; as laterais têm braço abaixado e não concordam)
cabeca = close do rosto (só frente), em resolução alta para o rosto ter detalhe.
"""
import os, sys, gc
sys.path.insert(0, r'C:\Hunyuan3D-2'); os.chdir(r'C:\Hunyuan3D-2')
import torch, trimesh
from PIL import Image
RAIZ = r'D:\Pipa Verse\Pipa-Verse'
OUT = os.path.join(RAIZ, 'tools', 'digo_hy', 'saida')
FOT = os.path.join(RAIZ, 'Npcs', 'DIgo 2')
JOBS = {
    'corpo': {'front': os.path.join(FOT, 'Frente.jpg'), 'back': os.path.join(FOT, 'Costas.jpg')},
    'cabeca4': {k: os.path.join(OUT, 'cabeca4', k + '.png') for k in ('front', 'back', 'left', 'right')},
    'cabeca2v': {k: os.path.join(OUT, 'cabeca2v', k + '.png') for k in ('front', 'back')},
    'cabeca': {'front': r'C:\Users\Usuário\Pictures\Screenshots\Captura de tela 2026-10-20 231310.png'},
}


def vistas(nome, rembg):
    d = os.path.join(OUT, nome); os.makedirs(d, exist_ok=True); r = {}
    for k, src in JOBS[nome].items():
        dst = os.path.join(d, k + '.png')
        if not os.path.exists(dst): rembg(Image.open(src).convert('RGB')).save(dst)
        r[k] = Image.open(dst).convert('RGBA')
    return r


def shape():
    from hy3dgen.rembg import BackgroundRemover
    from hy3dgen.shapegen import Hunyuan3DDiTFlowMatchingPipeline, FloaterRemover, DegenerateFaceRemover
    rembg = BackgroundRemover()
    pipe = Hunyuan3DDiTFlowMatchingPipeline.from_pretrained('tencent/Hunyuan3D-2mv', subfolder='hunyuan3d-dit-v2-mv', use_safetensors=True, device='cuda')
    pipe.enable_flashvdm()
    pipe.conditioner.to('cpu'); pipe.vae.to('cpu'); torch.cuda.empty_cache()
    enc, exp = pipe.encode_cond, pipe._export
    def encode_cond(*a, **k):
        pipe.conditioner.to('cuda')
        try: return enc(*a, **k)
        finally: pipe.conditioner.to('cpu'); torch.cuda.empty_cache()
    def export(*a, **k):
        pipe.model.to('cpu'); torch.cuda.empty_cache(); pipe.vae.to('cuda')
        try: return exp(*a, **k)
        finally: pipe.vae.to('cpu'); pipe.model.to('cuda'); torch.cuda.empty_cache()
    pipe.encode_cond, pipe._export = encode_cond, export
    for nome in sys.argv[2:] or list(JOBS):
        imgs = vistas(nome, rembg)
        for seed in ((12345, 777, 2024) if nome in ('cabeca4', 'cabeca2v') else (12345, 777)):
            dst = os.path.join(OUT, nome, f'shape_{seed}.glb')
            if os.path.exists(dst): continue
            m = pipe(image=imgs, num_inference_steps=50, octree_resolution=512, num_chunks=20000, guidance_scale=5.0,
                     generator=torch.manual_seed(seed), output_type='trimesh')[0]
            m = FloaterRemover()(m); m = DegenerateFaceRemover()(m)
            m.export(dst); print(f'[shape] {nome} seed {seed}: {len(m.vertices)} v / {len(m.faces)} f -> {dst}', flush=True)
            torch.cuda.empty_cache()


def texture():
    from hy3dgen.texgen import Hunyuan3DPaintPipeline
    from hy3dgen.shapegen import FaceReducer
    pipe = Hunyuan3DPaintPipeline.from_pretrained('tencent/Hunyuan3D-2'); pipe.enable_model_cpu_offload()
    for nome in sys.argv[2:] or list(JOBS):
        for f in sorted(os.listdir(os.path.join(OUT, nome))):
            if not f.startswith('shape_12345'): continue
            dst = os.path.join(OUT, nome, f.replace('shape_', 'tex_'))
            if os.path.exists(dst): continue
            m = trimesh.load(os.path.join(OUT, nome, f), force='mesh')
            m = FaceReducer()(m, max_facenum=150000)
            front = Image.open(os.path.join(OUT, nome, 'front.png')).convert('RGBA')
            m = pipe(m, image=front); m.export(dst); print(f'[tex] {nome} -> {dst}', flush=True)
            gc.collect(); torch.cuda.empty_cache()


{'shape': shape, 'texture': texture}[sys.argv[1]]()
