// Findly workspace pages: the user's dashboard area, the security admin area, and the shared pages
// (privacy, terms, AI, 404, access denied, error). Page-specific code is in workspace-user.js and workspace-admin.js.
// Needs language.js, config.js, session.js, api.js and workspace-text.js to be loaded first.

// What each page loads and who may open it.
const workspacePages = {
  dashboard: { load: "loadDashboard", signIn: true },
  "ai-matches": { load: "loadSmartMatchReports", signIn: true, userOnly: true },
  messages: { load: "loadMessages", signIn: true },
  notifications: { load: "loadNotifications", signIn: true },
  profile: { load: "loadProfile", signIn: true },
  settings: { load: "loadSettings", signIn: true },
  "admin-dashboard": { load: "loadAdminDashboard", admin: true },
  "admin-posts": { load: "loadAdminPosts", admin: true },
  "admin-users": { load: "loadAdminUsers", admin: true },
  "admin-cases": { load: "loadAdminCases", admin: true },
  "admin-handovers": { load: "loadAdminHandovers", admin: true },
  "admin-stats": { load: "loadAdminStats", admin: true }
};

// Dictionary key for a failed request that the page does not handle itself.
function workspaceErrorKey(error, fallbackKey) {
  if (!(error instanceof ApiError) || error.status >= 500) return fallbackKey || "unexpectedError";
  if (error.status === 0) return "networkError";
  if (error.status === 429) return "tooManyRequests";
  return fallbackKey || "unexpectedError";
}

