"""Replaces TS3Renderer's engine/f32.py, which runs the processor's own rsqrtss and rcpss from assembled memory. Here the
exact values stand in (its own fallback): no executable memory, and the same result on every computer."""
from __future__ import annotations

import numpy as np

F = np.float32


def rsqrt(v) -> np.float32:
    return F(1.0) / np.sqrt(F(v))


def rcp(v) -> np.float32:
    return F(1.0) / F(v)
