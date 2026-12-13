// Talks to the Findly API. Needs config.js and session.js to be loaded first.

// A failed request. status is 0 when the API could not be reached.
class ApiError extends Error {
  constructor(status, problem, retryAfterSeconds) {
    super((problem && problem.detail) || "Request failed with status " + status);
    this.status = status;
    this.errors = (problem && problem.errors) || {};
    this.retryAfterSeconds = retryAfterSeconds;
  }

  // Also matches list items, for example "Images[1]" for field "Images".
  hasFieldError(field) {
    return Object.entries(this.errors).some(([name, messages]) =>
      (name === field || name.startsWith(field + "[")) && Array.isArray(messages) && messages.length > 0);
  }
}

// Image and avatar URLs from the API are relative ("/uploads/...").
function apiUrl(path) {
  return findlyConfig.apiBaseUrl + path;
}

// Sends a request and returns the JSON response body, or null when there is none.
// options: method, query (object; empty values are left out), body (sent as JSON),
// form (FormData, sent as multipart), withToken (send the access token when the user is signed in).
async function apiRequest(path, options = {}) {
  const url = new URL(apiUrl(path));
  Object.entries(options.query || {}).forEach(([name, value]) => {
    if (value !== undefined && value !== null && value !== "") url.searchParams.set(name, value);
  });

  // The page's current language (set by saveLanguage), so names such as campus locations match it.
  const headers = { "Accept-Language": document.documentElement.lang === "ar" ? "ar" : "en" };
  let body;
  if (options.form !== undefined) {
    body = options.form;
  } else if (options.body !== undefined) {
    headers["Content-Type"] = "application/json";
    body = JSON.stringify(options.body);
  }
  const token = options.withToken ? getAccessToken() : null;
  if (token) headers.Authorization = "Bearer " + token;

  let response;
  try {
    response = await fetch(url, { method: options.method || "GET", headers, body });
  } catch (error) {
    throw new ApiError(0, null, null);
  }

  const text = await response.text();
  let data = null;
  try {
    data = text ? JSON.parse(text) : null;
  } catch (error) {
    data = null;
  }

  if (!response.ok) {
    // The token was refused (expired, account disabled or deleted), so the user is signed out here too.
    if (response.status === 401 && token) clearSession();
    const retryAfter = Number.parseInt(response.headers.get("Retry-After"), 10);
    throw new ApiError(response.status, data, Number.isNaN(retryAfter) ? null : retryAfter);
  }
  return data;
}

// A request that needs the user to be signed in.
function signedInRequest(path, options = {}) {
  return apiRequest(path, { ...options, withToken: true });
}

// Every page of a paged list, for screens that show the whole list at once. Stops after maxPages.
async function fetchAllPages(fetchPage, maxPages = 20) {
  const items = [];
  for (let page = 1; page <= maxPages; page++) {
    const result = await fetchPage({ page, pageSize: 50 });
    items.push(...result.items);
    if (items.length >= result.totalCount || result.items.length === 0) break;
  }
  return items;
}

// Dictionary key for failures every page handles the same way, or null when the page must decide.
function commonErrorKey(error) {
  if (!(error instanceof ApiError) || error.status >= 500) return "unexpectedError";
  if (error.status === 0) return "networkError";
  if (error.status === 429) return "tooManyRequests";
  return null;
}

// Fills {name} placeholders, for example fillText("Wait {seconds} s", { seconds: 30 }).
function fillText(text, values) {
  return text.replace(/\{(\w+)\}/g, (match, name) => (name in values ? values[name] : match));
}

function imagesForm(files) {
  const form = new FormData();
  files.forEach(file => form.append("images", file, file.name));
  return form;
}

// Ids from URLs are escaped before they become part of an API path.
const pathPart = value => encodeURIComponent(value);

