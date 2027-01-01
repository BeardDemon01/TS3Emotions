"""Rotations en quaternions (x, y, z, w) : les quelques operations de scipy dont la conversion a besoin, sans scipy."""
import math


class Rot:
    __slots__ = ('q',)

    def __init__(self, q):
        x, y, z, w = (float(v) for v in q)
        n = math.sqrt(x * x + y * y + z * z + w * w)
        self.q = (x / n, y / n, z / n, w / n)

    def __mul__(self, other):
        ax, ay, az, aw = self.q; bx, by, bz, bw = other.q
        return Rot((aw * bx + ax * bw + ay * bz - az * by, aw * by + ay * bw + az * bx - ax * bz,
                    aw * bz + az * bw + ax * by - ay * bx, aw * bw - ax * bx - ay * by - az * bz))

    def inv(self):
        x, y, z, w = self.q
        return Rot((-x, -y, -z, w))

    def apply(self, v):
        x, y, z, w = self.q; a, b, c = (float(t) for t in v)
        tx, ty, tz = 2 * (y * c - z * b), 2 * (z * a - x * c), 2 * (x * b - y * a)
        return [a + w * tx + y * tz - z * ty, b + w * ty + z * tx - x * tz, c + w * tz + x * ty - y * tx]

    def rotvec(self):
        x, y, z, w = self.q if self.q[3] >= 0 else tuple(-v for v in self.q)
        s = math.sqrt(x * x + y * y + z * z)
        k = 2 * math.atan2(s, w) / s if s > 1e-12 else 2.0
        return [x * k, y * k, z * k]

    @staticmethod
    def from_rotvec(v):
        a = math.sqrt(sum(t * t for t in v))
        k = math.sin(a / 2) / a if a > 1e-12 else 0.5
        return Rot((v[0] * k, v[1] * k, v[2] * k, math.cos(a / 2)))

    def halfway(self, other):
        """Milieu des deux rotations, par le plus court chemin."""
        s = 1 if sum(a * b for a, b in zip(self.q, other.q)) >= 0 else -1
        return Rot([a + s * b for a, b in zip(self.q, other.q)])


IDENTITY = Rot((0, 0, 0, 1))
