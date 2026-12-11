"""Membangun assembly .NET MINIMAL sintetis (tanpa compiler) untuk menguji dll.py.
Hanya untuk tes: struktur metadata ditulis manual sesuai ECMA-335."""
import struct


def build():
    strings = bytearray(b"\0")

    def S(s):
        i = len(strings)
        strings.extend(s.encode() + b"\0")
        return i

    blob = bytearray(b"\0")

    def B(b):
        i = len(blob)
        blob.extend(bytes([len(b)]) + b)
        return i

    u2 = lambda *v: b"".join(struct.pack("<H", x) for x in v)
    u4 = lambda *v: b"".join(struct.pack("<I", x) for x in v)
    tfm = b"\x01\x00" + bytes([len(b".NETStandard,Version=v2.1")]) + b".NETStandard,Version=v2.1" + b"\x00\x00"
    t = {}
    t[0x00] = [u2(0, S("Test.dll"), 1, 0, 0)]
    t[0x01] = [u2(6, S("Object"), S("System")), u2((2 << 2) | 2, S("TargetFrameworkAttribute"), S("System.Runtime.Versioning"))]
    t[0x02] = [u4(0) + u2(S("<Module>"), 0, 0, 1, 1),
               u4(1) + u2(S("Foo"), S("My.Ns"), (1 << 2) | 1, 1, 1)]
    t[0x04] = [u2(6, S("Count"), B(b"\x06\x08"))]
    t[0x06] = [u4(0) + u2(0, 0x86, S("DoIt"), B(b"\x20\x01\x01\x08"), 1)]
    t[0x0A] = [u2((2 << 3) | 1, S(".ctor"), B(b"\x20\x01\x01\x0e"))]
    t[0x0C] = [u2((1 << 5) | 14, (1 << 3) | 3, B(tfm))]
    t[0x15] = [u2(2, 1)]
    t[0x17] = [u2(0, S("Level"), B(b"\x28\x00\x08"))]
    t[0x18] = [u2(2, 1, (1 << 1) | 1)]
    t[0x20] = [u4(0) + u2(1, 2, 3, 4) + u4(0) + u2(0, S("TestAsm"), 0)]
    t[0x23] = [u2(4, 0, 0, 0) + u4(0) + u2(0, S("mscorlib"), 0, 0),
               ]
    valid = 0
    for k in t:
        valid |= 1 << k
    body = b"".join(b"".join(rows) for _, rows in sorted(t.items()))
    counts = b"".join(u4(len(rows)) for _, rows in sorted(t.items()))
    tables = u4(0) + bytes([2, 0, 0, 1]) + struct.pack("<QQ", valid, 0) + counts + body
    while len(tables) % 4:
        tables += b"\0"
    while len(strings) % 4:
        strings.append(0)
    while len(blob) % 4:
        blob.append(0)
    guid = b"\x11" * 16
    ver = b"v4.0.30319\0\0"
    streams = [(b"#~", bytes(tables)), (b"#Strings", bytes(strings)), (b"#GUID", guid), (b"#Blob", bytes(blob))]
    hdr_len = 16 + len(ver) + 4 + sum(8 + ((len(n) + 1 + 3) // 4) * 4 for n, _ in streams)
    off, sh = hdr_len, b""
    for n, d in streams:
        sh += u4(off, len(d)) + n + b"\0" * (((len(n) + 1 + 3) // 4) * 4 - len(n))
        off += len(d)
    md = u4(0x424A5342) + u2(1, 1) + u4(0, len(ver)) + ver + u2(0, len(streams)) + sh + b"".join(d for _, d in streams)
    cli = u4(72) + u2(2, 5) + u4(0x2000 + 72, len(md)) + u4(1) + b"\0" * 52
    sect = cli + md
    dos = b"MZ" + b"\0" * 0x3A + u4(0x40)
    coff = b"PE\0\0" + u2(0x14C, 1) + u4(0, 0, 0) + u2(224, 0x2102)
    opt = u2(0x10B) + b"\0" * 94
    dd = b"\0" * (14 * 8) + u4(0x2000, 72) + b"\0" * 8
    opt += dd
    secthdr = b".text\0\0\0" + u4(len(sect), 0x2000, len(sect), 0x200) + b"\0" * 16
    img = dos + coff + opt + secthdr
    img += b"\0" * (0x200 - len(img))
    return img + sect


if __name__ == "__main__":
    import sys
    sys.stdout.buffer.write(build())
