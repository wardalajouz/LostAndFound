"""
Tests for ai_service.py with stand-in models (see fake_models.py). They check the API key,
the input validation, the description clean-up and the Smart Match scoring.

Run from the AI folder:
  pip install fastapi python-multipart numpy pillow pydantic pytest httpx
  python -m pytest tests
"""
import io
import json
import os

import numpy as np
import pytest
from PIL import Image

KEY = "test-key-0123456789abcdef"
os.environ["FINDLY_AI_API_KEY"] = KEY

from fake_models import IMAGE_DIM, TEXT_DIM, load_service_with_fake_models  # noqa: E402

service = load_service_with_fake_models()
from fastapi.testclient import TestClient  # noqa: E402

client = TestClient(service.app)
AUTH = {"X-API-Key": KEY}


def png(colour=(200, 30, 30), size=(40, 30)):
    buffer = io.BytesIO()
    Image.new("RGB", size, colour).save(buffer, "PNG")
    return buffer.getvalue()


def unit(seed, dim):
    v = np.random.default_rng(seed).standard_normal(dim)
    return (v / np.linalg.norm(v)).tolist()


def report(report_id, image_seed=None, text_seed=1, category="Bags", location="16"):
    return {"id": report_id, "category": category, "location": location,
            "image_vectors": [] if image_seed is None else [unit(image_seed, IMAGE_DIM)],
            "text_vector": unit(text_seed, TEXT_DIM)}


# ---------- API key ----------

def test_health_needs_no_key():
    assert client.get("/health").json()["status"] == "ok"


@pytest.mark.parametrize("headers", [{}, {"X-API-Key": "wrong-key-0123456789"}, {"X-API-Key": KEY[:-1]}])
@pytest.mark.parametrize("call", [
    lambda h: client.post("/embed/text", json={"text": "wallet"}, headers=h),
    lambda h: client.post("/embed/image", files={"file": ("a.png", png(), "image/png")}, headers=h),
    lambda h: client.post("/describe", files={"file": ("a.png", png(), "image/png")}, headers=h),
    lambda h: client.post("/match", json={"query": report("q"), "candidates": []}, headers=h),
])
def test_every_endpoint_refuses_a_missing_or_wrong_key(call, headers):
    assert call(headers).status_code == 401


def test_service_refuses_to_start_without_a_key(monkeypatch):
    import importlib
    monkeypatch.setenv("FINDLY_AI_API_KEY", "short")
    with pytest.raises(RuntimeError, match="FINDLY_AI_API_KEY"):
        importlib.reload(service)
    monkeypatch.setenv("FINDLY_AI_API_KEY", KEY)
    importlib.reload(service)
    load_service_with_fake_models()


# ---------- Embeddings ----------

def test_image_embedding_has_768_numbers():
    response = client.post("/embed/image", files={"file": ("a.png", png(), "image/png")}, headers=AUTH)
    assert response.status_code == 200
    assert len(response.json()["vector"]) == IMAGE_DIM


def test_webp_images_are_accepted():
    buffer = io.BytesIO()
    Image.new("RGB", (40, 30), (0, 0, 200)).save(buffer, "WEBP")
    response = client.post("/embed/image", files={"file": ("a.webp", buffer.getvalue(), "image/webp")}, headers=AUTH)
    assert response.status_code == 200


def test_text_embedding_has_1024_numbers():
    response = client.post("/embed/text", json={"text": "محفظة جلد بنية"}, headers=AUTH)
    assert response.status_code == 200
    assert len(response.json()["vector"]) == TEXT_DIM


def test_empty_text_is_400():
    assert client.post("/embed/text", json={"text": "   "}, headers=AUTH).status_code == 400


def test_very_long_text_is_422():
    assert client.post("/embed/text", json={"text": "a" * 4001}, headers=AUTH).status_code == 422


def test_not_an_image_is_400():
    response = client.post("/embed/image", files={"file": ("a.png", b"not an image", "image/png")}, headers=AUTH)
    assert response.status_code == 400


def test_image_over_10_mb_is_413():
    big = b"\x89PNG" + b"0" * (10 * 1024 * 1024)
    response = client.post("/embed/image", files={"file": ("a.png", big, "image/png")}, headers=AUTH)
    assert response.status_code == 413


