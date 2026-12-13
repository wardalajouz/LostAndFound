"""
Stand-ins for the three AI models, so the service can be tested on any laptop without a GPU
or the 8 GB model download. Only the models are replaced: the HTTP endpoints, the API key check,
the validation and the Smart Match scoring are the real code from ai_service.py.

The fake vectors are deterministic:
- an image vector depends on the image's average colour (same colour -> same vector);
- a text vector is built from its words, with a few Arabic words mapped to English,
  so "محفظة" and "wallet" share a word.
"""
import hashlib
import json
import os
import sys
import types

import numpy as np

IMAGE_DIM = 768
TEXT_DIM = 1024

SYNONYMS = {
    "محفظة": "wallet", "محفظه": "wallet", "شنطة": "bag", "حقيبة": "bag", "ساعة": "watch",
    "مفاتيح": "keys", "مفتاح": "keys", "جوال": "phone", "هاتف": "phone", "موبايل": "phone",
    "بنية": "brown", "بني": "brown", "أسود": "black", "سوداء": "black", "أزرق": "blue", "زرقاء": "blue",
    "جلد": "leather",
}


def _unit(seed_text, dim):
    seed = int.from_bytes(hashlib.sha256(seed_text.encode()).digest()[:8], "big")
    v = np.random.default_rng(seed).standard_normal(dim)
    return v / np.linalg.norm(v)


def fake_image_vector(img):
    r, g, b = (int(c) // 64 for c in np.asarray(img.convert("RGB")).reshape(-1, 3).mean(axis=0))
    return _unit(f"colour-{r}-{g}-{b}", IMAGE_DIM)


def fake_text_vector(text):
    words = [SYNONYMS.get(w, w) for w in "".join(ch if ch.isalnum() else " " for ch in text.lower()).split()]
    words = [w for w in words if len(w) > 2]
    if not words:
        return _unit("empty", TEXT_DIM)
    v = sum(_unit("word-" + w, TEXT_DIM) for w in words)
    return v / np.linalg.norm(v)


def fake_describe(img):
    """Model output text, like Qwen's. A 13-pixel-wide image makes the model "fail"."""
    if img.width == 13:
        return "Sorry, I cannot help with that."
    r, g, b = np.asarray(img.convert("RGB")).reshape(-1, 3).mean(axis=0)
    colour = max((r, "red"), (g, "green"), (b, "blue"))[1]
    return json.dumps({"category": "Accessories", "color": colour, "brand": None,
                       "description": f"A {colour} item photographed for the test."})


def install_stub_modules():
    """Makes `import torch`, `transformers` and `sentence_transformers` work without the real packages."""
    class _Anything:
        def __init__(self, *args, **kwargs):
            pass

        def __call__(self, *args, **kwargs):
            return self

        def __getattr__(self, name):
            return self

        @classmethod
        def from_pretrained(cls, *args, **kwargs):
            return cls()

    torch = types.ModuleType("torch")
    torch.cuda = types.SimpleNamespace(is_available=lambda: False)
    torch.no_grad = lambda: (lambda fn: fn)
    torch.float16 = torch.float32 = "float"
    nn = types.ModuleType("torch.nn")
    functional = types.ModuleType("torch.nn.functional")
    nn.functional = functional
    torch.nn = nn
    transformers = types.ModuleType("transformers")
    transformers.AutoModel = transformers.AutoProcessor = transformers.Qwen3VLForConditionalGeneration = _Anything
    sentence_transformers = types.ModuleType("sentence_transformers")
    sentence_transformers.SentenceTransformer = _Anything
    sys.modules.update({"torch": torch, "torch.nn": nn, "torch.nn.functional": functional,
                        "transformers": transformers, "sentence_transformers": sentence_transformers})


def load_service_with_fake_models():
    """Imports ai_service.py with the stand-in models. FINDLY_AI_API_KEY must already be set."""
    sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
    install_stub_modules()
    import ai_service
    ai_service.embed_image = fake_image_vector
    ai_service.embed_text = fake_text_vector
    ai_service.describe_image = fake_describe
    return ai_service
