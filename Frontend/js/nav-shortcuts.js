// Shared navigation shortcuts for signed-in users.
const NavShortcuts = {
  props: ["language", "chatList"],

  data() {
    return {
      allowed: isSignedIn() && !isSignedInAdmin(),
      unreadMessages: null,
      unreadNotifications: null,
      timer: null,
      loading: false
    };
  },

  computed: {
    messageCount() {
      if (Array.isArray(this.chatList)) {
        return this.chatList.reduce((total, chat) => total + chat.unreadCount, 0);
      }
      return this.unreadMessages;
    }
  },

  mounted() {
    if (!this.allowed) return;
    this.loadUnreadCounts();
    this.timer = setInterval(() => this.loadUnreadCounts(), 15000);
  },

  beforeUnmount() {
    clearInterval(this.timer);
  },

  methods: {
    async loadUnreadCounts() {
      if (!isSignedIn() || isSignedInAdmin()) {
        this.allowed = false;
        clearInterval(this.timer);
        return;
      }
      if (document.hidden || this.loading) return;
      this.loading = true;
      try {
        if (!Array.isArray(this.chatList)) {
          const chats = await fetchAllPages(paging => findlyApi.conversations(paging));
          this.unreadMessages = chats.reduce((total, chat) => total + chat.unreadCount, 0);
        }
        const notifications = await findlyApi.unreadNotificationCount();
        this.unreadNotifications = notifications.count;
      } catch (error) {
        this.unreadMessages = null;
        this.unreadNotifications = null;
      } finally {
        this.loading = false;
      }
    }
  },

  template: `
    <div v-if="allowed" class="nav-shortcuts">
      <a class="nav-icon" href="messages.html"
         :title="language === 'ar' ? 'المحادثات' : 'Messages'"
         :aria-label="language === 'ar' ? 'المحادثات' : 'Messages'">
        💬
        <span v-if="messageCount > 0" class="nav-count">{{ messageCount }}</span>
      </a>
      <a class="nav-icon" href="notifications.html"
         :title="language === 'ar' ? 'الإشعارات' : 'Notifications'"
         :aria-label="language === 'ar' ? 'الإشعارات' : 'Notifications'">
        🔔
        <span v-if="unreadNotifications > 0" class="nav-count">{{ unreadNotifications }}</span>
      </a>
    </div>
  `
};
