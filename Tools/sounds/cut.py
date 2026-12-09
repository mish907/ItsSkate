"""Step 3 of the sound pipeline (see README.md): cut the Freesound recordings (Tools/sounds/wav) into the game's clips (Assets/Game/Resources/Sounds).

Loops: sections are levelled (slow loudness swings removed, texture kept), spliced with short equal-power crossfades
and closed into a seamless loop. One-shots: trimmed, faded and peak-normalised. Everything ends up mono, 44.1 kHz, 16-bit.
"""
import os, struct
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
WAV = os.path.join(HERE, 'wav')
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Game', 'Resources', 'Sounds')
RATE = 44100


def load(name):
    with open(os.path.join(WAV, name), 'rb') as f:
        b = f.read()
    ch = struct.unpack_from('<H', b, 22)[0]
    rate = struct.unpack_from('<I', b, 24)[0]
    i = b.index(b'data') + 8
    d = np.frombuffer(b[i:], dtype='<f4')
    d = d.reshape(-1, ch).mean(axis=1)
    return d, rate


def src(i):
    return next(f for f in os.listdir(WAV) if f.startswith(str(i) + '_'))


def resample(x, r):
    if r == RATE:
        return x
    m = int(round(len(x) * RATE / r))
    X = np.fft.rfft(x)
    Y = np.zeros(m // 2 + 1, dtype=complex)
    k = min(len(X), len(Y))
    Y[:k] = X[:k]
    return np.fft.irfft(Y, m) * (m / len(x))


def highpass(x, f0=45.0):
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    X *= 1 / np.sqrt(1 + (f0 / np.maximum(f, 1e-3)) ** 4)   # gentle 2nd-order-like slope
    return np.fft.irfft(X, len(x))


def piece(i, a, b, pad=0.05):
    d, r = load(src(i))
    s0, s1 = max(0, int((a - pad) * r)), min(len(d), int((b + pad) * r))
    x = highpass(resample(d[s0:s1].astype(np.float64), r))
    p = int(pad * RATE) if a - pad >= 0 else int(a * RATE)
    return x[p:p + int((b - a) * RATE)]


def smooth_env(x, sec):
    n = max(1, int(sec * RATE))
    e = np.sqrt(np.convolve(x ** 2, np.ones(n) / n, 'same') + 1e-12)
    return e


def level(x, sec=0.3):
    """Remove slow loudness swings so a loop does not pulse; keeps the fast texture."""
    e = smooth_env(x, sec)
    g = np.clip(np.median(e) / e, 0.35, 2.5)
    return x * g


def eqp(n):
    t = np.linspace(0, 1, n, endpoint=False)
    return np.sqrt(t), np.sqrt(1 - t)


def splice(parts, xf=0.06):
    n = int(xf * RATE)
    out = parts[0]
    for p in parts[1:]:
        fin, fout = eqp(n)
        out = np.concatenate([out[:-n], out[-n:] * fout + p[:n] * fin, p[n:]])
    return out


def close_loop(x, xf=0.15):
    n = int(xf * RATE)
    fin, fout = eqp(n)
    body = x[:-n].copy()
    body[:n] = x[:n] * fin + x[-n:] * fout   # the end flows into the start
    return body


def rms_norm(x, dbfs):
    return x * (10 ** (dbfs / 20) / np.sqrt((x ** 2).mean()))


def peak_norm(x, dbfs):
    return x * (10 ** (dbfs / 20) / np.abs(x).max())


def soft_limit(x, ceil=0.97):
    return np.where(np.abs(x) < 0.8 * ceil, x, np.sign(x) * (0.8 * ceil + 0.2 * ceil * np.tanh((np.abs(x) - 0.8 * ceil) / (0.2 * ceil))))


def fades(x, fin=0.003, fout=0.08):
    x = x.copy()
    a, b = int(fin * RATE), int(fout * RATE)
    x[:a] *= np.linspace(0, 1, a)
    x[-b:] *= np.linspace(1, 0, b) ** 2
    return x


def write(name, x):
    x = soft_limit(x)
    pcm = (np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()
    with open(os.path.join(OUT, name + '.wav'), 'wb') as f:
        f.write(b'RIFF' + struct.pack('<I', 36 + len(pcm)) + b'WAVEfmt ' + struct.pack('<IHHIIHH', 16, 1, 1, RATE, RATE * 2, 2, 16))
        f.write(b'data' + struct.pack('<I', len(pcm)) + pcm)
    print('%-18s %5.2fs  rms %6.1f dB  peak %5.1f dB' % (name, len(x) / RATE, 20 * np.log10(np.sqrt((x ** 2).mean())), 20 * np.log10(np.abs(x).max())))


def loop(name, sections, dbfs=-20.0, lev=0.3):
    parts = [level(piece(i, a, b), lev) for i, a, b in sections]
    write(name, rms_norm(close_loop(splice(parts)), dbfs))


def ambience(name, sections, dbfs=-22.0):
    """A long background loop: each section brought to the same overall level (its swells, waves and passing cars
    kept), joined with long crossfades, the end flowing into the start."""
    parts = [rms_norm(piece(i, a, b), -20.0) for i, a, b in sections]
    write(name, rms_norm(close_loop(splice(parts, xf=1.5), xf=2.0), dbfs))


def gate(x, hold=0.06, tau=0.07):
    """Keep the hit, then let the rest die away fast: for a hit recorded over other noise (wheels on a road)."""
    t = np.arange(len(x)) / RATE
    return x * np.where(t < hold, 1.0, np.exp(-(t - hold) / tau))


def shot(name, i, a, b, fout=0.08, dbfs=-1.0, gated=False):
    x = piece(i, a, b, pad=0.01)
    if gated:
        x = gate(x)
    write(name, peak_norm(fades(x, fout=fout), dbfs))


if __name__ == '__main__':
    import sys
    os.makedirs(OUT, exist_ok=True)
    # ---- ambience (the steadiest stretches, measured: no horns or shouts standing out) ----
    ambience('amb_street', [(110310, 109.0, 124.0), (110310, 266.0, 281.0), (110310, 2.0, 17.0), (110310, 30.0, 45.0)])
    ambience('amb_plaza', [(716384, 69.0, 84.0), (716384, 1027.0, 1042.0), (716384, 631.0, 646.0), (716384, 200.0, 215.0)])
    ambience('amb_beach', [(410432, 245.0, 265.0), (410432, 55.0, 75.0), (410432, 17.0, 37.0)])
    if sys.argv[1:] == ['amb']:   # python cut.py amb: only the ambience
        sys.exit()
    # ---- loops ----
    loop('roll_slow', [(478162, 1.0, 4.0), (478162, 18.6, 21.6)])            # smooth skatepark concrete, cruising
    loop('roll_fast', [(478165, 68.0, 71.0), (478165, 40.2, 43.2)])          # city street, fast
    loop('grind_metal', [(655371, 4.45, 5.85), (655371, 0.80, 1.40), (655371, 10.75, 11.55)], lev=0.15)
    loop('grind_concrete', [(478166, 0.55, 1.42), (478166, 3.0, 4.5), (478166, 5.40, 6.50)], lev=0.2)
    loop('slide', [(478164, 1.55, 2.40), (478164, 7.00, 7.62)], lev=0.15)     # board on a ledge
    loop('powerslide', [(581378, 2.4, 4.5), (581378, 6.0, 7.5)], lev=0.2)
    # ---- one-shots ----
    for k, i in enumerate([568404, 568405, 568406]):
        shot('pop_%d' % (k + 1), i, 0.0, 0.30, fout=0.12)
    shot('pop_4', 105076, 0.265, 0.60, fout=0.15)
    shot('pop_5', 105075, 0.40, 0.72, fout=0.15)
    for k, i in enumerate(range(568428, 568435)):
        shot('land_%d' % (k + 1), i, 0.0, 0.8, fout=0.3)
    for k, t in enumerate([0.37, 0.92, 2.14, 2.80, 4.53, 5.58, 6.24]):
        shot('clank_%d' % (k + 1), 243766, t - 0.012, t + 0.45, fout=0.2)
    shot('bail_1', 669937, 0.40, 2.70, fout=0.6)
    # the push: a sneaker scraping concrete (onset to where it has died 30 dB, plus a short tail) and a real push
    # stroke from a skateboard on a road
    for k, (a, b) in enumerate([(0.500, 0.575), (1.825, 1.925), (2.540, 2.635), (3.190, 3.300), (4.540, 4.860),
                                (5.230, 5.410), (5.930, 6.095)]):
        shot('push_%d' % (k + 1), 329514, a - 0.01, b + 0.08, fout=0.07)
    shot('push_8', 765875, 14.615, 14.95, fout=0.1, gated=True)
    # the flick: the shoe swiping the griptape, here strokes of sandpaper on wood
    for k, (a, b) in enumerate([(0.860, 1.050), (1.400, 1.580), (2.710, 2.880), (2.880, 3.065), (3.845, 4.035),
                                (4.250, 4.445), (5.320, 5.550)]):
        shot('flick_%d' % (k + 1), 542509, a - 0.005, b + 0.02, fout=0.08)
