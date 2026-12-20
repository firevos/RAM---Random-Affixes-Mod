from PIL import ImageChops

from tier_icons import process_folder, tint

WHITE_COLOR = "#FFFFFF"
WHITE_POINT = 180


def generate_white(image):
    # The brightest channel keeps saturated colors bright, including pure red.
    red, green, blue, alpha = image.split()
    value = ImageChops.lighter(red, ImageChops.lighter(green, blue))
    value = value.point(lambda v: 255 if v >= WHITE_POINT else int(v * 255 / WHITE_POINT))
    yield 1, tint(value, alpha, WHITE_COLOR)


if __name__ == "__main__":
    process_folder("Convert colored tier icons to white _1 icons while preserving shading.", generate_white)
