"""
Runs the real ai_service.py with stand-in models (see fake_models.py), on this computer only.
Use it to run and test the whole Findly site without a GPU or Bayan's Colab link.
The answers are not real AI results.

  FINDLY_AI_API_KEY=<secret> python tests/run_fake_service.py [port]
"""
import sys

import uvicorn

from fake_models import load_service_with_fake_models

if __name__ == "__main__":
    service = load_service_with_fake_models()
    port = int(sys.argv[1]) if len(sys.argv) > 1 else 8000
    uvicorn.run(service.app, host="127.0.0.1", port=port, log_level="warning")
