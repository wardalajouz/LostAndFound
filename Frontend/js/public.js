// Findly public pages: home, browse, lost, found, post details, contact and the information pages.
// Needs language.js, config.js, session.js and api.js to be loaded first.
const categories = ["Electronics", "Bags", "Documents", "Keys", "Accessories", "Clothing", "Books", "Other"];

const words = {
  en: {
    home: "Home",
    mainNavigation: "Main navigation",
    footerNavigation: "Footer links",
    browse: "Browse Items",
    how: "How It Works",
    about: "About Us",
    help: "Help",
    login: "Login",
    signup: "Sign Up",
    logout: "Log Out",
    myDashboard: "My Dashboard",
    contact: "Contact Support",
    footerText: "Yarmouk University lost & found community.",
    privacy: "Privacy",
    terms: "Terms",
    loginRequired: "Login Required",
    loginRequiredText: "Please log in to create a report or message the owner.",
    chatResolved: "This item is already resolved, so a new chat cannot be started.",
    chatUnavailable: "This report is no longer available.",
    ok: "OK",
    cancel: "Cancel",
    campusTag: "YARMOUK UNIVERSITY",
    heroTitle: "Lost something? Let's find it.",
    heroDescription: "One place to search for missing belongings and report items found on campus.",
    search: "Search",
    searchHint: "Search for an item name or description",
    reportLost: "Report Lost Item",
    reportFound: "Report Found Item",
    campusMembers: "Students · Faculty · Staff · Visitors",
    statsTitle: "Findly in Numbers",
    statsDescription: "A snapshot of our lost and found community on campus.",
    totalReports: "Total Reports",
    returnedItems: "Items Returned to Their Owners",
    recentLost: "Recent Lost Items",
    recentFound: "Recent Found Items",
    seeAll: "View All",
    noLiveItems: "No reports yet",
    itemsLater: "New reports will appear here.",
    loading: "Loading…",
    loadFailed: "Could not load items. Check your connection and try again.",
    tryAgain: "Try Again",
    howTitle: "How Findly Works",
    step1: "Search",
    step1Text: "Browse the lost and found reports on campus.",
    step2: "Report",
    step2Text: "After signing in, publish details about a lost or found item.",
    step3: "Connect",
    step3Text: "Talk to the report owner using Findly's private chat.",
    learnMore: "Learn how it works",
    aiTitle: "AI-powered assistance",
    aiText: "Findly suggests item details from your photos, finds reports by meaning in Arabic or English, and tells you when a report that may match yours is posted.",
    explore: "Explore Items",
    browseTitle: "Browse Items",
    lostItems: "Lost Items",
    foundItems: "Found Items",
    browseDescription: "Search and filter Yarmouk University lost and found reports.",
    type: "Report type",
    category: "Category",
    allCategories: "All categories",
    location: "Campus location",
    allLocations: "All locations",
    date: "Date",
    sort: "Sort By",
    newest: "Newest First",
    oldest: "Oldest First",
    apply: "Apply Filters",
    clear: "Clear Filters",
    results: "Results",
    resultsCount: "{count} items",
    noResults: "No items match your search",
    noResultsHint: "Try other filters, or clear them to see every report.",
    previous: "Previous",
    next: "Next",
    pageOf: "Page {page} of {pages}",
    pagination: "Result pages",
    createReport: "Create a Report",
    backBrowse: "Back to Browse",
    itemDetails: "Item Details",
    postNotFound: "Item not found",
    postNotFoundText: "This report may have been removed, or the link is wrong.",
    noPhoto: "No photo",
    photoOf: "Photo {number} of {item}",
    showPhoto: "Show photo {number}",
    color: "Color",
    brand: "Brand",
    description: "Description",
    locationDetails: "Location details",
    handedToSecurity: "Handed to campus security",
    securityOffice: "Security office",
    handoverTime: "Handed over",
    pickupInstructions: "Pickup instructions",
    yes: "Yes",
    postedBy: "Posted by",
    active: "Active",
    resolved: "Resolved",
    messageOwner: "Message Owner",
    aboutTitle: "About Findly",
    aboutLead: "Findly helps the Yarmouk University community reconnect with their belongings.",
    ourMission: "Our Mission",
    ourMissionText: "Make it easier to report lost and found items and find the right person, without showing private contact details.",
    ourCommunity: "Our Community",
    ourCommunityText: "Designed for students, faculty, staff and visitors at Yarmouk University.",
    readyToStart: "Ready to get started?",
    howLead: "Three simple steps to use Findly.",
    helpTitle: "Help & Support",
    helpLead: "Find answers or contact the Findly support team.",
    commonQuestions: "Common Questions",
    faqHelpText: "Read answers about posting, browsing and contacting people.",
    viewFaq: "View FAQ",
    contactHelpText: "Need more help? Open the support contact form.",
    needAccount: "Want to report an item?",
    faqTitle: "Frequently Asked Questions",
    faqLead: "Helpful answers about Findly.",
    searchFaq: "Search questions",
    noFaq: "No matching questions found.",
    stillQuestions: "Still have questions?",
    contactTitle: "Contact Support",
    contactLead: "Send a question or report a problem. The support team replies by email.",
    fullName: "Full Name",
    email: "Email",
    subject: "Subject",
    message: "Message",
    send: "Send Message",
    contactInvalid: "Please complete every field: name 2–100 characters, a valid email, subject 3–150 characters and message 10–4000 characters.",
    contactNameRequired: "Please enter your full name.",
    contactNameLength: "Full name must be 2–100 characters.",
    contactEmailRequired: "Please enter your email address.",
    contactEmailInvalid: "Please enter a valid email address (up to 256 characters).",
    contactSubjectRequired: "Please enter a subject.",
    contactSubjectLength: "Subject must be 3–150 characters.",
    contactMessageRequired: "Please enter a message.",
    contactMessageLength: "Message must be 10–4000 characters.",
    contactSent: "Thank you. Your message was sent to the Findly support team.",
    networkError: "Could not reach Findly. Check your connection and try again.",
    tooManyRequests: "Too many messages. Try again in {minutes} min.",
    unexpectedError: "Something went wrong. Please try again.",
    all: "All",
    lost: "Lost",
    found: "Found"
  },
  ar: {
    home: "الرئيسية",
    mainNavigation: "القائمة الرئيسية",
    footerNavigation: "روابط التذييل",
    browse: "تصفح الأغراض",
    how: "كيف يعمل",
    about: "من نحن",
    help: "المساعدة",
    login: "تسجيل الدخول",
    signup: "إنشاء حساب",
    logout: "تسجيل الخروج",
    myDashboard: "لوحتي",
    contact: "تواصل مع الدعم",
    footerText: "مجتمع المفقودات والموجودات في جامعة اليرموك.",
    privacy: "الخصوصية",
    terms: "الشروط",
    loginRequired: "تسجيل الدخول مطلوب",
    loginRequiredText: "يرجى تسجيل الدخول لإنشاء بلاغ أو مراسلة صاحب المنشور.",
    chatResolved: "تم حل هذا البلاغ، لذلك لا يمكن بدء محادثة جديدة.",
    chatUnavailable: "هذا البلاغ لم يعد متاحاً.",
    ok: "حسناً",
    cancel: "إلغاء",
    campusTag: "جامعة اليرموك",
    heroTitle: "ضاع منك غرض؟ خلينا نلاقيه.",
    heroDescription: "مكان واحد للبحث عن المفقودات والإبلاغ عن الأغراض التي تم العثور عليها داخل الجامعة.",
    search: "بحث",
    searchHint: "ابحثي باسم الغرض أو وصفه",
    reportLost: "الإبلاغ عن غرض مفقود",
    reportFound: "الإبلاغ عن غرض موجود",
    campusMembers: "طلبة · هيئة تدريس · موظفون · زوار",
    statsTitle: "فايندلي بالأرقام",
    statsDescription: "لمحة عن نشاط مجتمع المفقودات والموجودات داخل الجامعة.",
    totalReports: "إجمالي البلاغات",
    returnedItems: "أغراض عادت لأصحابها",
    recentLost: "أحدث المفقودات",
    recentFound: "أحدث الموجودات",
    seeAll: "عرض الكل",
    noLiveItems: "لا توجد بلاغات بعد",
    itemsLater: "ستظهر البلاغات الجديدة هنا.",
    loading: "جارٍ التحميل…",
    loadFailed: "تعذر تحميل الأغراض. تحقق من اتصالك وحاول مرة أخرى.",
    tryAgain: "حاول مرة أخرى",
    howTitle: "كيف يعمل فايندلي؟",
    step1: "ابحث",
    step1Text: "تصفح بلاغات المفقودات والموجودات داخل الجامعة.",
    step2: "بلّغ",
    step2Text: "بعد تسجيل الدخول، أنشئ بلاغاً عن غرض مفقود أو موجود.",
    step3: "تواصل",
    step3Text: "تواصل مع صاحب المنشور عبر المحادثة الخاصة داخل فايندلي.",
    learnMore: "اعرف المزيد",
    aiTitle: "مساعدة بالذكاء الاصطناعي",
    aiText: "يقترح فايندلي تفاصيل الغرض من صورتك، ويبحث بالمعنى بالعربي أو الإنجليزي، ويخبرك عند نشر بلاغ قد يطابق بلاغك.",
    explore: "استعرض الأغراض",
    browseTitle: "تصفح الأغراض",
    lostItems: "المفقودات",
    foundItems: "الموجودات",
    browseDescription: "البحث والفلترة في بلاغات المفقودات والموجودات في جامعة اليرموك.",
    type: "نوع البلاغ",
    category: "التصنيف",
    allCategories: "كل التصنيفات",
    location: "الموقع في الجامعة",
    allLocations: "كل المواقع",
    date: "التاريخ",
    sort: "الترتيب",
    newest: "الأحدث أولاً",
    oldest: "الأقدم أولاً",
    apply: "تطبيق الفلاتر",
    clear: "مسح الفلاتر",
    results: "النتائج",
    resultsCount: "عدد الأغراض: {count}",
    noResults: "لا توجد أغراض مطابقة لبحثك",
    noResultsHint: "جرّب فلاتر أخرى، أو امسح الفلاتر لعرض كل البلاغات.",
    previous: "السابق",
    next: "التالي",
    pageOf: "صفحة {page} من {pages}",
    pagination: "صفحات النتائج",
    createReport: "إنشاء بلاغ",
    backBrowse: "العودة للتصفح",
    itemDetails: "تفاصيل الغرض",
    postNotFound: "الغرض غير موجود",
    postNotFoundText: "ربما تم حذف هذا البلاغ، أو أن الرابط غير صحيح.",
    noPhoto: "لا توجد صورة",
    photoOf: "الصورة {number} من {item}",
    showPhoto: "عرض الصورة {number}",
    color: "اللون",
    brand: "العلامة التجارية",
    description: "الوصف",
    locationDetails: "تفاصيل الموقع",
    handedToSecurity: "تم تسليمه لأمن الجامعة",
    securityOffice: "مكتب الأمن",
    handoverTime: "وقت التسليم",
    pickupInstructions: "تعليمات الاستلام",
    yes: "نعم",
    postedBy: "نشره",
    active: "نشط",
    resolved: "تم حله",
    messageOwner: "راسل صاحب المنشور",
    aboutTitle: "عن فايندلي",
    aboutLead: "يساعد فايندلي مجتمع جامعة اليرموك في العثور على أغراضهم.",
    ourMission: "رسالتنا",
    ourMissionText: "تسهيل الإبلاغ عن المفقودات والموجودات والتواصل من غير إظهار بيانات الاتصال الخاصة.",
    ourCommunity: "مجتمعنا",
    ourCommunityText: "صُمّم لطلبة جامعة اليرموك وأعضاء هيئة التدريس والموظفين والزوار.",
    readyToStart: "جاهزة للبدء؟",
    howLead: "ثلاث خطوات بسيطة لاستخدام فايندلي.",
    helpTitle: "المساعدة والدعم",
    helpLead: "اعرف الإجابات أو تواصل مع فريق الدعم.",
    commonQuestions: "أسئلة شائعة",
    faqHelpText: "إجابات عن البلاغات والتصفح والتواصل.",
    viewFaq: "عرض الأسئلة الشائعة",
    contactHelpText: "تحتاج مساعدة إضافية؟ افتح نموذج التواصل مع الدعم.",
    needAccount: "بدك تبلغ عن غرض؟",
    faqTitle: "الأسئلة الشائعة",
    faqLead: "إجابات مفيدة عن فايندلي.",
    searchFaq: "ابحث في الأسئلة",
    noFaq: "لا توجد أسئلة مطابقة.",
    stillQuestions: "عندك أسئلة أخرى؟",
    contactTitle: "تواصل مع الدعم",
    contactLead: "أرسل سؤالاً أو أبلغ عن مشكلة، وسيرد فريق الدعم عبر البريد الإلكتروني.",
    fullName: "الاسم الكامل",
    email: "البريد الإلكتروني",
    subject: "الموضوع",
    message: "الرسالة",
    send: "إرسال",
    contactInvalid: "يرجى إكمال جميع الحقول: الاسم من 2 إلى 100 حرف، وبريد إلكتروني صحيح، والموضوع من 3 إلى 150 حرفاً، والرسالة من 10 إلى 4000 حرف.",
    contactNameRequired: "يرجى إدخال الاسم الكامل.",
    contactNameLength: "يجب أن يكون الاسم الكامل من 2 إلى 100 حرف.",
    contactEmailRequired: "يرجى إدخال البريد الإلكتروني.",
    contactEmailInvalid: "يرجى إدخال بريد إلكتروني صحيح (بحد أقصى 256 حرفاً).",
    contactSubjectRequired: "يرجى إدخال الموضوع.",
    contactSubjectLength: "يجب أن يكون الموضوع من 3 إلى 150 حرفاً.",
    contactMessageRequired: "يرجى إدخال الرسالة.",
    contactMessageLength: "يجب أن تكون الرسالة من 10 إلى 4000 حرف.",
    contactSent: "شكراً لك. تم إرسال رسالتك إلى فريق دعم فايندلي.",
    networkError: "تعذر الاتصال بفايندلي. تحقق من اتصالك وحاول مرة أخرى.",
    tooManyRequests: "رسائل كثيرة. حاول مرة أخرى بعد {minutes} دقيقة.",
    unexpectedError: "حدث خطأ ما. يرجى المحاولة مرة أخرى.",
    all: "الكل",
    lost: "مفقود",
    found: "موجود"
  }
};

