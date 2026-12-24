"""Pair a Windows VisualReview run with all 26 references in Docs/VisualParity.md."""
import argparse
from pathlib import Path
import re
from PIL import Image, ImageDraw, ImageOps

ROOT = Path(__file__).resolve().parents[2]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("run", nargs="?", type=Path, help="Defaults to latest Logs/Visual-*")
    parser.add_argument("--refs", type=Path, default=ROOT.parent / "Game Interface")
    parser.add_argument("--out", type=Path)
    args = parser.parse_args()
    run = args.run or max((p for p in (ROOT / "Logs").glob("Visual-*") if p.is_dir()), default=None)
    if not run or not run.is_dir():
        parser.error("No VisualReview folder. Run PlayCheck.ps1 -VisualReview first.")
    doc = (ROOT / "Docs/VisualParity.md").read_text(encoding="utf-8")
    pairs = re.findall(r"^\| `?(\w+\.png)`? \| ([^|/\\]+\.png) \|", doc, re.M)
    references = {ref for _, ref in pairs}
    originals = {p.name for p in args.refs.glob("*.png") if p.is_file()}
    if len(references) != 26 or references != originals:
        parser.error(f"Expected all 26 PNGs. Unmapped {sorted(originals-references)}, missing {sorted(references-originals)}")
    if len(set(pairs)) != len(pairs) or len({shot for shot, _ in pairs}) != 25:
        parser.error("Expected 25 distinct Round 14 captures and no duplicate pairs")
    paths = [(args.refs / ref, run / shot) for shot, ref in pairs]
    missing = [str(p) for row in paths for p in row if not p.is_file()]
    if missing:
        parser.error("Missing files\n" + "\n".join(missing))
    out = args.out or run / "VisualParity.jpg"
    if any(out.resolve() == p.resolve() for row in paths for p in row):
        parser.error("Output cannot overwrite a source frame")
    sheet = Image.new("RGB", (1624, 490 * len(paths)), "#091221")
    draw = ImageDraw.Draw(sheet)
    for i, row in enumerate(paths):
        for j, path in enumerate(row):
            x, y = 8 + 808 * j, 490 * i
            with Image.open(path) as image:
                label = ("REFERENCE" if j == 0 else "WINDOWS") + f"    {path.name}    {image.width} x {image.height}"
                draw.text((x, y + 9), label.replace("’", "\u0027"), fill="#55e1c6" if j == 0 else "white")
                frame = ImageOps.contain(image.convert("RGB"), (800, 450), Image.Resampling.LANCZOS)
                sheet.paste(frame, (x + (800-frame.width)//2, y + 30 + (450-frame.height)//2))
    sheet.save(out, quality=94, subsampling=0)
    print(f"{len(references)}/26 references, {len(pairs)} comparisons, {out}")


if __name__ == "__main__":
    main()
