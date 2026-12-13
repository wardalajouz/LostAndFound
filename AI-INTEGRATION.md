# AI integration

Bayan's AI Service (`AI/`) is connected to the API and to Shatha's pages. The service turns photos and text into
vectors, suggests descriptions, and scores possible matches. The API stores the vectors and decides who is matched
and who is notified. Without the AI settings the site works exactly as before, with the AI features switched off.

## Set it up

1. Update the database once: from `Backend/LostAndFound.API`, run `dotnet ef database update`
   (or `Update-Database` in Visual Studio). This applies migration `AddAiVectors`.
2. Get the service URL and API key from Bayan (privately), then from `Backend/LostAndFound.API`:
   ```
   dotnet user-secrets set "Ai:ServiceUrl" "https://xxxx.trycloudflare.com"
   dotnet user-secrets set "Ai:ApiKey" "<key>"
   ```
   Never put the key in `appsettings.json` or GitHub. The Colab URL changes every time Bayan restarts the notebook;
   run the first command again with the new URL. The key stays the same if she saved it in Colab Secrets.
3. Start the API as usual. Existing reports are analysed in the background within a few minutes.

To try the site without Colab or a GPU, start the service with stand-in models (see `AI/README.md`, section 7):
```
cd AI
FINDLY_AI_API_KEY=local-test-key-0123456789 python tests/run_fake_service.py 8000
```
and set `Ai:ServiceUrl` to `http://127.0.0.1:8000` and `Ai:ApiKey` to the same key. The stand-in models give
real responses with made-up similarity, so use them for testing the flow, not the quality.

## What the user sees

| Page | Feature |
|---|---|
| create-lost, create-found | **Generate Description** (enabled after a photo is chosen) fills the description, and the colour, brand and category only when they are empty. The user checks everything before publishing. |
| ai-matches | **Smart Matches** for one of the user's active reports: up to 5 possible matches with a similarity percentage. A new report shows "Still analysing" and updates by itself. |
| notifications | **Possible match** for both owners when a new or edited report matches theirs (the 3 best matches). Follows the "similar items" setting. |
| browse, lost, found | **Search by meaning**: "محفظة" also finds "Brown wallet". Word search still works and the filters still apply. |

## How it works

- **Indexing in the background.** Creating or editing a report, or adding or removing a photo, marks it
  for analysis (`Posts.NeedsAiIndexing`). A background worker sends the report's text
  (`"{item name}. {colour}. {description}"`) and its stored photos to the service, saves the vectors, and then looks
  for matches. Publishing a report never waits for the AI. If the service is down, the report waits and the worker
  tries again after 30 seconds.
- **Photos sent to the service** are the stored WebP copies, with location and camera data already removed.
  Generate Description cleans the uploaded photo the same way and does not save it.
- **Candidates for a match:** the opposite type (lost against found), active, visible, the same category the user chose,
  a different owner, already analysed, and a sensible date (the found date is on or after the lost date).
  The 100 most recent candidates are sent (`Ai:MaxCandidates`, at most 200).
- **Location** is sent as the campus location ID, so it is the same in English and Arabic.
- **Search by meaning** compares the search text's vector with the stored report vectors inside the API.
  Reports above `Ai:SearchThreshold` (0.55) are added to the word-search results. If the service does not answer
  within 8 seconds, Browse uses word search only.
- **AI service down:** Generate Description says so and the user writes the description; Smart Matches says
  "not available, try again"; search falls back to words; reports are still published and analysed later.

## API changes

| Endpoint | Purpose |
|---|---|
| `POST /api/ai/describe` | Multipart field `image` (JPG, PNG or WebP, up to 5 MB). Returns `{category, color, brand, description}`. 400 for a bad image, 429 after 10 requests a minute per user, 503 when the AI is off or fails. Signed-in users only. |
| `GET /api/users/me/posts/{id}/matches` | `{status, matches: [{post, score}]}` for the user's own report. `status` is `Ready`, `Pending` (still analysing) or `Unavailable`. 404 for other users' reports. |

`category` from describe is one of the `ItemCategory` names, or `null` when the AI's answer is not one of them.

## Settings (`Ai` section)

| Setting | Default | Meaning |
|---|---|---|
| `ServiceUrl` | empty | The service address. Empty switches the AI features off. |
| `ApiKey` | empty | Sent as `X-API-Key`. Required, at least 16 characters, when `ServiceUrl` is set. User secrets only. |
| `TimeoutSeconds` | 120 | For indexing, describe and matching. |
| `SearchTimeoutSeconds` | 8 | For search by meaning. |
| `SearchThreshold` | 0.55 | Lowest similarity for search by meaning. A starting value; adjust after testing with real reports. |
| `MaxCandidates` | 100 | Recent candidates sent to Smart Match (1 to 200). |
| `IndexingIntervalSeconds` | 5 | How often the background worker looks for reports to analyse. |

The API does not start if `ServiceUrl` is not an http or https address, or if the key is missing or too short.
The describe limit is `RateLimiting:Ai` in `appsettings.json`.

## Database

Migration `AddAiVectors` adds `Posts.NeedsAiIndexing`, `Posts.TextEmbedding` (1024 numbers) and
`PostImages.Embedding` (768 numbers), stored as `varbinary`. It marks every existing report for analysis.
No existing data is changed.

## Changes to Bayan's service

- **API key:** every endpoint except `/health` needs `X-API-Key`. The service does not start without
  `FINDLY_AI_API_KEY`. The Colab notebook reads it from Colab Secrets. Before this, anyone with the tunnel URL
  could use the service.
- **Checks:** images up to 10 MB, vectors must have the right length and contain only real numbers (a NaN used to
  cause a 500 error), limits on images, candidates, `top_k` and `threshold`, and an unknown category from the model
  becomes `Other`.
- `uvicorn` listens on `127.0.0.1` only; the notebook's Cloudflare tunnel is the way in.
- Tests: `AI/tests` (41 tests) with stand-in models, so they run on any laptop.

## Tests

- Backend: 582 automated tests pass (was 504).
- AI Service: 41 tests.
- Frontend: 421 browser checks, 33 for PR #5 and 35 for the AI features, against the real API and the real
  service code with stand-in models, including the AI service going down and coming back.
- Not tested yet: the real models through Bayan's Colab link.
