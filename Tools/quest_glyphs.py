"""Verify the Quest bitmap font, or rebuild it with --bake (Pillow, fonttools)."""

import argparse
import io
import json
from pathlib import Path
import re
import struct

from fontTools.ttLib import TTFont
from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
COURTX = ROOT / "Unity/Assets/CourtX"
FONT = COURTX / "Resources/FiveMobileUI.ttf"
ASSET = ROOT / "Tools/QuestGlyphs/FiveQuestGlyphs.bytes"
HEADER = struct.Struct("<4sHHHH")
GLYPH = struct.Struct("<HhhHHHHH")
SIZE = 48


def bake():
    with TTFont(FONT) as source:
        codes = sorted(source.getBestCmap())
    font = ImageFont.truetype(str(FONT), SIZE)
    width, gutter = 2048, 6
    x = y = gutter
    row_height = 0
    records, tiles = [], []
    for code in codes:
        char = chr(code)
        glyph_mask, offset = font.getmask2(char, mode="L", anchor="ls")
        mask = Image.frombytes("L", glyph_mask.size, bytes(glyph_mask))
        bounds = mask.getbbox()
        left = top = w = h = 0
        if bounds:
            mask = mask.crop(bounds)
            w, h = mask.size
            left, top = offset[0] + bounds[0], -(offset[1] + bounds[1])
            if x + w + gutter > width:
                x, y, row_height = gutter, y + row_height + 2 * gutter, 0
            tiles.append((mask, (x, y)))
        records.append(GLYPH.pack(code, left, top, w, h, round(font.getlength(char)), x, y))
        x += w + 2 * gutter
        row_height = max(row_height, h)

    height = 1 << (y + row_height + gutter - 1).bit_length()
    alpha = Image.new("L", (width, height))
    for mask, pos in tiles:
        alpha.paste(mask, pos)
    atlas = Image.new("RGBA", alpha.size, "white")
    atlas.putalpha(alpha)
    png = io.BytesIO()
    atlas.save(png, "PNG", optimize=True)
    header = HEADER.pack(b"CQG1", SIZE, width, height, len(records))
    ASSET.parent.mkdir(exist_ok=True)
    ASSET.write_bytes(header + b"".join(records) + png.getvalue())


def verify(replay_dir=None):
    assert ASSET.is_file(), f"Quest static glyph resource missing: {ASSET}"
    data = io.BytesIO(ASSET.read_bytes())
    signature, size, width, height, count = HEADER.unpack(data.read(HEADER.size))
    assert signature == b"CQG1" and size == SIZE
    glyphs = {}
    for _ in range(count):
        code, left, top, w, h, advance, x, y = GLYPH.unpack(data.read(GLYPH.size))
        assert chr(code) not in glyphs
        glyphs[chr(code)] = (left, top, w, h, advance, x, y)
    with Image.open(io.BytesIO(data.read())) as png:
        assert png.size == (width, height)
        alpha = png.getchannel("A")
    with TTFont(FONT) as source:
        assert set(glyphs) == {chr(c) for c in source.getBestCmap()}
    font = ImageFont.truetype(str(FONT), size)
    for char, (left, top, w, h, advance, x, y) in glyphs.items():
        assert advance == round(font.getlength(char)) and advance > 0, char
        # Draw at a known baseline and compare the actual sampled rectangle and
        # bearings rather than just testing that a Unicode mapping exists.
        expected = Image.new("L", (size * 3, size * 3))
        ImageDraw.Draw(expected).text((size, size), char, font=font, fill=255, anchor="ls")
        box = expected.getbbox()
        if char == " ":
            assert box is None and w == h == 0
            continue
        assert box == (size + left, size - top, size + left + w, size - top + h), char
        assert 0 <= x < x + w <= width and 0 <= y < y + h <= height
        assert alpha.crop((x, y, x + w, y + h)).tobytes() == expected.crop(box).tobytes(), char

    # C# comments can contain symbols that never appear in the player's UI.
    tokens = re.compile(r'''//[^\n]*|/\*[\s\S]*?\*/|"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*' ''', re.VERBOSE)
    literals = [token for p in (COURTX / "Scripts").glob("Five*.cs")
                for token in tokens.findall(p.read_text("utf-8-sig")) if token[0] in "\"'"]
    plays = json.loads((COURTX / "Resources/FiveZonePlays.json").read_text("utf-8-sig"))
    strings = "".join(literals) + json.dumps(plays, ensure_ascii=False)
    required = {c for c in strings if c.isprintable()} | {chr(c) for c in range(32, 127)}
    if replay_dir:
        replays = list(replay_dir.glob("*.json"))
        assert replays, f"No replay JSON found in {replay_dir}"
        for replay in replays:
            saved = json.loads(replay.read_text("utf-8-sig"))
            required.update(c for c in json.dumps(saved, ensure_ascii=False) if c.isprintable())
        print(f"Checked {len(replays)} saved replay files.")
    assert not required - glyphs.keys(), f"Missing UI characters: {sorted(required - glyphs.keys())}"
    print(f"QUEST GLYPHS PASS: {len(glyphs)} codepoints, {len(glyphs) - 1} ink masks and space, "
          f"{len(required)} required characters, {width}x{height} at {size}px.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--bake", action="store_true")
    parser.add_argument("--replays", type=Path, help="Also verify a directory of historical replay JSON files.")
    args = parser.parse_args()
    if args.bake:
        bake()
    verify(args.replays)
