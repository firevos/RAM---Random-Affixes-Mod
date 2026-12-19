import argparse
from pathlib import Path

from PIL import Image


PROJECT_ROOT = Path(__file__).resolve().parent.parent
INPUT_DIR = PROJECT_ROOT / "InputForScripts"
OUTPUT_DIR = PROJECT_ROOT / "OutputForScripts"
BORDER_DIR = PROJECT_ROOT / "AffixSetBorders"


def load_set_icon(parser, border_name):
    if not border_name.lower().endswith(".png"):
        border_name += ".png"
    if Path(border_name).name != border_name:
        parser.error("Specify a border filename from AffixSetBorders.")

    border_path = BORDER_DIR / border_name
    if not border_path.is_file():
        parser.error(f"Border not found: {border_path}")

    with Image.open(border_path) as source:
        return source.convert("RGBA")


def main():
    parser = argparse.ArgumentParser(description="Apply one or two affix set badges to all input PNG icons.")
    parser.add_argument("border", help="Set badge for the bottom-right corner, e.g. pyromancer")
    parser.add_argument("second_border", nargs="?", help="Optional set badge for the bottom-left corner")
    args = parser.parse_args()

    border = load_set_icon(parser, args.border)
    set_names = [Path(args.border).stem]
    if args.second_border:
        second_border = load_set_icon(parser, args.second_border)
        if second_border.size != border.size:
            second_border = second_border.resize(border.size, Image.Resampling.LANCZOS)

        bounds = second_border.getchannel("A").getbbox()
        if bounds is None:
            parser.error(f"Second set badge is empty: {args.second_border}")

        # Move the artwork to the opposite corner without mirroring its design.
        left_badge = second_border.crop(bounds)
        border.alpha_composite(left_badge, (border.width - bounds[2], bounds[1]))
        set_names.append(Path(args.second_border).stem)

    if not INPUT_DIR.is_dir():
        parser.error(f"Input folder not found: {INPUT_DIR}")

    png_files = sorted(path for path in INPUT_DIR.iterdir() if path.is_file() and path.suffix.lower() == ".png")
    if not png_files:
        print("No PNG files found in the input folder.")
        return

    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    for input_path in png_files:
        with Image.open(input_path) as source:
            icon = source.convert("RGBA")
        if icon.size != border.size:
            icon = icon.resize(border.size, Image.Resampling.LANCZOS)

        result = Image.alpha_composite(icon, border)
        result.save(OUTPUT_DIR / input_path.name)
        print(f"Saved {input_path.name}")

    print(f"Applied {' and '.join(set_names)} to {len(png_files)} icons.")


if __name__ == "__main__":
    main()
