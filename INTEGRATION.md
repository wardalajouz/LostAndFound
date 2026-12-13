# Frontend and backend integration

Shatha's full design (`Findly-full design.zip`) is connected to the API. Her layout, styles and texts are kept.
Changes to her pages are limited to wiring data, removing "UI preview" notes, and the few additions listed under "Changes to the design".

## Run it

1. Update the database once (new columns, see "Backend changes"). In Visual Studio: Package Manager Console, `Update-Database`.
   Or from `Backend/LostAndFound.API`: `dotnet ef database update`.
2. Start the API with the `http` profile (`http://localhost:5176`).
3. Open the `Frontend` folder in VS Code and start Live Server, then open `http://127.0.0.1:5500/home.html`.

The API only accepts requests from `http://127.0.0.1:5500` and `http://localhost:5500` (`Cors:AllowedOrigins` in `appsettings.json`).
If the frontend is served from another address, add it there and also update `Frontend:ResetPasswordUrl`,
which must point at `reset-password.html` on that address. The API address used by the frontend is in `Frontend/js/config.js`.

## What is connected

| Pages | Connected to |
|---|---|
| login, register, forgot, reset-password | sign in, create account, reset email, new password. After signing in, the user returns to the page they wanted (for example the report form). |
| home | "Findly in Numbers", recent lost and found items |
| browse, lost, found, post-details | search, filters, pages of results, photos, handover details, Message Owner |
| contact | support tickets |
| create-lost, create-found, edit-post, my-items | create, edit (including photos), resolve and delete reports |
| dashboard, messages, notifications, profile, settings | the user's numbers, chat, notifications, profile and profile picture, notification settings, password, log out, delete account |
| admin-* | security dashboard, hide/restore/delete posts with a reason, disable/reactivate users, resolved cases, handovers, statistics |

Pages that need an account send guests to sign in. Admin pages send other users to `access-denied.html`; the API refuses them too.

## Backend changes

- Found reports handed to security now store the **security office, handover date, handover time** and **public pickup instructions**
  (the fields in Shatha's form). Office, date and time are required when "Handed to Security" is ticked. The handover cannot be
  before the date found or in the future.
- Profile has **About Me** (`bio`, up to 250 characters), as in the profile page.
- New public endpoint `GET /api/stats` for the home page numbers. Resolved reports count as returned items.
- Admin statistics also return the handover, account and conversation counts used on the admin pages.
- Migration `AddHandoverDetailsAndBio`. It only adds nullable columns, so existing data is kept.

## Changes to the design

- Report pages: the campus location list is enabled; the edit page no longer shows the "preview type" switch (a report's type cannot change).
- My Items: report cards with View, Edit, Mark as Resolved and Delete replace the preview buttons.
- Profile: a "Change Photo" button next to the picture uploads a profile picture (JPG, PNG or WebP, up to 5 MB).
- Profile: a "Current Password" field appears only when the email is changed (the API requires it).
- Settings: "Email updates" is now "Report status updates", because Findly does not email notifications.
- Admin posts: hiding, restoring and deleting ask for a reason, which the API requires.
- Headers: signed-in users see Log Out (and My Dashboard on public pages). The Security Admin link shows only for admins.

## Not covered yet

- Private verification details can only be typed when "Handed to Security" is ticked, as in the design.
- AI features: connected; see `AI-INTEGRATION.md`.
- Chat has no live connection; open chats check for new messages every 8 seconds.

## Tests

- Backend: 582 automated tests pass (504 before the AI features).
- Frontend: 421 browser checks against the real API, including every page as guest, user and admin in English and Arabic,
  plus 33 for PR #5 and 35 for the AI features.