Vue.createApp({
  components: { NavShortcuts },
  mixins: [
    dashboardPage, messagesPage, notificationsPage, profilePage, settingsPage,
    adminDashboardPage, adminPostsPage, adminUsersPage, adminCasesPage, adminHandoversPage, adminStatsPage
  ],
  data() {
    return {
      page: document.body.dataset.page,
      language: getLanguage(),
      signedIn: isSignedIn(),
      isAdmin: isSignedInAdmin(),
      signedInName: getSignedInClaims().name || "",
      // "loading", "ready" or "error" for the page's main data.
      loadState: "loading",
      // Changes on every load, so a slow earlier answer does not overwrite a newer one.
      loadToken: 0,
      busy: false,
      stats: { reports: "—", resolved: "—", conversations: "—", unread: "—", returned: "—", handovers: "—", users: "—" },
      posts: [],
      conversations: [],
      users: [],
      cases: [],
      handovers: [],
      bars: [],
      notifications: [],
      threads: {},
      activeConversation: null,
      conversationSearch: "",
      messageDraft: "",
      profile: { fullName: "", email: "", userType: "Student", bio: "" },
      preferences: { emailNotifications: true, chatNotifications: true, matchAlerts: false },
      password: { current: "", newPassword: "", confirm: "" },
      adminSearch: "",
      adminType: "All",
      adminStatus: "All",
      userFilter: "All",
      selectedHandover: null,
      aiNotes: "",
      matchReports: [],
      selectedMatchReport: "",
      matchResults: [], // Empty until the AI service is integrated.
      // A dictionary key and its {placeholders}, so the message follows a language change.
      noticeKey: "",
      noticeValues: {},
      modalAction: "",
      modalItem: null,
      modalReason: "",
      modalPassword: "",
      modalError: "",
      selectedUserId: null,
      userManageReason: "",
      userManageError: "",
      userManageNotice: ""
    };
  },
  computed: {
    // The pages' empty-state blocks also show loading and load errors, so they never claim "nothing here" too early.
    t() {
      const words = workspaceWords[this.language];
      if (this.loadState === "ready") return words;
      const state = this.loadState === "loading" ? words.loading : words.loadFailed;
      return { ...words, noData: state, connectHint: "", notificationsLater: "", conversationsLater: "" };
    },
    notice() { return this.noticeKey ? fillText(this.t[this.noticeKey], this.noticeValues) : ""; },
    unreadCount() { return this.notifications.filter(n => !n.read).length; },
    filteredConversations() {
      const q = this.conversationSearch.toLowerCase();
      return this.conversations.filter(conversation => (conversation.name + " " + conversation.item).toLowerCase().includes(q));
    },
    chosenConversation() { return this.conversations.find(c => c.id === this.activeConversation); },
    chosenMessages() { return this.threads[this.activeConversation] || []; },
    // Posts and users are already filtered by the API.
    filteredPosts() { return this.posts; },
    filteredUsers() { return this.users; },
    selectedUser() { return this.users.find(u => u.id === this.selectedUserId) || null; },
    chosenHandover() { return this.handovers.find(h => h.id === this.selectedHandover); },
    modalNeedsReason() { return ["hidePost", "restorePost", "deletePost"].includes(this.modalAction); },
    modalDanger() { return ["deleteAccount", "deletePost"].includes(this.modalAction); }
  },
  mounted() {
    this.updateLanguage();
    const access = workspacePages[this.page] || {};
    if ((access.signIn || access.admin) && !requireSignIn()) return;
    if ((access.admin && !this.isAdmin) || (access.userOnly && this.isAdmin)) {
      window.location.replace("access-denied.html");
      return;
    }
    if (this.signedIn && this.page !== "profile") this.loadSignedInName();
    this.loadPage();
  },
  methods: {
    updateLanguage() {
      saveLanguage(this.language);
    },
    toggleLanguage() {
      this.language = this.language === "en" ? "ar" : "en";
      this.updateLanguage();
      if (this.page === "settings" && this.settingsLoaded) this.saveSettings();
      // Location names, notification texts and dates come from the API in the chosen language.
      else if (this.page !== "profile") this.loadPage();
    },
    async loadPage() {
      const loader = (workspacePages[this.page] || {}).load;
      if (!loader) {
        this.loadState = "ready";
        return;
      }
      const token = ++this.loadToken;
      this.loadState = "loading";
      try {
        await this[loader]();
        if (token === this.loadToken) this.loadState = "ready";
      } catch (error) {
        if (token !== this.loadToken || this.handleSignedOut(error) || this.handleForbidden(error)) return;
        this.loadState = "error";
      }
    },
    // Smart Matches only: select an existing active report. No AI request is sent yet.
    async loadSmartMatchReports() {
      const token = this.loadToken;
      const reports = await fetchAllPages(paging => findlyApi.myPosts({ ...paging, status: "Active", sort: "Newest" }));
      if (token !== this.loadToken) return;
      this.matchReports = reports.filter(report => report.status === "Active");
      const requested = this.selectedMatchReport || new URLSearchParams(window.location.search).get("report");
      this.selectedMatchReport = this.matchReports.some(report => report.id === requested) ? requested : "";
      this.matchResults = [];
    },
    async loadSignedInName() {
      try {
        this.signedInName = (await findlyApi.profile()).fullName;
      } catch (error) {
        this.handleSignedOut(error);
      }
    },
    fill: fillText,
    formatDay(day) {
      return new Intl.DateTimeFormat(this.language === "ar" ? "ar-JO" : "en-GB", { dateStyle: "medium", timeZone: "UTC" })
        .format(new Date(day + "T00:00:00Z"));
    },
    // A line in the user's "Recent Reports" list.
    postLine(post) {
      return {
        id: post.id,
        name: post.itemName, arName: post.itemName,
        location: post.campusLocation.name,
        type: this.t[post.type.toLowerCase()]
      };
    },
    showNotice(key, values = {}) {
      this.noticeKey = key;
      this.noticeValues = values;
    },
    clearNotice() {
      this.noticeKey = "";
      this.noticeValues = {};
    },
    // A refused token means the session ended: sign in again and come back. Returns true when it redirected.
    handleSignedOut(error) {
      if (!(error instanceof ApiError) || error.status !== 401) return false;
      window.location.replace(loginPageFor(currentPage()));
      return true;
    },
    handleForbidden(error) {
      if (!(error instanceof ApiError) || error.status !== 403) return false;
      window.location.replace("access-denied.html");
      return true;
    },
    // Shows the matching message for a failed request. Returns true when the page was left instead.
    handleApiError(error, fallbackKey) {
      if (this.handleSignedOut(error) || this.handleForbidden(error)) return true;
      this.showNotice(workspaceErrorKey(error, fallbackKey), { seconds: error.retryAfterSeconds || 30 });
      return false;
    },
    logOut() {
      clearSession();
      window.location.href = "home.html";
    },
    goBack() {
      if (document.referrer && new URL(document.referrer).origin === window.location.origin) history.back();
      else window.location.href = "home.html";
    },
    openUserManager(user) {
      this.selectedUserId = user.id;
      this.userManageReason = "";
      this.userManageError = "";
      this.userManageNotice = "";
    },
    closeUserManager() {
      this.selectedUserId = null;
      this.userManageReason = "";
      this.userManageError = "";
      this.userManageNotice = "";
    },
    // action: "logout", "deleteAccount", "hidePost", "restorePost" or "deletePost". item: the admin post line, if any.
    openAction(action, item = null) {
      this.modalAction = action;
      this.modalItem = item;
      this.modalReason = "";
      this.modalPassword = "";
      this.modalError = "";
    },
    closeAction() {
      this.modalAction = "";
      this.modalItem = null;
      this.modalError = "";
    },
    async confirmAction() {
      this.modalError = "";
      if (this.modalAction === "logout") {
        this.logOut();
        return;
      }
      if (this.modalNeedsReason && this.modalReason.trim().length < 3) {
        this.modalError = "actionReasonRequired";
        return;
      }
      if (this.modalAction === "deleteAccount" && !this.modalPassword) {
        this.modalError = "wrongPassword";
        return;
      }
      this.busy = true;
      try {
        if (this.modalAction === "deleteAccount") {
          await findlyApi.deleteAccount({ password: this.modalPassword });
          clearSession();
          window.location.href = "home.html";
          return;
        }
        const visibility = { hidePost: "Hidden", restorePost: "Visible", deletePost: "Deleted" }[this.modalAction];
        await this.changeVisibility(this.modalItem, visibility, this.modalReason.trim());
        this.closeAction();
      } catch (error) {
        if (this.handleSignedOut(error) || this.handleForbidden(error)) return;
        this.modalError = error instanceof ApiError && error.hasFieldError("Password") ? "wrongPassword"
          : error instanceof ApiError && error.status === 409 ? "ownerDeleted"
          : workspaceErrorKey(error);
      } finally {
        this.busy = false;
      }
    },
    showAiNotice() {
      this.showNotice("aiUnavailable");
    }
  }
}).mount("#app");
