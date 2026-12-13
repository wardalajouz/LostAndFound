// Signed-in user pages: dashboard, messages, notifications, profile and settings.
// Each page is a Vue mixin used by workspace.js. Needs api.js and session.js.

// "14:05" for today, otherwise the date, in the page's language.
function shortTime(instant, language) {
  const date = new Date(instant);
  const locale = language === "ar" ? "ar-JO" : "en-GB";
  const sameDay = date.toDateString() === new Date().toDateString();
  return new Intl.DateTimeFormat(locale, sameDay ? { hour: "2-digit", minute: "2-digit" } : { dateStyle: "medium" }).format(date);
}

function initials(fullName) {
  return fullName.split(/\s+/).filter(Boolean).slice(0, 2).map(part => part[0].toUpperCase()).join("") || "?";
}

const notificationIcons = { NewMessage: "💬", SimilarItemFound: "🔎", PostResolved: "✅", PostModerated: "🛡️" };

const dashboardPage = {
  methods: {
    async loadDashboard() {
      const [stats, inbox, unread, recent] = await Promise.all([
        findlyApi.myPostStats(),
        findlyApi.conversations({ pageSize: 1 }),
        findlyApi.unreadNotificationCount(),
        findlyApi.myPosts({ pageSize: 3 })
      ]);
      this.stats = {
        ...this.stats,
        reports: stats.lostCount + stats.foundCount,
        resolved: stats.resolvedCount,
        conversations: inbox.totalCount,
        unread: unread.count
      };
      this.posts = recent.items.map(post => this.postLine(post));
    }
  }
};

// The conversation is chosen from the inbox, or from ?conversation= after "Message Owner".
const messagesPage = {
  data() {
    return { pollTimer: null, sending: false };
  },
  watch: {
    activeConversation(conversationId) {
      if (conversationId) this.openConversation(conversationId);
    }
  },
  beforeUnmount() {
    clearInterval(this.pollTimer);
  },
  methods: {
    async loadMessages() {
      const items = await fetchAllPages(paging => findlyApi.conversations(paging));
      this.conversations = items.map(conversation => this.conversationLine(conversation));
      const requested = new URLSearchParams(window.location.search).get("conversation");
      if (!this.activeConversation && requested && this.conversations.some(c => c.id === requested)) {
        this.activeConversation = requested;
      } else if (this.activeConversation) {
        this.loadThread(this.activeConversation);
      }
      clearInterval(this.pollTimer);
      // There is no live connection, so new messages are fetched every few seconds.
      this.pollTimer = setInterval(() => this.refreshMessages(), 8000);
    },
    conversationLine(conversation) {
      const name = conversation.otherParticipant.fullName;
      return {
        id: conversation.id,
        postId: conversation.post.id,
        initials: initials(name),
        name, arName: name,
        item: conversation.post.itemName, arItem: conversation.post.itemName,
        time: shortTime(conversation.lastMessage ? conversation.lastMessage.sentAt : conversation.createdAt, this.language),
        unreadCount: conversation.unreadCount
      };
    },
    async openConversation(conversationId) {
      this.clearNotice();
      this.messageDraft = "";
      await this.loadThread(conversationId);
    },
    async loadThread(conversationId) {
      try {
        const page = await findlyApi.messages(conversationId, { pageSize: 50 });
        // The API sends the newest first; the chat shows them oldest first.
        this.threads = { ...this.threads, [conversationId]: page.items.slice().reverse().map(message => this.messageLine(message)) };
        const line = this.conversations.find(c => c.id === conversationId);
        if (line && line.unreadCount > 0) {
          await findlyApi.markConversationRead(conversationId);
          line.unreadCount = 0;
        }
        this.$nextTick(() => {
          const list = document.querySelector(".bubble-list");
          if (list) list.scrollTop = list.scrollHeight;
        });
      } catch (error) {
        this.handleApiError(error, "conversationNotFound");
      }
    },
    messageLine(message) {
      return { id: message.id, text: message.content, arText: null, mine: message.isMine, time: shortTime(message.sentAt, this.language) };
    },
    async refreshMessages() {
      if (document.hidden) return;
      try {
        const items = await fetchAllPages(paging => findlyApi.conversations(paging));
        this.conversations = items.map(conversation => this.conversationLine(conversation));
        if (this.activeConversation) await this.loadThread(this.activeConversation);
      } catch (error) {
        // The next refresh tries again; a refused session is handled there.
        if (error instanceof ApiError && error.status === 401) this.handleApiError(error);
      }
    },
    async sendMessage() {
      const content = this.messageDraft.trim();
      if (!content || !this.activeConversation || this.sending) return;
      this.sending = true;
      this.clearNotice();
      try {
        const message = await findlyApi.sendMessage(this.activeConversation, content);
        const thread = this.threads[this.activeConversation] || [];
        this.threads = { ...this.threads, [this.activeConversation]: [...thread, this.messageLine(message)] };
        this.messageDraft = "";
        this.$nextTick(() => {
          const list = document.querySelector(".bubble-list");
          if (list) list.scrollTop = list.scrollHeight;
        });
      } catch (error) {
        this.handleApiError(error, "messageFailed");
      } finally {
        this.sending = false;
      }
    }
  }
};

