"""A longer, rounder moo out of a CC0 recording of a real moo box (BigSoundBank 0924, Joseph Sardin):
python moo_sound.py 0924.flac out.wav [tremble, 0 to 1]
The toy's cry lasts 1 s and is nasal. Its cycles are repeated to make it last 1.73 s with the pitch rising then falling,
after a short trembling start ("meu-eu-eu-euuuh"),
and an equaliser takes the nose out of it."""
import subprocess, sys, wave
import numpy as np
from scipy import signal
H, LENGTH, MORE = 22050, 1.735, .3  # MORE: what the trembling start adds
TREMBLE = float(sys.argv[3]) if len(sys.argv) > 3 else .5
RATE, UNTIL = 8.5, .72  # shakes a second, and when they are over
raw = subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-i', sys.argv[1], '-ac', '1', '-ar', str(H), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
x = np.frombuffer(raw, '<f4').astype(float)[int(2.63 * H):int(3.68 * H)]
x = signal.sosfiltfilt(signal.butter(2, 60, 'high', fs=H, output='sos'), x)

# One mark per cycle of the reed: each is placed where the next cycle looks most like the previous one.
P = H / 157
marks = [int(.05 * H)]
while marks[-1] + 2.6 * P < len(x):
    a = marks[-1]; ref = x[a - int(P / 2):a + int(P / 2)]
    lags = range(int(P * .88), int(P * 1.12))
    score = [np.dot(ref, x[a + l - int(P / 2):a + l - int(P / 2) + len(ref)]) / (np.linalg.norm(x[a + l - int(P / 2):a + l - int(P / 2) + len(ref)]) + 1e-9) for l in lags]
    marks.append(a + lags[int(np.argmax(score))])
marks = np.array(marks)

def shake(t):
    """-1 to 1, dying out; it starts on a crest and slows down a little."""
    return np.cos(2 * np.pi * (RATE * t - 1.2 * t * t)) * np.clip((UNTIL - t) / .35, 0, 1)

# The moo as it was, without the start that is added.
def was(t): return np.clip((t - MORE) / LENGTH, 0, 1)

n = int((LENGTH + MORE) * H); y = np.zeros(n + 2 * int(P) + 800); t = marks[0]; rng = np.random.default_rng(3)
start, end = marks[1], marks[-2]
while t < n - P:
    u = t / n
    # Go through the recording at an uneven pace, so the attack and the end keep their natural speed.
    place = np.interp(u, [0, .06, .93, 1], [marks[0], marks[0] + .06 * n, end - .06 * n, end]) + rng.normal(0, 1.2 * P)
    m = marks[np.clip(np.abs(marks - place).argmin(), 1, len(marks) - 2)]
    h = int(P); g = x[m - h:m + h] * np.hanning(2 * h)
    y[t - h:t + h][:] += g[-(min(t + h, len(y)) - t + h):] if t >= h else 0
    pitch = np.interp(was(t / H), [0, .15, .55, .85, 1], [148, 152, 163, 158, 146]) * (1 + .05 * TREMBLE * shake(t / H))
    t += int(round(H / pitch))
y = y[:n]

def tone(y, points):
    f = np.fft.rfftfreq(4096, 1 / H); g = np.interp(np.log2(np.maximum(f, 30)), np.log2([p[0] for p in points]), [p[1] for p in points])
    k = np.fft.fftshift(np.fft.irfft(10 ** (g / 20))) * np.hanning(4096)
    return signal.fftconvolve(y, k, 'same')

# Mouth nearly closed at first ("m"), then open ("euh").
shut = tone(y, [(30, -8), (150, -2), (350, 4), (600, 13), (900, 8), (1300, 6), (1700, -4), (2200, -7), (2900, -22), (4000, -14), (8000, -16)])
wide = tone(y, [(30, -4), (150, 6), (350, 7), (650, 12), (950, 8), (1300, 5), (1700, 1), (2200, 0), (2900, -13), (4000, -8), (8000, -12)])
at = np.arange(n) / H; u = was(at)
m = np.interp(u, [0, .22, .45, 1], [0, .1, 1, 1])
y = shut * (1 - m) + wide * m
y *= np.interp(u, [0, .1, .4, .92, 1], [.92, .85, 1, .95, .45]) * (1 - .75 * TREMBLE * (np.clip((UNTIL - at) / .35, 0, 1) - shake(at)) / 2)
y[:110] *= np.linspace(0, 1, 110); y[-900:] *= np.linspace(1, 0, 900)
y *= .92 / abs(y).max()
with wave.open(sys.argv[2], 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(H); w.writeframes((y * 32767).astype('<i2').tobytes())
