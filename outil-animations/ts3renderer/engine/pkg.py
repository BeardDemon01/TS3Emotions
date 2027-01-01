"""Extract of TS3Renderer's engine/pkg.py: only the resource types, RefPack and the name hashes."""
from __future__ import annotations

CLIP = 0x6B20C4F3
RIG = 0x8EAF13DE


def refpack(data: bytes) -> bytes:
    """RefPack (QFS) decompression; TS3 streams start with the 0x10FB header, no size prefix."""
    pos = 0
    if data[0] & 0x80:   # 4-byte sizes
        size = int.from_bytes(data[2:6], 'big')
        pos = 6
    else:
        size = int.from_bytes(data[2:5], 'big')
        pos = 5
    out = bytearray()
    n = len(data)
    while pos < n:
        c0 = data[pos]
        if c0 < 0x80:
            c1 = data[pos + 1]
            pos += 2
            plain, copy, off = c0 & 3, ((c0 & 0x1C) >> 2) + 3, ((c0 & 0x60) << 3) + c1 + 1
        elif c0 < 0xC0:
            c1, c2 = data[pos + 1], data[pos + 2]
            pos += 3
            plain, copy, off = (c1 >> 6) & 3, (c0 & 0x3F) + 4, ((c1 & 0x3F) << 8) + c2 + 1
        elif c0 < 0xE0:
            c1, c2, c3 = data[pos + 1], data[pos + 2], data[pos + 3]
            pos += 4
            plain, copy, off = c0 & 3, ((c0 & 0x0C) << 6) + c3 + 5, ((c0 & 0x10) << 12) + (c1 << 8) + c2 + 1
        elif c0 < 0xFC:
            plain, copy, off = ((c0 & 0x1F) << 2) + 4, 0, 0
            pos += 1
        else:
            plain, copy, off = c0 & 3, 0, 0
            pos += 1
        out += data[pos:pos + plain]
        pos += plain
        for _ in range(copy):
            out.append(out[-off])
        if c0 >= 0xFC:
            break
    return bytes(out[:size])


def fnv64(name: str) -> int:
    h = 0xCBF29CE484222325
    for c in name.lower().encode('ascii'):
        h = (h * 0x100000001B3) & 0xFFFFFFFFFFFFFFFF
        h ^= c
    return h


def fnv32(name: str) -> int:
    h = 0x811C9DC5
    for c in name.lower().encode('ascii'):
        h = (h * 0x01000193) & 0xFFFFFFFF
        h ^= c
    return h


def clip_instance(name: str) -> int:
    """Instance of an adult or object clip: FNV64 of the name with the top bit cleared (age variants differ, see
    SimsModdingKnowledge topics/clip-format.md)."""
    return fnv64(name) & 0x7FFFFFFFFFFFFFFF
