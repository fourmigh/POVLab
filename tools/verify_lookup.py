#!/usr/bin/env python3
"""Validate a POVLab lookup .bin against shared/lookup-format.md v0."""

import argparse
import hashlib
import struct
import sys
import zlib

HEADER_FMT = "<4sHHBBBBHHHhbBHII"  # 32 bytes, little-endian
HEADER_SIZE = struct.calcsize(HEADER_FMT)

FLAG_CRC32 = 1
AXIS_NAMES = {0: "theta", 1: "z"}
LAYOUT_NAMES = {0: "slice-major", 1: "led-major"}


def fail(message):
    print(f"FAIL: {message}", file=sys.stderr)
    return 1


def validate(path, dump):
    data = open(path, "rb").read()
    if len(data) < HEADER_SIZE:
        return fail(f"file too short: {len(data)} bytes")

    fields = struct.unpack_from(HEADER_FMT, data, 0)
    (magic, version, header_size, axis, channels, bits, layout,
     n_slice, n_col, n_led, zero_offset, direction, flags, reserved,
     payload_size, crc32) = fields

    errors = []
    if magic != b"POVL":
        errors.append(f"magic: expected b'POVL', got {magic!r}")
    if version != 1:
        errors.append(f"version: expected 1, got {version}")
    if header_size != HEADER_SIZE:
        errors.append(f"header_size: expected {HEADER_SIZE}, got {header_size}")
    if axis not in AXIS_NAMES:
        errors.append(f"axis: unsupported {axis}")
    if channels not in (1, 3):
        errors.append(f"channels: expected 1 or 3, got {channels}")
    if bits != 8:
        errors.append(f"bits_per_channel: v0 expects 8, got {bits}")
    if layout != 0:
        errors.append(f"layout: v0 expects 0 (slice-major), got {layout}")
    if n_slice < 1 or n_col < 1 or n_led < 1:
        errors.append(f"dimensions must be >= 1, got {n_slice}x{n_col}x{n_led}")
    if direction not in (-1, 1):
        errors.append(f"direction: expected -1 or 1, got {direction}")

    expected_payload = n_slice * n_col * n_led * channels * (bits // 8)
    if payload_size != expected_payload:
        errors.append(f"payload_size: expected {expected_payload}, got {payload_size}")
    if len(data) != header_size + payload_size:
        errors.append(f"file size: expected {header_size + payload_size}, got {len(data)}")

    payload = data[header_size:header_size + payload_size]
    if flags & FLAG_CRC32:
        actual_crc = zlib.crc32(payload) & 0xFFFFFFFF
        if actual_crc != crc32:
            errors.append(f"crc32: expected {crc32:08X}, got {actual_crc:08X}")
    elif crc32 != 0:
        errors.append("crc32 field is non-zero but the CRC32 flag is off")

    print(f"file      : {path}")
    print(f"size      : {len(data)} bytes")
    print(f"magic     : {magic.decode('ascii', errors='replace')}")
    print(f"version   : {version}")
    print(f"axis      : {AXIS_NAMES.get(axis, axis)}")
    print(f"layout    : {LAYOUT_NAMES.get(layout, layout)}")
    print(f"grid      : {n_slice} slices x {n_col} cols x {n_led} LEDs")
    print(f"channels  : {channels}")
    print(f"bits      : {bits}")
    print(f"zero_off  : {zero_offset}")
    print(f"direction : {direction}")
    print(f"payload   : {payload_size} bytes")
    print(f"crc32     : {crc32:08X}")
    print(f"sha256    : {hashlib.sha256(data).hexdigest()}")

    if dump and payload_size:
        step = channels
        slice_bytes = n_col * n_led * channels
        first = payload[:slice_bytes]
        print(f"first slice ({slice_bytes} bytes): {first.hex(' ')}")

    if errors:
        for error in errors:
            print(f"FAIL: {error}", file=sys.stderr)
        return 1

    print("OK")
    return 0


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("path", help="lookup .bin file")
    parser.add_argument("--dump", action="store_true", help="print the first slice as hex")
    args = parser.parse_args()
    try:
        return validate(args.path, args.dump)
    except OSError as exc:
        return fail(str(exc))


if __name__ == "__main__":
    sys.exit(main())
