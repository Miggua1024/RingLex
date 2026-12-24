"""Offline builder. Usage: python build_sounds.py sounds.parquet en_US.txt sounds.bin
Requires duckdb (build only). See src/Sound-Licenses.txt for pinned data sources.
"""
from collections import defaultdict
import hashlib
from pathlib import Path
import re
import struct
import sys
from urllib.parse import unquote
import zlib

import duckdb


def checked(path, digest):
    if hashlib.sha256(path.read_bytes()).hexdigest() != digest:
        raise ValueError(f"Unexpected input: {path}")
    return path


def british_alternates(sounds):
    # Retain IPA correspondences, never senses or word lists. Only the live
    # dictionary entry determines whether the card has separate readings.
    grouped = defaultdict(lambda: defaultdict(lambda: (set(), set(), set())))
    query = sounds.filter("""
        (ipa IS NOT NULL OR mp3_url IS NOT NULL)
        AND list_has_any(tags, ['UK','Received-Pronunciation','Southern-England','US','General-American'])
    """).project("word, entry_id, tags, ipa, mp3_url")
    for word, entry, tags, ipa, url in query.fetchall():
        if not entry or not re.fullmatch(r"[a-z][a-z' -]{0,59}", word):
            continue
        tags = set(tags)
        if tags.intersection({"obsolete", "dated", "rare", "dialectal", "nonstandard", "archaic"}):
            continue
        british = tags.intersection({"UK", "Received-Pronunciation", "Southern-England"})
        uk, us, clips = grouped[word][entry]
        if ipa and re.fullmatch(r"/[^/,\s\-\[\]]{1,48}/", ipa):
            if british:
                uk.add(ipa[1:-1])
            if tags.intersection({"US", "General-American"}):
                us.add(ipa[1:-1])
        if british and url:
            clip = re.fullmatch(
                r"https://upload\.wikimedia\.org/wikipedia/commons/transcoded/"
                r"([a-f0-9]/[a-f0-9]{2}/([A-Za-z0-9_().%'-]+\.(?:ogg|oga|wav|flac)))/\2\.mp3", url)
            if clip:
                clips.add(clip[1])
    for word, entries in grouped.items():
        if len({p for uk, _, _ in entries.values() for p in uk}) < 2:
            continue
        matches = set()
        for uk, us, clips in entries.values():
            if len(uk) != 1:
                continue
            ipa = next(iter(uk))
            clip = next(iter(clips)) if len(clips) == 1 else ""
            for sound in us or {ipa}:
                matches.add((sound, ipa, clip))
        if matches:
            yield word, sorted(matches)


def collect(wiki, us):
    # Store only tagged accents. A transcription with no region isn't evidence of both.
    entries = defaultdict(lambda: [""] * 4)
    accents = ({"Received-Pronunciation", "UK", "Southern-England"},
               {"US", "General-American"})
    base = "https://upload.wikimedia.org/wikipedia/commons/transcoded/"
    rows = duckdb.read_parquet(str(wiki)).project("word, tags, ipa, mp3_url, sound_idx")
    for word, tags, ipa, url, _ in rows.order("word, sound_idx, ipa, mp3_url").fetchall():
        if not re.fullmatch(r"[a-z][a-z' -]{0,59}", word):
            continue
        tags = set(tags or ())
        if tags.intersection({"obsolete", "dated", "rare", "dialectal", "nonstandard"}):
            continue
        for i, labels in enumerate(accents):
            if not tags.intersection(labels):
                continue
            if ipa and re.fullmatch(r"/[^/,\s\-\[\]]{1,48}/", ipa):
                if not entries[word][i]:
                    entries[word][i] = ipa[1:-1]
            if not url or not url.startswith(base):
                continue
            # Keep only recordings whose filename actually names the headword.
            # Homophones, examples, numbered and POS-specific variants require review.
            path, _, mp3 = url[len(base):].rpartition("/")
            name = path.split("/")[-1]
            if mp3 != name + ".mp3" or not re.fullmatch(r"[0-9a-f]/[0-9a-f]{2}/[\w%().'-]+", path):
                continue
            stem = unquote(name).replace("_", " ").rsplit(".", 1)[0].lower()
            if stem in ("en-us-"+word, "en-uk-"+word) or (
                    stem.startswith("ll-q1860 (eng)-") and stem.split("-", 3)[-1] == word):
                if not entries[word][i+2]:
                    entries[word][i+2] = path
    for line in us.read_text(encoding="utf8").splitlines():
        word, ipa = line.split("\t")
        if re.fullmatch(r"[a-z][a-z'-]{0,47}", word) and not entries[word][1]:
            entries[word][1] = ipa.split(",")[0].strip("/ ")
    for word, pairs in british_alternates(duckdb.read_parquet(str(wiki))):
        for triple in pairs:
            entries[word].extend(triple)
    return entries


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


if __name__ == "__main__":
    wiki, us, output = map(Path, sys.argv[1:])
    data = collect(checked(wiki, "2827a1ccb274109ac6e1cb098ab4c88ef55d001517b868044a4ee9b0c8d3757d"),
                   checked(us, "2af6f154a5c363275f052d1f85acedef38ed185ca9745aa4314be77f6b70de67"))
    write(data, output)
    print("Keys", len(data), "UK IPA, US IPA, UK clips, US clips:",
          [sum(bool(row[i]) for row in data.values()) for i in range(4)])