const faqItems = {
  en: [
    { question: "Can I browse without an account?", answer: "Yes. Guests can browse, search and open public item details." },
    { question: "Do I need a university email to register?", answer: "No. A personal email is allowed." },
    { question: "Is a photo required for every report?", answer: "A Found report needs at least one photo. A Lost report can be submitted without one." },
    { question: "How do I contact another user?", answer: "Registered users can use the private item-related chat. Contact details are not displayed." },
    { question: "Can I hand a found item to security?", answer: "Yes. Found reports include a Handed to Security option." }
  ],
  ar: [
    { question: "بقدر أتصفح بدون حساب؟", answer: "نعم، الضيف يقدر يتصفح ويبحث ويشوف تفاصيل البلاغات العامة." },
    { question: "لازم إيميل الجامعة للتسجيل؟", answer: "لا، مسموح استخدام البريد الإلكتروني الشخصي." },
    { question: "الصورة مطلوبة لكل بلاغ؟", answer: "البلاغ عن غرض موجود يحتاج صورة واحدة على الأقل، أما بلاغ المفقود فالصورة اختيارية." },
    { question: "كيف أتواصل مع مستخدم آخر؟", answer: "المستخدم المسجل بقدر يتواصل عبر المحادثة الخاصة المرتبطة بالغرض، بدون إظهار معلومات الاتصال." },
    { question: "بقدر أسلّم الغرض الموجود للأمن؟", answer: "نعم، بلاغات الموجودات تتضمن خيار تم تسليمه للأمن." }
  ]
};

