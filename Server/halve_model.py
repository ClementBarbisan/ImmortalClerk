"""Makes a half-size copy of a .safetensors model: its 32-bit numbers are stored in 16 bits.

    python halve_model.py sd_turbo.safetensors sd_turbo_fp16.safetensors

Forge paints in 16 bits anyway, so the pictures are practically the same, but the file takes half the disk and
half the memory while it loads. Only Python's standard library is needed (numpy makes it faster).
"""

import json
import os
import struct
import sys

try:
    import numpy
except ImportError:
    numpy = None

CHUNK = 4 * 1024 * 1024  # numbers at a time


def to_half(data):
    if numpy is not None:
        return numpy.frombuffer(data, "<f4").astype("<f2").tobytes()
    count = len(data) // 4
    return struct.pack("<%de" % count, *struct.unpack("<%df" % count, data))


def halve(source, target):
    """Writes the copy under another name first, so an interrupted one is never taken for a model."""
    partial = target + ".part"
    with open(source, "rb") as src:
        size = struct.unpack("<Q", src.read(8))[0]
        header = json.loads(src.read(size))
        start = 8 + size
        metadata = header.pop("__metadata__", None)
        tensors = sorted(header.items(), key=lambda item: item[1]["data_offsets"][0])
        new_header, offset = {}, 0
        if metadata is not None:
            new_header["__metadata__"] = metadata
        for name, info in tensors:
            length = info["data_offsets"][1] - info["data_offsets"][0]
            half = info["dtype"] == "F32"
            new_length = length // 2 if half else length
            new_header[name] = {"dtype": "F16" if half else info["dtype"], "shape": info["shape"],
                                "data_offsets": [offset, offset + new_length]}
            offset += new_length
        encoded = json.dumps(new_header, separators=(",", ":")).encode("utf-8")
        encoded += b" " * (-len(encoded) % 8)
        with open(partial, "wb") as out:
            out.write(struct.pack("<Q", len(encoded)) + encoded)
            for name, info in tensors:
                begin, end = info["data_offsets"]
                src.seek(start + begin)
                left = end - begin
                while left > 0:
                    data = src.read(min(left, CHUNK * 4))
                    if not data:
                        raise ValueError(source + " is incomplete.")
                    left -= len(data)
                    out.write(to_half(data) if info["dtype"] == "F32" else data)
    os.replace(partial, target)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    halve(sys.argv[1], sys.argv[2])
