import sys,os,numpy as np
from faster_whisper import WhisperModel
m=WhisperModel("medium",device="cpu",compute_type="int8")
for f in sys.argv[1:]:
    a=np.fromfile(f,dtype=np.int16).astype(np.float32)/32768.0
    segs,_=m.transcribe(a,language="pt",vad_filter=True)
    print("=== "+f); [print(f"[{s.start:6.1f}-{s.end:6.1f}] {s.text.strip()}") for s in segs]; sys.stdout.flush()