const arabicCategories = {
  Electronics: "إلكترونيات", Bags: "حقائب", Documents: "مستندات",
  Keys: "مفاتيح", Accessories: "إكسسوارات", Clothing: "ملابس",
  Books: "كتب", Other: "أخرى"
};

function categoryLabel(category, language) {
  return language === "ar" ? arabicCategories[category] : category;
}

// dateOccurred is a calendar day ("2026-11-20"), so it is shown as that day in every time zone.
function formatDay(day, language) {
  return new Intl.DateTimeFormat(language === "ar" ? "ar-JO" : "en-GB", { dateStyle: "medium", timeZone: "UTC" })
    .format(new Date(day + "T00:00:00Z"));
}

// Handover times come as "14:30:00"; only hours and minutes are shown.
function formatTime(time) {
  return time.slice(0, 5);
}

function postLink(postId) {
  return "post-details.html?id=" + encodeURIComponent(postId);
}

const homeListSize = 4;
const browsePageSize = 12;
const postIdPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

// One item card, used by the home and browse pages.
const PostCard = {
  props: {
    post: { type: Object, required: true },
    t: { type: Object, required: true },
    language: { type: String, required: true }
  },
  methods: { apiUrl, categoryLabel, formatDay, postLink },
  template: `
    <a class="post-card" :href="postLink(post.id)">
      <img v-if="post.thumbnailUrl" class="post-thumb" :src="apiUrl(post.thumbnailUrl)" alt="" loading="lazy">
      <div v-else class="post-thumb post-thumb-empty" aria-hidden="true">📷</div>
      <div class="post-card-body">
        <div class="post-tags">
          <span class="type-badge" :class="post.type === 'Lost' ? 'lost' : 'found'">{{ t[post.type.toLowerCase()] }}</span>
        </div>
        <h3>{{ post.itemName }}</h3>
        <p>{{ post.shortDescription }}</p>
        <p class="post-meta">{{ categoryLabel(post.category, language) }} · {{ post.campusLocation.name }} · {{ formatDay(post.dateOccurred, language) }}</p>
      </div>
    </a>`
};

