"""Build the offline Chinese-to-English translation index with Python 3.11 and DuckDB."""
from collections import defaultdict, Counter
import hashlib
from pathlib import Path
import re
import struct
import sys
import zlib

import duckdb


def pages(path):
    data = path.read_bytes()
    end, = struct.unpack_from("<I", data, 4)
    count, = struct.unpack_from("<I", data, end)
    pos, offsets = end + 4, []
    for _ in range(count):
        pos += data[pos] + 1
        offsets.append(struct.unpack_from("<I", data, pos)[0])
        pos += 4
    offsets.append(end)
    for start, stop in zip(offsets, offsets[1:]):
        for line in zlib.decompress(data[start:stop], -15).decode().splitlines():
            yield line.split("\t")


def write(entries, output):
    # Same paged layout as words.bin. BMP keys sort in .NET ordinal order.
    keys = sorted(entries)
    directory = []
    with output.open("wb") as f:
        f.write(b"LXD1\0\0\0\0")
        for start in range(0, len(keys), 128):
            directory.append((keys[start].encode(), f.tell()))
            block = "".join("\t".join([k] + entries[k]) + "\n" for k in keys[start:start+128])
            page = zlib.compress(block.encode(), 9, wbits=-15)
            if len(page) > 262144 or len(directory[-1][0]) >= 128:
                raise ValueError("Page exceeds LXD1 limits")
            f.write(page)
        offset = f.tell()
        f.write(struct.pack("<i", len(directory)))
        for key, pos in directory:
            f.write(bytes([len(key)]) + key + struct.pack("<i", pos))
        f.seek(4)
        f.write(struct.pack("<i", offset))


def build(source, output):
    if hashlib.sha256(source.read_bytes()).hexdigest() != "d0d82ccdb6c7fe88df911cffc71033b646c780d40a61166ae8f6659f19cec75f":
        raise ValueError("Unexpected translations file")
    duckdb.read_parquet(str(source)).create_view("translations")
    words = Path(__file__).resolve().parents[1] / "src" / "words.bin"
    base = {r[0] for r in pages(words) if len(r) == 4 and r[0] == r[1].lower()}
    reverse = defaultdict(Counter)
    for _, word, text in duckdb.sql("""
        SELECT entry_id, src_word, word FROM translations
        WHERE code IN ('zh','cmn') AND lang IN ('Chinese Mandarin','Chinese','Mandarin','Simplified Chinese')
        AND regexp_full_match(src_word, '[a-z][a-z ''-]{0,44}')
        ORDER BY entry_id, sense, word""").fetchall():
        text = (text or "").split("/")[-1].strip()
        if re.fullmatch(r"[\u4e00-\u9fff]{1,16}", text):
            reverse[text][word] += 1
    index = {}
    for text, matches in reverse.items():
        options = sorted(matches, key=lambda w: (w not in base, -matches[w], len(w), w))
        index[text] = ["；".join(options[:5])]
    write(index, output)


if __name__ == "__main__":
    build(*map(Path, sys.argv[1:]))