const notificationsPage = {
  methods: {
    async loadNotifications() {
      const items = await fetchAllPages(paging => findlyApi.notifications(paging), 4);
      this.notifications = items.map(notification => ({
        id: notification.id,
        icon: notificationIcons[notification.type] || "🔔",
        title: notification.title, arTitle: notification.title,
        body: notification.message, arBody: notification.message,
        time: shortTime(notification.createdAt, this.language),
        read: notification.isRead,
        postId: notification.postId,
        conversationId: notification.conversationId
      }));
    },
    async markRead() {
      this.clearNotice();
      try {
        await findlyApi.markAllNotificationsRead();
        this.notifications.forEach(notification => { notification.read = true; });
        this.showNotice("allRead");
      } catch (error) {
        this.handleApiError(error);
      }
    },
    // Marks the notification as read, then opens the chat or the report it is about.
    async openNotification(notification) {
      try {
        if (!notification.read) await findlyApi.markNotificationRead(notification.id);
      } catch (error) {
        if (this.handleApiError(error)) return;
      }
      if (notification.conversationId) window.location.href = "messages.html?conversation=" + encodeURIComponent(notification.conversationId);
      else if (notification.postId) window.location.href = "post-details.html?id=" + encodeURIComponent(notification.postId);
      else notification.read = true;
    }
  }
};

const profilePage = {
  data() {
    return { savedEmail: "", avatarUrl: null, currentPassword: "", saving: false, avatarBusy: false };
  },
  computed: {
    emailChanged() {
      return this.savedEmail !== "" && this.profile.email.toLowerCase() !== this.savedEmail.toLowerCase();
    }
  },
  methods: {
    async loadProfile() {
      this.showProfile(await findlyApi.profile());
    },
    showProfile(profile) {
      this.profile = { fullName: profile.fullName, email: profile.email, userType: profile.userType, bio: profile.bio || "" };
      this.savedEmail = profile.email;
      this.avatarUrl = profile.avatarUrl ? apiUrl(profile.avatarUrl) : null;
      this.signedInName = profile.fullName;
      this.currentPassword = "";
    },
    chooseAvatar() {
      this.$refs.avatarInput.click();
    },
    // The same checks the API makes, so a wrong file is refused before it is uploaded.
    async uploadAvatar(event) {
      const file = event.target.files[0];
      event.target.value = "";
      if (!file) return;
      this.clearNotice();
      if (!["image/jpeg", "image/png", "image/webp"].includes(file.type)) {
        this.showNotice("avatarType");
        return;
      }
      if (file.size > 5 * 1024 * 1024) {
        this.showNotice("avatarSize");
        return;
      }
      this.avatarBusy = true;
      try {
        const avatar = await findlyApi.uploadAvatar(file);
        this.avatarUrl = apiUrl(avatar.url);
        this.showNotice("avatarUpdated");
      } catch (error) {
        if (error instanceof ApiError && error.hasFieldError("Image")) this.showNotice("avatarUnreadable");
        else this.handleApiError(error);
      } finally {
        this.avatarBusy = false;
      }
    },
    async checkForm() {
      this.clearNotice();
      const p = this.profile;
      if (p.fullName.length < 2 || p.fullName.length > 100 || !/^[^\s@]+@[^\s@]+$/.test(p.email) || p.bio.length > 250) {
        this.showNotice("profileInvalid");
        return;
      }
      if (this.emailChanged && !this.currentPassword) {
        this.showNotice("wrongPassword");
        return;
      }
      this.saving = true;
      try {
        const saved = await findlyApi.updateProfile({
          fullName: p.fullName,
          email: p.email,
          userType: p.userType,
          bio: p.bio || null,
          currentPassword: this.emailChanged ? this.currentPassword : null
        });
        this.showProfile(saved);
        this.showNotice("profileSaved");
      } catch (error) {
        const key = error instanceof ApiError && error.hasFieldError("CurrentPassword") ? "wrongPassword"
          : error instanceof ApiError && error.status === 409 ? "emailTaken"
          : error instanceof ApiError && error.status === 400 ? "profileInvalid" : null;
        if (key) this.showNotice(key);
        else this.handleApiError(error);
      } finally {
        this.saving = false;
      }
    }
  }
};