Vue.createApp({
  components: { PostCard, NavShortcuts },
  data() {
    return {
      page: document.body.dataset.page,
      language: getLanguage(),
      signedIn: isSignedIn(),
      // null, "login", or a dictionary key of a message about "Message Owner".
      dialog: null,
      returnPage: currentPage(),
      searchText: "",
      typeFilter: "All",
      categoryFilter: "All",
      campusLocationId: "",
      dateFilter: "",
      sortFilter: "newest",
      categories,
      locations: [],
      // "loading", "ready", "error" or "notFound"; describes the page's main data.
      loadState: "loading",
      latestLoad: 0,
      // Filled from the API; null until loaded.
      stats: { totalReports: null, returnedItems: null },
      recentLost: [],
      recentFound: [],
      results: { items: [], page: 1, totalCount: 0 },
      post: null,
      selectedImage: 0,
      startingChat: false,
      faqSearch: "",
      openFaq: -1,
      contactForm: { fullName: "", email: "", subject: "", message: "" },
      contactBusy: false,
      // Dictionary keys, so the messages follow a language change.
      contactError: "",
      contactFieldErrors: {},
      contactNotice: "",
      contactRetryMinutes: 1
    };
  },
  computed: {
    t() { return words[this.language]; },
    isBrowse() { return ["browse", "lost", "found"].includes(this.page); },
    filteredFaqs() {
      const search = this.faqSearch.toLowerCase();
      return faqItems[this.language].filter(faq => faq.question.toLowerCase().includes(search));
    },
    totalPages() { return Math.max(1, Math.ceil(this.results.totalCount / browsePageSize)); },
    // The page to come back to after signing in from the "Login Required" window.
    loginLink() { return loginPageFor(this.returnPage); },
    registerLink() { return "register.html?returnTo=" + encodeURIComponent(this.returnPage); },
    isOwnPost() { return this.signedIn && this.post !== null && this.post.publisher.id === getSignedInUserId(); },
    contactErrorText() {
      return this.contactError ? fillText(this.t[this.contactError], { minutes: this.contactRetryMinutes }) : "";
    }
  },
  mounted() {
    this.updatePageLanguage();
    const params = new URLSearchParams(window.location.search);
    this.searchText = params.get("search") || "";
    this.typeFilter = this.page === "lost" ? "Lost" : this.page === "found" ? "Found" : (params.get("type") || "All");
    this.loadPageData();
  },
  methods: {
    apiUrl,
    updatePageLanguage() {
      saveLanguage(this.language);
      const titles = {
        home: "home", browse: "browseTitle", lost: "lostItems",
        found: "foundItems", "post-details": "itemDetails",
        about: "aboutTitle", help: "helpTitle", faq: "faqTitle",
        "how-it-works": "howTitle", contact: "contactTitle"
      };
      document.title = this.t[titles[this.page]] + " | Findly";
    },
    toggleLanguage() {
      this.language = this.language === "en" ? "ar" : "en";
      this.updatePageLanguage();
      this.openFaq = -1;
      // Campus location names come from the API in the chosen language.
      this.loadPageData();
    },
    loadPageData() {
      if (this.page === "home") {
        this.loadStats();
        return this.load(this.loadRecentPosts);
      }
      if (this.isBrowse) {
        this.loadLocations();
        return this.load(() => this.loadResults(this.results.page));
      }
      if (this.page === "post-details") return this.load(this.loadPost);
    },
    // Runs a load, keeping only the newest one's result when several overlap.
    async load(loader) {
      const loadNumber = ++this.latestLoad;
      this.loadState = "loading";
      try {
        const apply = await loader();
        if (loadNumber !== this.latestLoad) return;
        apply();
        this.loadState = "ready";
      } catch (error) {
        if (loadNumber !== this.latestLoad) return;
        this.loadState = error instanceof ApiError && error.status === 404 ? "notFound" : "error";
      }
    },
    async loadRecentPosts() {
      const [lost, found] = await Promise.all([
        findlyApi.browsePosts({ type: "Lost", pageSize: homeListSize }),
        findlyApi.browsePosts({ type: "Found", pageSize: homeListSize })
      ]);
      return () => {
        this.recentLost = lost.items;
        this.recentFound = found.items;
      };
    },
    async loadResults(page) {
      const results = await findlyApi.browsePosts({
        search: this.searchText,
        type: this.typeFilter === "All" ? "" : this.typeFilter,
        category: this.categoryFilter === "All" ? "" : this.categoryFilter,
        campusLocationId: this.campusLocationId,
        date: this.dateFilter,
        sort: this.sortFilter === "oldest" ? "Oldest" : "Newest",
        page,
        pageSize: browsePageSize
      });
      return () => { this.results = results; };
    },
    async loadPost() {
      const id = new URLSearchParams(window.location.search).get("id") || "";
      if (!postIdPattern.test(id)) throw new ApiError(404, null, null);
      const post = await findlyApi.getPost(id);
      return () => {
        this.post = post;
        this.selectedImage = 0;
        document.title = post.itemName + " | Findly";
      };
    },
    async loadStats() {
      try {
        this.stats = await findlyApi.publicStats();
      } catch (error) {
        // The numbers stay as "—"; the rest of the page still works.
      }
    },
    formatCount(count) {
      return count === null ? "—" : new Intl.NumberFormat(this.language === "ar" ? "ar-JO" : "en-GB").format(count);
    },
    formatTime,
    async loadLocations() {
      try {
        this.locations = await findlyApi.campusLocations();
      } catch (error) {
        // The filter still works without locations; only "All locations" is offered.
        this.locations = [];
      }
    },
    showPage(page) {
      this.load(() => this.loadResults(page));
      window.scrollTo(0, 0);
    },
    fill: fillText,
    logOut() {
      clearSession();
      this.signedIn = false;
    },
    // Reporting and chatting need an account; guests are asked to sign in first and come back here.
    openSignedInPage(page) {
      if (this.signedIn) {
        window.location.href = page;
        return;
      }
      this.returnPage = page;
      this.dialog = "login";
    },
    // Opens the chat about this post, starting it if needed.
    async messageOwner() {
      if (!isSignedIn()) {
        this.signedIn = false;
        this.returnPage = currentPage();
        this.dialog = "login";
        return;
      }
      this.startingChat = true;
      try {
        const conversation = await findlyApi.startConversation(this.post.id);
        window.location.href = "messages.html?conversation=" + encodeURIComponent(conversation.id);
      } catch (error) {
        if (error instanceof ApiError && error.status === 401) {
          this.signedIn = false;
          this.dialog = "login";
        } else {
          this.dialog = !(error instanceof ApiError) || error.status >= 500 || error.status === 429 ? "unexpectedError"
            : error.status === 0 ? "networkError"
            : error.status === 409 ? "chatResolved" : "chatUnavailable";
        }
      } finally {
        this.startingChat = false;
      }
    },
    openBrowse() {
      const query = new URLSearchParams();
      if (this.searchText) query.set("search", this.searchText);
      window.location.href = "browse.html" + (query.toString() ? "?" + query.toString() : "");
    },
    kindLabel(kind) { return this.t[kind.toLowerCase()]; },
    categoryLabel(category) { return categoryLabel(category, this.language); },
    formatDay(day) { return formatDay(day, this.language); },
    applyFilters() { this.showPage(1); },
    clearFilters() {
      this.searchText = "";
      this.typeFilter = this.page === "lost" ? "Lost" : this.page === "found" ? "Found" : "All";
      this.categoryFilter = "All";
      this.campusLocationId = "";
      this.dateFilter = "";
      this.sortFilter = "newest";
      this.showPage(1);
    },
    contactFieldError(field) {
      const value = this.contactForm[field].trim();
      if (field === "fullName") {
        if (!value) return "contactNameRequired";
        if (value.length < 2 || value.length > 100) return "contactNameLength";
      } else if (field === "email") {
        if (!value) return "contactEmailRequired";
        if (value.length > 256 || !/^[^\s@]+@[^\s@]+$/.test(value) ||
          this.$refs.contactEmail?.validity.typeMismatch) return "contactEmailInvalid";
      } else if (field === "subject") {
        if (!value) return "contactSubjectRequired";
        if (value.length < 3 || value.length > 150) return "contactSubjectLength";
      } else if (field === "message") {
        if (!value) return "contactMessageRequired";
        if (value.length < 10 || value.length > 4000) return "contactMessageLength";
      }
      return "";
    },
    contactFieldChanged(field) {
      // Once a field has an error, clear/update only that field as the user edits it.
      if (this.contactFieldErrors[field]) {
        const error = this.contactFieldError(field);
        if (error) this.contactFieldErrors[field] = error;
        else delete this.contactFieldErrors[field];
      }
      this.contactNotice = "";
    },
    async checkContact() {
      if (this.contactBusy) return;
      this.contactError = "";
      this.contactNotice = "";
      this.contactFieldErrors = {};
      for (const field of ["fullName", "email", "subject", "message"]) {
        const error = this.contactFieldError(field);
        if (error) this.contactFieldErrors[field] = error;
      }
      if (Object.keys(this.contactFieldErrors).length) return;
      this.contactBusy = true;
      try {
        await findlyApi.createSupportTicket({ ...this.contactForm });
        this.contactForm = { fullName: "", email: "", subject: "", message: "" };
        this.contactNotice = "contactSent";
      } catch (error) {
        // Map server-side field errors too; other errors remain form-level notices.
        if (error instanceof ApiError && error.status === 400) {
          const fieldKeys = {
            fullName: "contactNameLength", email: "contactEmailInvalid",
            subject: "contactSubjectLength", message: "contactMessageLength"
          };
          for (const field of Object.keys(fieldKeys)) {
            if (Object.keys(error.errors).some(key => key.toLowerCase() === field.toLowerCase())) {
              this.contactFieldErrors[field] = this.contactFieldError(field) || fieldKeys[field];
            }
          }
        }
        if (!Object.keys(this.contactFieldErrors).length) {
          this.contactError = commonErrorKey(error) || "unexpectedError";
        }
        // The API always sends Retry-After with 429; 10 minutes is the support limit window, used only if it is missing.
        this.contactRetryMinutes = Math.max(1, Math.ceil((error.retryAfterSeconds || 600) / 60));
      } finally {
        this.contactBusy = false;
      }
    }
  }
}).mount("#app");
