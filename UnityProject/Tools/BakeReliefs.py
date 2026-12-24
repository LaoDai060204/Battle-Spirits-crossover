"""Rebuild Spirit mesh samples from the alpha channel, preserving original PNGs."""
import base64
import json
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import distance_transform_edt, gaussian_filter, map_coordinates

root = Path(__file__).resolve().parents[1] / "Assets/Resources/BSC"


def sample(code):
    with Image.open(root.parents[1] / "Texture/Resources/BSC/Models" / (code + ".png")) as image:
        alpha = np.array(image.getchannel("A"))[::-1]
    # UV (0, 0) is the bottom left. The padded border closes silhouettes at the edges.
    mask = alpha[::4, ::4] > 70
    distance = distance_transform_edt(np.pad(mask, 1))[1:-1, 1:-1]
    smooth = gaussian_filter(distance, max(alpha.shape) / 330.0)
    y, x = np.mgrid[0:smooth.shape[0]-1:33j, 0:smooth.shape[1]-1:33j]
    depth = map_coordinates(smooth, (y, x), order=1)
    if depth.max() <= 0:
        raise ValueError("Missing opaque silhouette for " + code)
    quantized = np.round(255 * np.sqrt(depth / depth.max())).astype("uint8")
    return {"code": code, "samples": base64.b64encode(quantized.tobytes()).decode("ascii")}


if __name__ == "__main__":
    cards = json.loads((root / "Catalog.json").read_text(encoding="utf-8"))["cards"]
    codes = sorted(card["code"] for card in cards if card.get("model"))
    if not codes or len(codes) != len(set(codes)):
        raise ValueError("Invalid Spirit catalog")
    result = {"entries": [sample(code) for code in codes]}
    output = root.parents[1] / "Animation/Resources/BSC/Reliefs.json"
    temporary = output.with_suffix(".json.tmp")
    temporary.write_bytes((json.dumps(result, indent=1) + "\n").encode("utf-8"))
    temporary.replace(output)
    print(f"{len(codes)} Spirit meshes saved in {output}")