// The page's switches map to the account's notification settings and are saved as soon as they change.
const settingsPage = {
  data() {
    return { settingsLoaded: false, settingsStatus: "", showPasswords: false };
  },
  watch: {
    preferences: {
      deep: true,
      handler() { if (this.settingsLoaded) this.saveSettings(); }
    }
  },
  methods: {
    async loadSettings() {
      const settings = await findlyApi.settings();
      this.settingsLoaded = false;
      this.preferences = {
        emailNotifications: settings.notifyOnPostUpdate,
        chatNotifications: settings.notifyOnNewMessage,
        matchAlerts: settings.notifyOnSimilarItem
      };
      this.$nextTick(() => { this.settingsLoaded = true; });
    },
    async saveSettings() {
      this.settingsStatus = "";
      try {
        await findlyApi.updateSettings({
          language: this.language === "ar" ? "Arabic" : "English",
          notifyOnNewMessage: this.preferences.chatNotifications,
          notifyOnSimilarItem: this.preferences.matchAlerts,
          notifyOnPostUpdate: this.preferences.emailNotifications
        });
        this.settingsStatus = "settingsSaved";
      } catch (error) {
        if (!this.handleSignedOut(error)) this.settingsStatus = workspaceErrorKey(error);
      }
    },
    async checkPassword() {
      this.clearNotice();
      const pw = this.password;
      const strong = pw.newPassword.length >= 8 && pw.newPassword.length <= 128 &&
        /[a-z]/.test(pw.newPassword) && /[A-Z]/.test(pw.newPassword) && /[0-9]/.test(pw.newPassword);
      if (!pw.current || !strong || pw.newPassword !== pw.confirm) {
        this.showNotice("passwordMismatch");
        return;
      }
      try {
        await findlyApi.changePassword({ currentPassword: pw.current, newPassword: pw.newPassword, confirmNewPassword: pw.confirm });
        this.password = { current: "", newPassword: "", confirm: "" };
        this.showPasswords = false;
        this.showNotice("passwordChanged");
      } catch (error) {
        const key = error instanceof ApiError && error.hasFieldError("CurrentPassword") ? "wrongPassword"
          : error instanceof ApiError && error.status === 400 ? "passwordMismatch" : null;
        if (key) this.showNotice(key);
        else this.handleApiError(error);
      }
    }
  }
};

// Smart Matches: possible matches for one of the user's active reports, scored by the AI service.
const smartMatchesPage = {
  data() {
    // "", "loading", "Ready", "Pending", "Unavailable" or "error".
    return { matchStatus: "", matchTimer: null, matchToken: 0 };
  },
  computed: {
    // Dictionary key prefix for the message shown when there are no match cards.
    matchMessage() {
      if (!this.selectedMatchReport) return "matchesChoose";
      return {
        loading: "matchesLoading", Pending: "matchesPending", Unavailable: "matchesUnavailable", error: "matchesError"
      }[this.matchStatus] || "matchesNone";
    }
  },
  beforeUnmount() {
    clearTimeout(this.matchTimer);
  },
  methods: {
    async loadMatches() {
      clearTimeout(this.matchTimer);
      const postId = this.selectedMatchReport;
      const token = ++this.matchToken;
      this.matchResults = [];
      if (!postId) {
        this.matchStatus = "";
        return;
      }
      this.matchStatus = "loading";
      try {
        const result = await findlyApi.postMatches(postId);
        if (token !== this.matchToken) return;
        this.matchStatus = result.status;
        this.matchResults = result.matches.map(match => ({
          id: match.post.id,
          itemName: match.post.itemName,
          type: match.post.type,
          location: match.post.campusLocation.name,
          imageUrl: match.post.thumbnailUrl ? apiUrl(match.post.thumbnailUrl) : null,
          score: Math.round(match.score * 100)
        }));
        // A new report is analysed in the background; check again shortly.
        if (result.status === "Pending") this.matchTimer = setTimeout(() => this.loadMatches(), 5000);
      } catch (error) {
        if (token !== this.matchToken || this.handleSignedOut(error)) return;
        this.matchStatus = "error";
      }
    }
  }
};
