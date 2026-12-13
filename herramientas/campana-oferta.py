# Campanita de notificación de dos notas (sol y do), generada por código: 16 bits, 44,1 kHz, mono.
# Uso: python herramientas/campana-oferta.py Assets/FundoChile/Resources/Sonidos/oferta.wav
import wave, struct, math, sys
rate = 44100
dur = 1.0
n = int(rate * dur)
buf = [0.0] * n
def note(freq, start, decay):
    s0 = int(start * rate)
    for i in range(s0, n):
        t = (i - s0) / rate
        env = min(1.0, t / 0.006) * math.exp(-t * decay)
        # campana suave: fundamental, un poco de octava y un parcial inarmónico que se apaga rápido
        v = math.sin(2 * math.pi * freq * t) + 0.28 * math.sin(2 * math.pi * freq * 2 * t) * math.exp(-t * 4) \
            + 0.12 * math.sin(2 * math.pi * freq * 2.76 * t) * math.exp(-t * 9)
        buf[i] += v * env
note(783.99, 0.0, 6.5)   # sol
note(1046.50, 0.14, 5.0) # do
peak = max(abs(x) for x in buf)
fade = int(0.05 * rate)
for i in range(fade): buf[n - 1 - i] *= i / fade
with wave.open(sys.argv[1], 'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(rate)
    w.writeframes(b''.join(struct.pack('<h', int(x / peak * 0.7 * 32767)) for x in buf))
