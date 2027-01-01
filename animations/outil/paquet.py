"""RefPack, la compression des packages des Sims 3. python3 paquet.py <dossier des clips> <dossier de sortie>"""
import glob, os, sys


def refpack(d):
    out = bytearray(b'\x10\xfb' + len(d).to_bytes(3, 'big')); last = {}; i = lit = 0; n = len(d)
    def flush(upto):
        nonlocal lit
        while upto - lit > 3:
            k = min((upto - lit) // 4 * 4, 112); out.append(0xE0 | (k // 4 - 1)); out.extend(d[lit:lit + k]); lit += k
    while i + 4 <= n:
        k = d[i:i + 4]; best = 0
        for j in reversed(last.get(k, ())):
            o = i - j
            if o > 131072: break
            m = 4
            while m < 1028 and i + m < n and d[j + m] == d[i + m]: m += 1
            if m > best and (m > 4 or o <= 16384): best, off = m, o
            if best > 200: break
        last.setdefault(k, []).append(i)
        if len(last[k]) > 24: del last[k][:12]
        if not best: i += 1; continue
        flush(i); a = i - lit; o = off - 1
        if best <= 10 and o < 1024: out += bytes([(o >> 8) << 5 | (best - 3) << 2 | a, o & 255])
        elif best <= 67 and o < 16384: out += bytes([0x80 | best - 4, a << 6 | o >> 8, o & 255])
        else: out += bytes([0xC0 | (o >> 16) << 4 | (best - 5 >> 8) << 2 | a, o >> 8 & 255, o & 255, best - 5 & 255])
        out += d[lit:i]
        for q in range(i + 1, min(i + best, n - 4)): last.setdefault(d[q:q + 4], []).append(q)
        i += best; lit = i
    flush(n); out.append(0xFC | (n - lit)); out += d[lit:n]
    return bytes(out)


def one(a):
    f, to = a; d = open(f, 'rb').read(); p = refpack(d)
    with open(os.path.join(to, os.path.basename(f)), 'wb') as h: h.write(p)
    return len(d), len(p)


if __name__ == '__main__':
    from multiprocessing import Pool
    os.makedirs(sys.argv[2], exist_ok=True)
    with Pool(4) as p: r = p.map(one, [(f, sys.argv[2]) for f in sorted(glob.glob(sys.argv[1] + '/*.clip'))], 1)
    print(len(r), 'clips :', sum(a for a, _ in r), '->', sum(b for _, b in r), 'octets')
