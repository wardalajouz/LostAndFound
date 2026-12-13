// Findly report pages: create lost report, create found report, edit report and My Items.
// Needs language.js, config.js, session.js and api.js to be loaded first.
const reportCategories = ["Electronics", "Bags", "Documents", "Keys", "Accessories", "Clothing", "Books", "Other"];

// The same limits the API checks.
const photoLimits = Object.freeze({ maxCount: 5, maxBytes: 5 * 1024 * 1024, types: ["image/jpeg", "image/png", "image/webp"] });

const reportWords = {
  en: {
    mainNavigation: "Main navigation", footerNavigation: "Footer links",
    home: "Home", browse: "Browse Items", login: "Login", logout: "Log Out", myDashboard: "My Dashboard",
    help: "Help", footerText: "Yarmouk University lost & found community.",
    myItems: "My Items", createLost: "Report Lost Item", createFound: "Report Found Item",
    createLostTitle: "Create Lost Report", createLostLead: "Describe what you lost at Yarmouk University.",
    createFoundTitle: "Create Found Report", createFoundLead: "Describe an item you found at Yarmouk University.",
    editTitle: "Edit Report", editLead: "Update the details of your report.",
    myItemsTitle: "My Items", myItemsLead: "Manage your lost and found reports.",
    campusTag: "YARMOUK UNIVERSITY",
    itemName: "Item Name", itemNameHint: "e.g. Black wallet", category: "Category", chooseCategory: "Select a category",
    color: "Color", colorHint: "e.g. Black", brand: "Brand (optional)", brandHint: "e.g. Samsung",
    campusLocation: "Campus Location", chooseLocation: "Select a location",
    dateOccurred: "Date Lost / Found", additionalLocationDetails: "More Location Details (optional)",
    additionalLocationHint: "Building, room or nearby landmark", description: "Description",
    descriptionHint: "Describe the item clearly", descriptionLength: "At least 10 characters; maximum 2000.",
    photos: "Item Photos", foundPhotoNote: "Required for Found reports: 1–5 JPG, PNG or WebP images, max 5 MB each.",
    lostPhotoNote: "Optional for Lost reports: up to 5 JPG, PNG or WebP images, max 5 MB each.",
    photoPreview: "Selected image preview", savedPhoto: "Saved photo", remove: "Remove",
    handedToSecurity: "Handed to Security", securityOffice: "Security Office / Desk",
    securityOfficeHint: "Which campus security office received the item?",
    handoverDate: "Handover Date", handoverTime: "Handover Time",
    pickupInstructions: "Public Pickup Instructions (optional)", verificationDetails: "Private Verification Details (optional)",
    privateVerification: "Keep identifying details private. This field is not shown publicly.",
    publishReport: "Publish Report", saveChanges: "Save Changes", resetForm: "Clear Form",
    generateDescription: "Generate Description", generatingDescription: "Generating…",
    aiDescribeNeedsPhoto: "Add a photo below, and AI can suggest the details for you. You can also write them yourself.",
    aiDescribeReady: "AI suggests details from the first new photo. Check every field before publishing.",
    aiSuggestionAdded: "AI suggestion added. Check and edit the details before publishing.",
    aiUnavailable: "The AI description is not available right now. Try again or write the description yourself.",
    missingItemName: "Please enter the item name.",
    invalidItemName: "Item name must be between 2 and 100 characters.",
    missingCategory: "Please select a category.",
    missingColor: "Please enter the item color.",
    missingDescription: "Please enter a description.",
    invalidDescription: "Description must be between 10 and 2000 characters.",
    missingLocation: "Choose the campus location.",
    missingHandover: "When Handed to Security is selected, enter the security office, handover date and handover time.",
    invalidHandoverDate: "The handover cannot be in the future or before the date the item was found.",
    missingDate: "Choose a valid date that is not in the future.", missingPhoto: "Found reports require at least one photo.",
    photoLimit: "Choose at most five images.", photoType: "Only JPG, PNG and WebP images are accepted.",
    photoSize: "Each image must be 5 MB or smaller.",
    photoUnreadable: "One of the photos could not be read. Use JPG, PNG or WebP images up to 5 MB.",
    uploadFailed: "The photos could not be uploaded, so the report was not published. Please try again.",
    photoUpdateFailed: "Your changes were saved, but the photos could not be updated. Please try again.",
    changesSaved: "Your changes were saved.",
    resolvedNoEdit: "Resolved reports cannot be edited.",
    reportNotFound: "This report was not found.",
    search: "Search My Items", searchHint: "Search by item name", sort: "Sort", newest: "Newest First", oldest: "Oldest First",
    filterType: "Report type", filterStatus: "Report status", all: "All", lost: "Lost", found: "Found",
    active: "Active", resolved: "Resolved", noOwnReports: "No reports yet",
    noOwnReportsText: "Reports you create will appear here.",
    noMatchingReports: "No reports match your search", noMatchingReportsText: "Try another search or filter.",
    viewDetails: "View Details", edit: "Edit", markResolved: "Mark as Resolved", delete: "Delete",
    deleteTitle: "Delete Report?", deleteText: "Are you sure you want to delete this report? It will be removed from Findly.",
    resolveTitle: "Mark Report as Resolved?", resolveText: "The report will be marked as resolved and removed from browsing. It cannot be edited afterwards.",
    cancel: "Cancel", loading: "Loading…", loadFailed: "Could not load your reports. Check your connection and try again.", tryAgain: "Try Again",
    networkError: "Could not reach Findly. Check your connection and try again.",
    tooManyRequests: "Too many requests. Try again in a minute.",
    unexpectedError: "Something went wrong. Please try again.",
    categoryLabels: { Electronics: "Electronics", Bags: "Bags", Documents: "Documents", Keys: "Keys", Accessories: "Accessories", Clothing: "Clothing", Books: "Books", Other: "Other" }
  },
  ar: {
    mainNavigation: "القائمة الرئيسية", footerNavigation: "روابط التذييل",
    home: "الرئيسية", browse: "تصفح الأغراض", login: "تسجيل الدخول", logout: "تسجيل الخروج", myDashboard: "لوحتي",
    help: "المساعدة", footerText: "مجتمع المفقودات والموجودات في جامعة اليرموك.",
    myItems: "بلاغاتي", createLost: "بلاغ عن غرض مفقود", createFound: "بلاغ عن غرض موجود",
    createLostTitle: "إنشاء بلاغ مفقود", createLostLead: "اكتبي وصف الغرض الذي فقدتيه في جامعة اليرموك.",
    createFoundTitle: "إنشاء بلاغ موجود", createFoundLead: "اكتبي وصف الغرض الذي عثرتِ عليه في جامعة اليرموك.",
    editTitle: "تعديل البلاغ", editLead: "عدّلي تفاصيل بلاغك.",
    myItemsTitle: "بلاغاتي", myItemsLead: "إدارة بلاغات المفقودات والموجودات الخاصة بك.",
    campusTag: "جامعة اليرموك",
    itemName: "اسم الغرض", itemNameHint: "مثال: محفظة سوداء", category: "التصنيف", chooseCategory: "اختاري التصنيف",
    color: "اللون", colorHint: "مثال: أسود", brand: "الماركة (اختياري)", brandHint: "مثال: سامسونج",
    campusLocation: "الموقع داخل الجامعة", chooseLocation: "اختاري الموقع",
    dateOccurred: "تاريخ الفقد أو العثور", additionalLocationDetails: "تفاصيل إضافية عن الموقع (اختياري)",
    additionalLocationHint: "المبنى أو القاعة أو أقرب معلم", description: "الوصف",
    descriptionHint: "اكتبي وصفاً واضحاً للغرض", descriptionLength: "10 أحرف على الأقل، و2000 حرف كحد أقصى.",
    photos: "صور الغرض", foundPhotoNote: "إجبارية في بلاغ الموجود: من 1 إلى 5 صور JPG أو PNG أو WebP، كل صورة بحد أقصى 5 MB.",
    lostPhotoNote: "اختيارية في بلاغ المفقود: حتى 5 صور JPG أو PNG أو WebP، كل صورة بحد أقصى 5 MB.",
    photoPreview: "معاينة الصورة المختارة", savedPhoto: "صورة محفوظة", remove: "إزالة",
    handedToSecurity: "تم التسليم للأمن", securityOffice: "مكتب أو نقطة الأمن",
    securityOfficeHint: "أي مكتب أمن استلم الغرض؟",
    handoverDate: "تاريخ التسليم", handoverTime: "وقت التسليم",
    pickupInstructions: "تعليمات الاستلام العامة (اختياري)", verificationDetails: "تفاصيل التحقق الخاصة (اختياري)",
    privateVerification: "احتفظي بالتفاصيل التعريفية خاصة؛ هذا الحقل لا يُعرض علناً.",
    publishReport: "نشر البلاغ", saveChanges: "حفظ التعديلات", resetForm: "مسح النموذج",
    generateDescription: "توليد الوصف", generatingDescription: "جارٍ التوليد…",
    aiDescribeNeedsPhoto: "أضيفي صورة بالأسفل، ويمكن للذكاء الاصطناعي اقتراح التفاصيل. ويمكنك كتابتها بنفسك أيضاً.",
    aiDescribeReady: "يقترح الذكاء الاصطناعي التفاصيل من أول صورة جديدة. راجعي كل الحقول قبل النشر.",
    aiSuggestionAdded: "تمت إضافة اقتراح الذكاء الاصطناعي. راجعي التفاصيل وعدّليها قبل النشر.",
    aiUnavailable: "وصف الذكاء الاصطناعي غير متاح حالياً. حاولي مرة أخرى أو اكتبي الوصف بنفسك.",
    missingItemName: "يرجى إدخال اسم الغرض.",
    invalidItemName: "يجب أن يكون اسم الغرض بين 2 و100 حرف.",
    missingCategory: "يرجى اختيار التصنيف.",
    missingColor: "يرجى إدخال لون الغرض.",
    missingDescription: "يرجى إدخال وصف الغرض.",
    invalidDescription: "يجب أن يكون الوصف بين 10 و2000 حرف.",
    missingLocation: "اختاري الموقع داخل الجامعة.",
    missingHandover: "عند اختيار تم التسليم للأمن، يجب إدخال مكتب الأمن وتاريخ التسليم ووقت التسليم.",
    invalidHandoverDate: "لا يمكن أن يكون التسليم في المستقبل أو قبل تاريخ العثور على الغرض.",
    missingDate: "اختاري تاريخاً صحيحاً لا يكون في المستقبل.", missingPhoto: "بلاغ الموجود يحتاج صورة واحدة على الأقل.",
    photoLimit: "اختاري خمس صور كحد أقصى.", photoType: "مسموح فقط بصور JPG وPNG وWebP.",
    photoSize: "حجم كل صورة يجب ألا يزيد عن 5 ميغابايت.",
    photoUnreadable: "تعذرت قراءة إحدى الصور. استخدمي صور JPG أو PNG أو WebP بحجم 5 ميغابايت كحد أقصى.",
    uploadFailed: "تعذر رفع الصور، لذلك لم يُنشر البلاغ. يرجى المحاولة مرة أخرى.",
    photoUpdateFailed: "تم حفظ التعديلات، لكن تعذر تحديث الصور. يرجى المحاولة مرة أخرى.",
    changesSaved: "تم حفظ التعديلات.",
    resolvedNoEdit: "لا يمكن تعديل بلاغ تم حله.",
    reportNotFound: "لم يتم العثور على هذا البلاغ.",
    search: "ابحثي في بلاغاتي", searchHint: "ابحثي باسم الغرض", sort: "الترتيب", newest: "الأحدث أولاً", oldest: "الأقدم أولاً",
    filterType: "نوع البلاغ", filterStatus: "حالة البلاغ", all: "الكل", lost: "مفقود", found: "موجود",
    active: "نشط", resolved: "تم الحل", noOwnReports: "لا توجد بلاغات بعد",
    noOwnReportsText: "ستظهر هنا البلاغات التي تنشئينها.",
    noMatchingReports: "لا توجد بلاغات مطابقة لبحثك", noMatchingReportsText: "جرّبي بحثاً أو فلتراً آخر.",
    viewDetails: "عرض التفاصيل", edit: "تعديل", markResolved: "تحديد كمحلول", delete: "حذف",
    deleteTitle: "حذف البلاغ؟", deleteText: "هل أنت متأكد من حذف هذا البلاغ؟ سيتم إزالته من فايندلي.",
    resolveTitle: "تحديد البلاغ كمحلول؟", resolveText: "سيتم تحديد البلاغ بأنه تم الحل وإزالته من التصفح، ولا يمكن تعديله بعد ذلك.",
    cancel: "إلغاء", loading: "جارٍ التحميل…", loadFailed: "تعذر تحميل بلاغاتك. تحقق من اتصالك وحاول مرة أخرى.", tryAgain: "حاول مرة أخرى",
    networkError: "تعذر الاتصال بفايندلي. تحقق من اتصالك وحاول مرة أخرى.",
    tooManyRequests: "طلبات كثيرة. حاول مرة أخرى بعد دقيقة.",
    unexpectedError: "حدث خطأ ما. يرجى المحاولة مرة أخرى.",
    categoryLabels: { Electronics: "إلكترونيات", Bags: "حقائب", Documents: "مستندات", Keys: "مفاتيح", Accessories: "إكسسوارات", Clothing: "ملابس", Books: "كتب", Other: "أخرى" }
  }
};

const postIdPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function emptyReport() {
  return {
    itemName: "", category: "", color: "", brand: "", description: "", campusLocationId: "",
    additionalLocationDetails: "", dateOccurred: "", handedToSecurity: false, verificationDetails: ""
  };
}

// The first API field error, as a dictionary key, so the form shows a message in the page's language.
function reportErrorKey(error) {
  const fieldKeys = [
    ["ItemName", "invalidItemName"], ["Category", "missingCategory"], ["Color", "missingColor"], ["Description", "invalidDescription"],
    ["CampusLocationId", "missingLocation"], ["DateOccurred", "missingDate"],
    ["SecurityOffice", "missingHandover"], ["HandoverDate", "invalidHandoverDate"], ["HandoverTime", "invalidHandoverDate"],
    ["Images", "photoUnreadable"]
  ];
  const match = fieldKeys.find(([field]) => error instanceof ApiError && error.hasFieldError(field));
  return commonErrorKey(error) || (match ? match[1] : "unexpectedError");
}

function formatDay(day, language) {
  return new Intl.DateTimeFormat(language === "ar" ? "ar-JO" : "en-GB", { dateStyle: "medium", timeZone: "UTC" })
    .format(new Date(day + "T00:00:00Z"));
}

Vue.createApp({
  components: { NavShortcuts },
  data() {
    return {
      page: document.body.dataset.page,
      language: getLanguage(),
      signedIn: isSignedIn(),
      categories: reportCategories,
      locations: [],
      form: emptyReport(),
      // Report type is fixed: by the page for new reports, by the saved report when editing.
      postType: document.body.dataset.page === "create-found" ? "Found" : "Lost",
      editId: null,
      // Each photo is { name, url } plus either file (new) or imageId (already saved).
      photos: [],
      removedImageIds: [],
      securityOffice: "",
      handoverDate: "",
      handoverTime: "",
      pickupInstructions: "",
      // Dictionary keys, so messages follow a language change.
      formError: "",
      formNotice: "",
      busy: false,
      describing: false,
      // "loading", "ready", "error" or "notFound"; for the edit form and the My Items list.
      loadState: "ready",
      dirty: false,
      today: new Date().toLocaleDateString("sv-SE"),
      mySearch: "",
      mySort: "Newest",
      myType: "All",
      myStatus: "All",
      myPosts: [],
      searchTimer: null,
      latestLoad: 0,
      // { action: "delete" | "resolve", post } while the confirmation window is open.
      pendingAction: null,
      actionError: ""
    };
  },
  computed: {
    t() { return reportWords[this.language]; },
    isAdmin() { return isSignedInAdmin(); },
    pageTitle() {
      if (this.page === "create-lost") return "createLostTitle";
      if (this.page === "create-found") return "createFoundTitle";
      if (this.page === "edit-post") return "editTitle";
      return "myItemsTitle";
    },
    pageLead() {
      if (this.page === "create-lost") return "createLostLead";
      if (this.page === "create-found") return "createFoundLead";
      if (this.page === "edit-post") return "editLead";
      return "myItemsLead";
    },
    reportType() { return this.postType; },
    isForm() { return this.page !== "my-items"; },
    // The AI suggestion uses a photo chosen on this page; saved photos are not uploaded again.
    describePhoto() { return (this.photos.find(photo => photo.file) || {}).file || null; },
    hasFilters() { return this.mySearch !== "" || this.myType !== "All" || this.myStatus !== "All"; }
  },
  watch: {
    form: { deep: true, handler() { this.dirty = true; } },
    photos() { this.dirty = true; },
    securityOffice() { this.dirty = true; },
    handoverDate() { this.dirty = true; },
    handoverTime() { this.dirty = true; },
    pickupInstructions() { this.dirty = true; },
    mySearch() {
      clearTimeout(this.searchTimer);
      this.searchTimer = setTimeout(() => this.loadMyPosts(), 300);
    },
    mySort() { this.loadMyPosts(); },
    myType() { this.loadMyPosts(); },
    myStatus() { this.loadMyPosts(); }
  },
  mounted() {
    this.updateLanguage();
    if (!requireSignIn()) return;
    window.addEventListener("beforeunload", this.warnIfUnsaved);
    if (this.page === "my-items") {
      this.loadMyPosts();
      return;
    }
    this.loadLocations();
    if (this.page === "edit-post") this.loadPostForEdit();
    this.$nextTick(() => { this.dirty = false; });
  },
  beforeUnmount() {
    window.removeEventListener("beforeunload", this.warnIfUnsaved);
    this.revokePhotoUrls();
  },
  methods: {
    updateLanguage() {
      saveLanguage(this.language);
      document.title = this.t[this.pageTitle] + " | Findly";
    },
    toggleLanguage() {
      this.language = this.language === "en" ? "ar" : "en";
      this.updateLanguage();
      // Campus location names come from the API in the chosen language.
      if (this.isForm) this.loadLocations();
      else this.loadMyPosts();
    },
    logOut() {
      clearSession();
      window.location.href = "home.html";
    },
    categoryLabel(item) { return this.t.categoryLabels[item]; },
    kindLabel(kind) { return this.t[kind.toLowerCase()]; },
    formatDay(day) { return formatDay(day, this.language); },
    apiUrl,
    // Asks the browser to confirm leaving a form with unsaved changes.
    warnIfUnsaved(event) {
      if (!this.isForm || !this.dirty) return;
      event.preventDefault();
      event.returnValue = "";
    },
    // A refused token means the session ended, so sign in again and come back.
    handleSignedOut(error) {
      if (error instanceof ApiError && error.status === 401) {
        this.dirty = false;
        window.location.replace(loginPageFor(currentPage()));
        return true;
      }
      return false;
    },
    async loadLocations() {
      try {
        this.locations = await findlyApi.campusLocations();
      } catch (error) {
        this.formError = commonErrorKey(error) || "unexpectedError";
      }
    },
    resetFoundFields() {
      this.form.handedToSecurity = false;
      this.form.verificationDetails = "";
      this.securityOffice = "";
      this.handoverDate = "";
      this.handoverTime = "";
      this.pickupInstructions = "";
    },
    selectPhotos(event) {
      this.formError = "";
      const files = Array.from(event.target.files || []);
      event.target.value = "";
      if (this.photos.length + files.length > photoLimits.maxCount) {
        this.formError = "photoLimit";
        return;
      }
      if (files.some(file => !photoLimits.types.includes(file.type))) {
        this.formError = "photoType";
        return;
      }
      if (files.some(file => file.size > photoLimits.maxBytes)) {
        this.formError = "photoSize";
        return;
      }
      files.forEach(file => this.photos.push({ name: file.name, file, url: URL.createObjectURL(file) }));
    },
    removePhoto(index) {
      const [photo] = this.photos.splice(index, 1);
      if (photo.file) URL.revokeObjectURL(photo.url);
      else this.removedImageIds.push(photo.imageId);
    },
    revokePhotoUrls() {
      this.photos.filter(photo => photo.file).forEach(photo => URL.revokeObjectURL(photo.url));
    },
    // Fills the form from the AI's suggestion. The description is replaced; other fields are only filled when empty,
    // so nothing the user already chose is overwritten. The user checks everything before publishing.
    async generateDescription() {
      if (!this.describePhoto || this.describing) return;
      this.formError = "";
      this.formNotice = "";
      this.describing = true;
      try {
        const suggestion = await findlyApi.describeImage(this.describePhoto);
        this.form.description = suggestion.description;
        if (!this.form.color && suggestion.color) this.form.color = suggestion.color;
        if (!this.form.brand && suggestion.brand) this.form.brand = suggestion.brand;
        if (!this.form.category && suggestion.category) this.form.category = suggestion.category;
        this.formNotice = "aiSuggestionAdded";
      } catch (error) {
        if (this.handleSignedOut(error)) return;
        this.formError = error instanceof ApiError && error.status === 503 ? "aiUnavailable"
          : error instanceof ApiError && error.hasFieldError("Image") ? "photoUnreadable"
          : commonErrorKey(error) || "aiUnavailable";
      } finally {
        this.describing = false;
      }
    },
    // Returns a dictionary key for the first problem, or "" when the form can be sent.
    validateReport() {
      const f = this.form;
      if (!f.itemName.trim()) return "missingItemName";
      if (f.itemName.length < 2 || f.itemName.length > 100) return "invalidItemName";
      if (!f.category) return "missingCategory";
      if (!f.color.trim()) return "missingColor";
      if (!f.description.trim()) return "missingDescription";
      if (f.description.length < 10 || f.description.length > 2000) return "invalidDescription";
      if (!f.campusLocationId) return "missingLocation";
      if (!f.dateOccurred || f.dateOccurred > this.today) return "missingDate";
      if (this.reportType === "Found" && this.photos.length === 0) return "missingPhoto";
      if (this.reportType === "Found" && f.handedToSecurity) {
        if (!this.securityOffice.trim() || !this.handoverDate || !this.handoverTime) return "missingHandover";
        const handover = new Date(this.handoverDate + "T" + this.handoverTime);
        if (this.handoverDate < f.dateOccurred || handover > new Date()) return "invalidHandoverDate";
      }
      return "";
    },
    // The request body. Found-only and handover fields are sent only when they apply.
    reportBody() {
      const f = this.form;
      const handed = this.reportType === "Found" && f.handedToSecurity;
      const body = {
        itemName: f.itemName,
        category: f.category,
        color: f.color,
        brand: f.brand || null,
        description: f.description,
        campusLocationId: Number(f.campusLocationId),
        additionalLocationDetails: f.additionalLocationDetails || null,
        dateOccurred: f.dateOccurred,
        handedToSecurity: handed,
        verificationDetails: handed ? (f.verificationDetails || null) : null,
        securityOffice: handed ? this.securityOffice : null,
        handoverDate: handed ? this.handoverDate : null,
        handoverTime: handed ? this.handoverTime.slice(0, 5) + ":00" : null,
        pickupInstructions: handed ? (this.pickupInstructions || null) : null
      };
      if (this.page !== "edit-post") body.type = this.reportType;
      return body;
    },
    async checkReport() {
      this.formError = "";
      this.formNotice = "";
      const problem = this.validateReport();
      if (problem) {
        this.formError = problem;
        return;
      }
      this.busy = true;
      try {
        if (this.page === "edit-post") await this.saveChanges();
        else await this.publishReport();
      } catch (error) {
        if (!this.handleSignedOut(error)) this.formError = reportErrorKey(error);
      } finally {
        this.busy = false;
      }
    },
    // Creates the report, then uploads its photos. If the photos fail, the report is removed again,
    // so a found report is never published without its photo.
    async publishReport() {
      const post = await findlyApi.createPost(this.reportBody());
      const files = this.photos.map(photo => photo.file);
      if (files.length) {
        try {
          await findlyApi.uploadPostImages(post.id, files);
        } catch (error) {
          await findlyApi.deletePost(post.id).catch(() => {});
          if (this.handleSignedOut(error)) return;
          this.formError = error instanceof ApiError && error.hasFieldError("Images") ? "photoUnreadable" : (commonErrorKey(error) || "uploadFailed");
          return;
        }
      }
      this.dirty = false;
      window.location.href = "post-details.html?id=" + encodeURIComponent(post.id);
    },
    async saveChanges() {
      await findlyApi.updatePost(this.editId, this.reportBody());
      try {
        for (const imageId of this.removedImageIds) await findlyApi.deletePostImage(this.editId, imageId);
        const files = this.photos.filter(photo => photo.file).map(photo => photo.file);
        if (files.length) await findlyApi.uploadPostImages(this.editId, files);
        this.formNotice = "changesSaved";
      } catch (error) {
        if (this.handleSignedOut(error)) return;
        this.formError = "photoUpdateFailed";
      }
      await this.loadPostForEdit();
    },
    async loadPostForEdit() {
      const postId = new URLSearchParams(window.location.search).get("id") || "";
      if (!postIdPattern.test(postId)) {
        this.loadState = "notFound";
        return;
      }
      this.loadState = this.editId ? this.loadState : "loading";
      try {
        const own = await findlyApi.myPost(postId);
        this.fillForm(own);
        this.loadState = own.post.status === "Resolved" ? "resolved" : "ready";
      } catch (error) {
        if (this.handleSignedOut(error)) return;
        this.loadState = error instanceof ApiError && error.status === 404 ? "notFound" : "error";
      }
    },
    fillForm(own) {
      const post = own.post;
      this.editId = post.id;
      this.postType = post.type;
      this.form = {
        itemName: post.itemName, category: post.category, color: post.color, brand: post.brand || "",
        description: post.description, campusLocationId: post.campusLocation.id,
        additionalLocationDetails: post.additionalLocationDetails || "", dateOccurred: post.dateOccurred,
        handedToSecurity: post.handedToSecurity, verificationDetails: own.verificationDetails || ""
      };
      const handover = post.handover;
      this.securityOffice = handover ? handover.office : "";
      this.handoverDate = handover ? handover.date : "";
      this.handoverTime = handover ? handover.time.slice(0, 5) : "";
      this.pickupInstructions = handover && handover.pickupInstructions ? handover.pickupInstructions : "";
      this.revokePhotoUrls();
      this.photos = post.images.map(image => ({ name: this.t.savedPhoto, url: apiUrl(image.url), imageId: image.id }));
      this.removedImageIds = [];
      this.$nextTick(() => { this.dirty = false; });
    },
    clearForm() {
      if (this.page === "edit-post") {
        this.formError = "";
        this.formNotice = "";
        this.loadPostForEdit();
        return;
      }
      this.revokePhotoUrls();
      this.form = emptyReport();
      this.photos = [];
      this.resetFoundFields();
      this.formError = "";
      this.formNotice = "";
      this.$nextTick(() => { this.dirty = false; });
    },
    // ---------- My Items ----------
    async loadMyPosts() {
      const loadNumber = ++this.latestLoad;
      this.loadState = "loading";
      try {
        const posts = await fetchAllPages(paging => findlyApi.myPosts({
          ...paging,
          search: this.mySearch,
          type: this.myType === "All" ? "" : this.myType,
          status: this.myStatus === "All" ? "" : this.myStatus,
          sort: this.mySort
        }));
        if (loadNumber !== this.latestLoad) return;
        this.myPosts = posts;
        this.loadState = "ready";
      } catch (error) {
        if (loadNumber !== this.latestLoad || this.handleSignedOut(error)) return;
        this.loadState = "error";
      }
    },
    openAction(action, post) {
      this.actionError = "";
      this.pendingAction = { action, post };
    },
    closeAction() {
      this.pendingAction = null;
      this.actionError = "";
    },
    async confirmAction() {
      const { action, post } = this.pendingAction;
      this.busy = true;
      try {
        if (action === "delete") await findlyApi.deletePost(post.id);
        else await findlyApi.resolvePost(post.id);
        this.closeAction();
        await this.loadMyPosts();
      } catch (error) {
        if (this.handleSignedOut(error)) return;
        // Already deleted or not found: refresh the list so it matches the server.
        if (error instanceof ApiError && error.status === 404) {
          this.closeAction();
          await this.loadMyPosts();
          return;
        }
        this.actionError = commonErrorKey(error) || "unexpectedError";
      } finally {
        this.busy = false;
      }
    }
  }
}).mount("#app");
