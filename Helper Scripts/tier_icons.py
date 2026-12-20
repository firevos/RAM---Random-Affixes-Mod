"""Shared file handling and color operations for the tier icon commands."""

import argparse
import re
from pathlib import Path

from PIL import Image

OUTPUT_SIZE = 160


def hex_to_rgb(color):
    color = color.strip().lstrip("#")
    if len(color) != 6:
        raise ValueError(f"Invalid color {color}. Use a value like #FFD23C.")
    return tuple(int(color[i:i + 2], 16) for i in (0, 2, 4))


def tint(brightness, alpha, color):
    def channel(scale):
        return brightness.point(lambda value: int(value * scale / 255))

    red, green, blue = map(channel, hex_to_rgb(color))
    return Image.merge("RGBA", (red, green, blue, alpha))


def process_folder(description, generate_tiers):
    parser = argparse.ArgumentParser(description=description)
    parser.add_argument("input", type=Path, help="Folder containing the source PNG icons")
    parser.add_argument("output", type=Path, help="Folder where generated icons will be saved")
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    inputs = sorted(args.input.glob("*.png"))
    if not inputs:
        print("No PNG files found in the input folder.")
        return

    for path in inputs:
        with Image.open(path) as source:
            image = source.convert("RGBA").resize((OUTPUT_SIZE, OUTPUT_SIZE), Image.Resampling.LANCZOS)
        for tier, result in generate_tiers(image):
            stem = re.sub(r"_\d+$", f"_{tier}", path.stem)
            name = stem + path.suffix
            result.save(args.output / name)
            print(f"Saved {name}")
