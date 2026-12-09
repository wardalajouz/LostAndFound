// Security admin pages: dashboard, posts, users, resolved cases, handovers and statistics.
// Each page is a Vue mixin used by workspace.js. The API only answers these requests for admin accounts.

function shortId(fullId) {
  return fullId.slice(0, 8).toUpperCase();
}

const adminDashboardPage = {
  methods: {
    async loadAdminDashboard() {
      const [stats, unread, recent] = await Promise.all([
        findlyApi.adminStats(),
        findlyApi.unreadNotificationCount(),
        findlyApi.adminPosts({ pageSize: 4 })
      ]);
      this.stats = {
        ...this.stats,
        reports: stats.lostCount + stats.foundCount,
        resolved: stats.resolvedCount,
        conversations: stats.conversationCount,
        unread: unread.count
      };
      this.posts = recent.items.map(post => this.adminPostLine(post));
    }
  }
};

// Searching and filtering run on the server, so the table shows every matching post.
const adminPostsPage = {
  data() {
    return { filterTimer: null };
  },
  watch: {
    adminSearch() { if (this.page === "admin-posts") this.reloadSoon(); },
    adminType() { if (this.page === "admin-posts") this.loadPage(); },
    adminStatus() { if (this.page === "admin-posts") this.loadPage(); }
  },
  methods: {
    reloadSoon() {
      clearTimeout(this.filterTimer);
      this.filterTimer = setTimeout(() => this.loadPage(), 300);
    },
    async loadAdminPosts() {
      const token = this.loadToken;
      const items = await fetchAllPages(paging => findlyApi.adminPosts({
        ...paging,
        search: this.adminSearch,
        type: this.adminType === "All" ? "" : this.adminType,
        visibility: this.adminStatus === "All" ? "" : this.adminStatus
      }));
      if (token === this.loadToken) this.posts = items.map(post => this.adminPostLine(post));
    },
    adminPostLine(post) {
      return {
        id: shortId(post.id),
        postId: post.id,
        name: post.itemName, arName: post.itemName,
        location: post.campusLocation.name,
        type: this.t[post.type.toLowerCase()],
        visibility: post.visibility,
        status: this.t[post.visibility.toLowerCase()]
      };
    },
    async changeVisibility(post, visibility, reason) {
      await findlyApi.setPostVisibility(post.postId, visibility, reason);
      await this.loadPage();
    }
  }
};

const adminUsersPage = {
  watch: {
    adminSearch() { if (this.page === "admin-users") this.reloadSoon(); },
    userFilter() { if (this.page === "admin-users") this.loadPage(); }
  },
  methods: {
    async loadAdminUsers() {
      const token = this.loadToken;
      const items = await fetchAllPages(paging => findlyApi.adminUsers({
        ...paging,
        search: this.adminSearch,
        userType: this.userFilter === "All" ? "" : this.userFilter
      }));
      if (token !== this.loadToken) return;
      this.users = items.map(user => ({
        id: user.id,
        name: user.fullName, arName: user.fullName,
        email: user.email,
        // The page's "role" column shows the user type (Student, Faculty, Staff or Visitor).
        role: user.userType,
        status: user.status
      }));
    },
    async requestUserStatusChange() {
      const user = this.selectedUser;
      if (!user) return;
      this.userManageNotice = "";
      if (this.userManageReason.trim().length < 3) {
        this.userManageError = this.t.actionReasonRequired;
        return;
      }
      this.userManageError = "";
      this.busy = true;
      try {
        await findlyApi.setAccountStatus(user.id, user.status === "Active" ? "Disabled" : "Active", this.userManageReason.trim());
        this.userManageReason = "";
        await this.loadAdminUsers();
        this.userManageNotice = this.t.accountUpdated;
      } catch (error) {
        if (this.handleSignedOut(error)) return;
        this.userManageError = error instanceof ApiError && error.status === 409 ? this.t.adminCannotChange
          : this.t[workspaceErrorKey(error)];
      } finally {
        this.busy = false;
      }
    }
  }
};

const adminCasesPage = {
  methods: {
    async loadAdminCases() {
      const items = await fetchAllPages(paging => findlyApi.adminPosts({ ...paging, status: "Resolved" }));
      this.cases = items.map(post => ({
        id: shortId(post.id),
        name: post.itemName, arName: post.itemName,
        location: post.campusLocation.name,
        date: post.resolvedAt
          ? new Intl.DateTimeFormat(this.language === "ar" ? "ar-JO" : "en-GB", {
              dateStyle: "medium",
              timeStyle: "short",
              hourCycle: "h23"
            }).format(new Date(post.resolvedAt))
          : this.t.notRecorded
      }));
    }
  }
};

const adminHandoversPage = {
  methods: {
    async loadAdminHandovers() {
      const items = await fetchAllPages(paging => findlyApi.adminPosts({ ...paging, handedToSecurity: true }));
      // Posts handed over before the handover form existed have no office, date or time.
      this.handovers = items.map(post => {
        const handover = post.handover;
        const pickup = handover && handover.pickupInstructions ? handover.pickupInstructions : "—";
        return {
          id: post.id,
          name: post.itemName, arName: post.itemName,
          office: handover ? handover.office : this.t.notRecorded,
          date: handover ? this.formatDay(handover.date) : "—",
          time: handover ? handover.time.slice(0, 5) : "—",
          pickup, arPickup: pickup
        };
      });
      if (!this.handovers.some(h => h.id === this.selectedHandover)) this.selectedHandover = null;
    }
  }
};

const adminStatsPage = {
  methods: {
    async loadAdminStats() {
      const stats = await findlyApi.adminStats();
      const total = stats.lostCount + stats.foundCount;
      this.stats = {
        ...this.stats,
        reports: total,
        returned: stats.resolvedCount,
        handovers: stats.handedToSecurityCount,
        users: stats.userCount
      };
      // Share of all reports in each category, as whole percentages.
      this.bars = total === 0 ? [] : stats.byCategory.map(row => ({
        label: this.t.categoryLabels[row.category],
        value: Math.round(((row.lostCount + row.foundCount) / total) * 100)
      }));
    }
  }
};
