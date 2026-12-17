"""Mede duração, RMS (dBFS), pico e o salto na emenda do laço (último x primeiro amostra) de arquivos WAV/OGG.
Uso: python medir_wav.py arq1 arq2 ..."""
import sys, wave, numpy as np, subprocess, os
def ler(p):
    if p.lower().endswith('.wav'):
        try:
            w = wave.open(p); n=w.getnframes(); sw=w.getsampwidth(); ch=w.getnchannels(); sr=w.getframerate()
            raw=w.readframes(n)
            if sw==2: a=np.frombuffer(raw,np.int16).astype(np.float32)/32768
            elif sw==3:
                b=np.frombuffer(raw,np.uint8).reshape(-1,3); a=(b[:,0].astype(np.int32)|(b[:,1].astype(np.int32)<<8)|(b[:,2].astype(np.int32)<<16)); a=np.where(a>=1<<23,a-(1<<24),a).astype(np.float32)/(1<<23)
            elif sw==4: a=np.frombuffer(raw,np.int32).astype(np.float32)/2**31
            else: raise Exception('sw')
            return a.reshape(-1,ch).mean(1), sr
        except Exception: pass
    import imageio_ffmpeg
    ff=imageio_ffmpeg.get_ffmpeg_exe()
    out=subprocess.run([ff,'-v','quiet','-i',p,'-f','f32le','-ac','1','-ar','44100','-'],capture_output=True).stdout
    return np.frombuffer(out,np.float32), 44100
if __name__=="__main__":
  for p in sys.argv[1:]:
      a,sr=ler(p)
      rms=20*np.log10(np.sqrt(np.mean(a**2))+1e-9); pk=20*np.log10(np.abs(a).max()+1e-9)
      salto=abs(float(a[-1]-a[0])); passo=float(np.median(np.abs(np.diff(a))))
      print(f"{os.path.basename(p)[:60]:60s} {len(a)/sr:6.2f}s RMS {rms:6.1f} dBFS pico {pk:6.1f} emenda {salto:.4f} (passo típico {passo:.4f})")
