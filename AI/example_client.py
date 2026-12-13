"""
Example client for the Findly AI Service.

Usage:
    FINDLY_AI_API_KEY=<key> python example_client.py https://YOUR-SERVICE-URL
or set the AI_SERVICE_URL environment variable.

It calls every endpoint once with the images in ./samples and prints the results.
"""
import os
import sys

import requests

BASE = (sys.argv[1] if len(sys.argv) > 1 else os.environ.get("AI_SERVICE_URL", "http://localhost:8000")).rstrip("/")
TIMEOUT = 120  # first request after start-up and /describe can take a while
HEADERS = {"X-API-Key": os.environ.get("FINDLY_AI_API_KEY", "")}


def health():
    return requests.get(f"{BASE}/health", timeout=TIMEOUT).json()


def embed_image(path):
    with open(path, "rb") as f:
        r = requests.post(f"{BASE}/embed/image", files={"file": f}, headers=HEADERS, timeout=TIMEOUT)
    r.raise_for_status()
    return r.json()["vector"]          # 768 numbers


def embed_text(text):
    r = requests.post(f"{BASE}/embed/text", json={"text": text}, headers=HEADERS, timeout=TIMEOUT)
    r.raise_for_status()
    return r.json()["vector"]          # 1024 numbers


def describe(path):
    with open(path, "rb") as f:
        r = requests.post(f"{BASE}/describe", files={"file": f}, headers=HEADERS, timeout=TIMEOUT)
    if r.status_code == 503:           # generation failed: show "feature not available"
        return None
    r.raise_for_status()
    return r.json()                    # {category, color, brand, description}


def match(query, candidates, top_k=3):
    body = {"query": query, "candidates": candidates, "top_k": top_k}
    r = requests.post(f"{BASE}/match", json=body, headers=HEADERS, timeout=TIMEOUT)
    r.raise_for_status()
    return r.json()["matches"]


if __name__ == "__main__":
    print("health   :", health())

    # 1) A found report (wallet) and a lost report (wallet) -> same item
    found = {"id": "found_1", "category": "Accessories", "location": "Main Library",
             "image_vectors": [embed_image("samples/item01_found.jpg")],
             "text_vector": embed_text("Brown leather wallet with a black elastic band")}
    lost = {"id": "lost_1", "category": "Accessories", "location": "Main Library",
            "image_vectors": [embed_image("samples/item01_lost.jpg")],
            "text_vector": embed_text("محفظة جلد بنية عليها شريط مطاطي أسود")}

    # 2) A different item of the same category (watch)
    other = {"id": "found_2", "category": "Accessories", "location": "Science Building",
             "image_vectors": [embed_image("samples/item04_found.jpg")],
             "text_vector": embed_text("Silver and rose gold wristwatch")}

    print("describe :", describe("samples/item01_found.jpg"))

    # 3) Match the lost wallet against both candidates: found_1 should rank first
    print("match    :", match(lost, [found, other]))
