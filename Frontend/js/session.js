// Keeps the signed-in user's access token. The API checks the token on every request;
// the values read here only adjust the page (for example, showing "Log Out" or the admin links).
const sessionKey = "findlySession";

function saveSession(auth) {
  try {
    localStorage.setItem(sessionKey, JSON.stringify({ accessToken: auth.accessToken, expiresAt: auth.expiresAt }));
  } catch (error) {
    // Without storage the user stays a guest on the next page.
  }
}

function clearSession() {
  try {
    localStorage.removeItem(sessionKey);
  } catch (error) {
    // Nothing was stored.
  }
}

// Returns the access token, or null when there is none or it has expired.
function getAccessToken() {
  let session = null;
  try {
    session = JSON.parse(localStorage.getItem(sessionKey));
  } catch (error) {
    session = null;
  }

  if (!session || typeof session.accessToken !== "string" || !(Date.parse(session.expiresAt) > Date.now())) {
    clearSession();
    return null;
  }
  return session.accessToken;
}

function isSignedIn() {
  return getAccessToken() !== null;
}

// The claims inside the token: sub (user id), name and role. Empty when signed out.
function getSignedInClaims() {
  const token = getAccessToken();
  if (!token) return {};
  try {
    const payload = token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");
    const json = decodeURIComponent(Array.from(atob(payload), c => "%" + c.charCodeAt(0).toString(16).padStart(2, "0")).join(""));
    return JSON.parse(json);
  } catch (error) {
    return {};
  }
}

function getSignedInUserId() {
  return getSignedInClaims().sub || null;
}

function isSignedInAdmin() {
  const role = getSignedInClaims().role;
  return Array.isArray(role) ? role.includes("Admin") : role === "Admin";
}

// Only a page of this site may be returned to after signing in, never another website.
function safeReturnPage(value) {
  return /^[a-z0-9-]+\.html(\?[A-Za-z0-9=&%._-]*)?$/.test(value || "") ? value : "home.html";
}

// The current page and its query, to come back to after signing in.
function currentPage() {
  return window.location.pathname.split("/").pop() + window.location.search;
}

function loginPageFor(returnPage) {
  return "login.html?returnTo=" + encodeURIComponent(returnPage);
}

// Sends guests to the sign-in page, which brings them back here afterwards. Returns false when it did.
function requireSignIn() {
  if (isSignedIn()) return true;
  window.location.replace(loginPageFor(currentPage()));
  return false;
}
