import wave, numpy as np
from faster_whisper import WhisperModel
w = wave.open("audio.wav"); a = np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float32)/32768
m = WhisperModel("small", device="cpu", compute_type="int8")
segs,_ = m.transcribe(a, language="pt")
with open("fala.txt","w",encoding="utf-8") as f:
    for s in segs:
        f.write(f"[{s.start:5.1f}-{s.end:5.1f}] {s.text.strip()}\n")