const findlyApi = Object.freeze({
  register: body => apiRequest("/api/auth/register", { method: "POST", body }),
  login: body => apiRequest("/api/auth/login", { method: "POST", body }),
  forgotPassword: body => apiRequest("/api/auth/forgot-password", { method: "POST", body }),
  resetPassword: body => apiRequest("/api/auth/reset-password", { method: "POST", body }),

  campusLocations: () => apiRequest("/api/campus-locations"),
  publicStats: () => apiRequest("/api/stats"),
  browsePosts: query => apiRequest("/api/posts", { query }),
  getPost: postId => apiRequest("/api/posts/" + pathPart(postId)),
  // Signed-in users' tickets are linked to their account.
  createSupportTicket: body => apiRequest("/api/support-tickets", { method: "POST", body, withToken: true }),

  createPost: body => signedInRequest("/api/posts", { method: "POST", body }),
  updatePost: (postId, body) => signedInRequest("/api/posts/" + pathPart(postId), { method: "PUT", body }),
  deletePost: postId => signedInRequest("/api/posts/" + pathPart(postId), { method: "DELETE" }),
  resolvePost: postId => signedInRequest("/api/posts/" + pathPart(postId) + "/resolve", { method: "POST" }),
  uploadPostImages: (postId, files) => signedInRequest("/api/posts/" + pathPart(postId) + "/images", { method: "POST", form: imagesForm(files) }),
  deletePostImage: (postId, imageId) => signedInRequest("/api/posts/" + pathPart(postId) + "/images/" + pathPart(imageId), { method: "DELETE" }),
  myPosts: query => signedInRequest("/api/users/me/posts", { query }),
  myPost: postId => signedInRequest("/api/users/me/posts/" + pathPart(postId)),
  myPostStats: () => signedInRequest("/api/users/me/posts/stats"),
  postMatches: postId => signedInRequest("/api/users/me/posts/" + pathPart(postId) + "/matches"),
  // The photo is only used for the suggestion; nothing is saved.
  describeImage: file => {
    const form = new FormData();
    form.append("image", file, file.name);
    return signedInRequest("/api/ai/describe", { method: "POST", form });
  },

  profile: () => signedInRequest("/api/users/me"),
  updateProfile: body => signedInRequest("/api/users/me", { method: "PUT", body }),
  changePassword: body => signedInRequest("/api/users/me/password", { method: "PUT", body }),
  settings: () => signedInRequest("/api/users/me/settings"),
  updateSettings: body => signedInRequest("/api/users/me/settings", { method: "PUT", body }),
  deleteAccount: body => signedInRequest("/api/users/me", { method: "DELETE", body }),
  uploadAvatar: file => {
    const form = new FormData();
    form.append("image", file, file.name);
    return signedInRequest("/api/users/me/avatar", { method: "PUT", form });
  },

  startConversation: postId => signedInRequest("/api/conversations", { method: "POST", body: { postId } }),
  conversations: query => signedInRequest("/api/conversations", { query }),
  messages: (conversationId, query) => signedInRequest("/api/conversations/" + pathPart(conversationId) + "/messages", { query }),
  sendMessage: (conversationId, content) => signedInRequest("/api/conversations/" + pathPart(conversationId) + "/messages", { method: "POST", body: { content } }),
  markConversationRead: conversationId => signedInRequest("/api/conversations/" + pathPart(conversationId) + "/read", { method: "POST" }),

  notifications: query => signedInRequest("/api/notifications", { query }),
  unreadNotificationCount: () => signedInRequest("/api/notifications/unread-count"),
  markNotificationRead: notificationId => signedInRequest("/api/notifications/" + pathPart(notificationId) + "/read", { method: "POST" }),
  markAllNotificationsRead: () => signedInRequest("/api/notifications/read-all", { method: "POST" }),

  adminStats: () => signedInRequest("/api/admin/stats"),
  adminPosts: query => signedInRequest("/api/admin/posts", { query }),
  setPostVisibility: (postId, visibility, reason) => signedInRequest("/api/admin/posts/" + pathPart(postId) + "/visibility", { method: "PUT", body: { visibility, reason } }),
  adminUsers: query => signedInRequest("/api/admin/users", { query }),
  setAccountStatus: (userId, status, reason) => signedInRequest("/api/admin/users/" + pathPart(userId) + "/status", { method: "PUT", body: { status, reason } })
});
