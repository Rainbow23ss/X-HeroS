"""Loudness, clipping, length and loop join of every music track."""
import glob, os, wave, numpy as np
for f in sorted(glob.glob('Assets/Resources/Audio/Music/*.wav')):
    w = wave.open(f); r = w.getframerate(); c = w.getnchannels()
    a = np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, c) / 32768
    s = a[:len(a) // r * r].reshape(-1, r, c); rms = np.sqrt((s ** 2).mean((1, 2)))
    print(f"{os.path.basename(f):14} {len(a)/r:5.1f}s peak {abs(a).max():.3f} clipped {(abs(a) >= .9999).sum()} rms {np.sqrt((a**2).mean()):.3f} quietest second {rms.min():.3f} join {abs(a[0]-a[-1]).max():.4f} step {abs(np.diff(a, axis=0)).max():.3f}")
