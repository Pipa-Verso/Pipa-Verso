from faster_whisper import WhisperModel
m = WhisperModel("small", device="cpu", compute_type="int8")
segs, _ = m.transcribe(r"C:\Users\Usuário\Desktop\Visão primeira pessoa.mp4", language="pt")
with open("transcricao.txt", "w", encoding="utf-8") as f:
    for s in segs:
        f.write(f"[{s.start:5.1f}-{s.end:5.1f}] {s.text.strip()}\n")