# ---------- Describe ----------

def test_describe_returns_only_the_four_fields():
    response = client.post("/describe", files={"file": ("a.png", png((0, 0, 220)), "image/png")}, headers=AUTH)
    assert response.status_code == 200
    assert response.json() == {"category": "Accessories", "color": "blue", "brand": None,
                               "description": "A blue item photographed for the test."}


def test_describe_failure_is_503():
    response = client.post("/describe", files={"file": ("a.png", png(size=(13, 13)), "image/png")}, headers=AUTH)
    assert response.status_code == 503
    assert response.json()["detail"] == "description_unavailable"


@pytest.mark.parametrize("model_output, expected", [
    ({"category": "Jewellery", "color": "gold", "brand": "null", "description": " A ring. "},
     {"category": "Other", "color": "gold", "brand": None, "description": "A ring."}),
    ({"category": "Keys", "color": 5, "description": "Two keys", "extra": "dropped"},
     {"category": "Keys", "color": None, "brand": None, "description": "Two keys"}),
    ({"category": "Keys", "color": "silver", "description": "  "}, None),
    (["not", "an", "object"], None),
    (None, None),
])
def test_description_clean_up(model_output, expected):
    assert service.clean_description(model_output) == expected


# ---------- Match: validation ----------

@pytest.mark.parametrize("change", [
    lambda body: body["query"].update(text_vector=[0.1] * 10),
    lambda body: body["query"].update(image_vectors=[[0.1] * 10]),
    lambda body: body["candidates"][0].update(image_vectors=[unit(1, IMAGE_DIM)] * 11),
    lambda body: body.update(candidates=[report(f"c{i}") for i in range(201)]),
    lambda body: body.update(top_k=0),
    lambda body: body.update(threshold=1.5),
    lambda body: body["query"].update(id=""),
])
def test_bad_match_requests_are_422_not_500(change):
    body = {"query": report("q"), "candidates": [report("c1")], "top_k": 3}
    change(body)
    assert client.post("/match", json=body, headers=AUTH).status_code == 422


def test_nan_in_a_vector_is_422():
    # Python's JSON parser accepts the non-standard NaN literal, so the service must reject it itself.
    body = json.dumps({"query": report("q"), "candidates": [report("c1")]}).replace(
        json.dumps(report("c1")["text_vector"][0]), "NaN", 1)
    response = client.post("/match", content=body, headers={**AUTH, "Content-Type": "application/json"})
    assert response.status_code == 422


# ---------- Match: scoring (Bayan's formula and thresholds, unchanged) ----------

def match(query, candidates, **extra):
    response = client.post("/match", json={"query": query, "candidates": candidates, **extra}, headers=AUTH)
    assert response.status_code == 200
    return response.json()["matches"]


def test_same_item_ranks_first_and_unrelated_items_are_dropped():
    query = report("lost", image_seed=7, text_seed=7)
    result = match(query, [report("other", image_seed=8, text_seed=8), report("same", image_seed=7, text_seed=7)])
    assert [m["id"] for m in result] == ["same"]
    assert result[0] == {"id": "same", "score": 1.0, "image_score": 1.0, "text_score": 1.0}


def test_score_formula_with_images():
    query = report("q", image_seed=7, text_seed=7, location="16")
    result = match(query, [report("c", image_seed=7, text_seed=7, location="17")])
    assert result[0]["score"] == pytest.approx(0.5 + 0.4, abs=1e-4)


def test_text_only_uses_the_lower_threshold_and_formula():
    query = report("q", text_seed=7)
    result = match(query, [report("c", image_seed=3, text_seed=7)])
    assert result[0]["image_score"] is None
    assert result[0]["score"] == pytest.approx(0.9 + 0.1, abs=1e-4)


def test_other_categories_are_skipped():
    query = report("q", image_seed=7, text_seed=7, category="Bags")
    assert match(query, [report("c", image_seed=7, text_seed=7, category="Keys")]) == []


def test_top_k_limits_and_orders_results():
    query = report("q", image_seed=7, text_seed=7)
    near = report("near", image_seed=7, text_seed=7, location="99")
    best = report("best", image_seed=7, text_seed=7)
    result = match(query, [near, best], top_k=1)
    assert [m["id"] for m in result] == ["best"]
