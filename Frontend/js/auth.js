// Findly: sign in, create account, forgot password and reset password pages.
const userTypes = ["Student", "Faculty", "Staff", "Visitor"];

const authWords = {
  "en": {
    "university": "YARMOUK UNIVERSITY",
    "introTitle": "Lost something? Let's find it.",
    "introDescription": "One place for lost and found belongings on campus.",
    "introResetTitle": "Find your way back.",
    "introResetDescription": "Set a new password for your Findly account.",
    "introAlt": "Magnifying glass, backpack, books and other campus belongings",
    "introResetAlt": "Magnifying glass and campus belongings",
    "campusMembers": "Students · Faculty · Staff · Visitors",
    "switchLanguage": "Switch language",
    "loginTitle": "Sign In",
    "loginDescription": "Welcome back to Findly.",
    "registerTitle": "Create Account",
    "registerDescription": "Join Findly using your personal email. No phone number needed.",
    "forgotTitle": "Forgot Password?",
    "forgotDescription": "Enter your email to request password reset instructions.",
    "resetTitle": "Reset Password",
    "resetDescription": "Choose a new password for your Findly account.",
    "email": "Email",
    "emailPlaceholder": "you@example.com",
    "password": "Password",
    "passwordPlaceholder": "Your password",
    "showPassword": "Show password",
    "showConfirmation": "Show confirmation",
    "signIn": "Sign In",
    "forgotPassword": "Forgot password?",
    "createAccount": "Create account",
    "continueGuest": "Continue as Guest",
    "fullName": "Full Name",
    "userType": "User Type",
    "selectUserType": "Select your type",
    "student": "Student",
    "faculty": "Faculty",
    "staff": "Staff",
    "visitor": "Visitor",
    "passwordHint": "8 characters or more",
    "confirmPassword": "Confirm Password",
    "agreeTerms": "I agree to the",
    "terms": "Terms & Conditions",
    "alreadyAccount": "Already have an account? Sign In",
    "requestReset": "Request Reset Link",
    "backToLogin": "Back to Sign In",
    "resetToken": "Reset Token",
    "newPassword": "New Password",
    "confirmNewPassword": "Confirm New Password",
    "resetPassword": "Reset Password",
    "requestNewLink": "Request New Link",
    "loginMissing": "Enter your email and password.",
    "loginFailed": "Email or password is incorrect. After 5 wrong attempts, sign in is paused for 15 minutes.",
    "accountDisabled": "This account has been disabled. Contact support for help.",
    "emailInvalid": "Enter a valid email address.",
    "emailTaken": "An account with this email already exists.",
    "nameInvalid": "Full name must be 2–100 characters.",
    "userTypeInvalid": "Choose Student, Faculty, Staff or Visitor.",
    "passwordInvalid": "Password needs 8–128 characters, uppercase, lowercase and a number.",
    "passwordMismatch": "Passwords do not match.",
    "termsMissing": "Please accept the Terms & Conditions.",
    "forgotMissing": "Enter your email address.",
    "forgotSent": "If an account exists for this email, a reset link is on its way. Check your inbox.",
    "resetMissing": "Enter your email and reset token.",
    "resetLinkInvalid": "This reset link is invalid or has expired. Request a new one.",
    "newPasswordInvalid": "New password needs 8–128 characters, uppercase, lowercase and a number.",
    "newPasswordMismatch": "New passwords do not match.",
    "resetDone": "Your password has been changed. You can sign in now.",
    "checkFields": "Some details were not accepted. Check the form and try again.",
    "networkError": "Could not reach Findly. Check your connection and try again.",
    "tooManyRequests": "Too many attempts. Try again in {seconds} seconds.",
    "unexpectedError": "Something went wrong. Please try again."
  },
  "ar": {
    "university": "جامعة اليرموك",
    "introTitle": "ضاع منك غرض؟ خلينا نلاقيه.",
    "introDescription": "مكان واحد للمفقودات والموجودات داخل الجامعة.",
    "introResetTitle": "ارجع لحسابك بسهولة.",
    "introResetDescription": "عيّن كلمة مرور جديدة لحسابك في Findly.",
    "introAlt": "رسم لعدسة مكبرة وحقيبة وكتب وأغراض جامعية",
    "introResetAlt": "رسم لعدسة مكبرة وأغراض جامعية",
    "campusMembers": "طلبة · هيئة تدريس · موظفون · زوار",
    "switchLanguage": "تغيير اللغة",
    "loginTitle": "تسجيل الدخول",
    "loginDescription": "أهلاً بعودتك إلى Findly.",
    "registerTitle": "إنشاء حساب",
    "registerDescription": "انضم إلى Findly باستخدام بريدك الإلكتروني الشخصي، بدون رقم هاتف.",
    "forgotTitle": "نسيت كلمة المرور؟",
    "forgotDescription": "أدخل بريدك الإلكتروني لطلب تعليمات إعادة تعيين كلمة المرور.",
    "resetTitle": "إعادة تعيين كلمة المرور",
    "resetDescription": "اختر كلمة مرور جديدة لحسابك في Findly.",
    "email": "البريد الإلكتروني",
    "emailPlaceholder": "you@example.com",
    "password": "كلمة المرور",
    "passwordPlaceholder": "كلمة المرور",
    "showPassword": "إظهار كلمة المرور",
    "showConfirmation": "إظهار تأكيد كلمة المرور",
    "signIn": "تسجيل الدخول",
    "forgotPassword": "نسيت كلمة المرور؟",
    "createAccount": "إنشاء حساب",
    "continueGuest": "المتابعة كضيف",
    "fullName": "الاسم الكامل",
    "userType": "نوع المستخدم",
    "selectUserType": "اختر نوع المستخدم",
    "student": "طالب",
    "faculty": "عضو هيئة تدريس",
    "staff": "موظف",
    "visitor": "زائر",
    "passwordHint": "8 أحرف على الأقل",
    "confirmPassword": "تأكيد كلمة المرور",
    "agreeTerms": "أوافق على",
    "terms": "الشروط والأحكام",
    "alreadyAccount": "لديك حساب؟ سجّل الدخول",
    "requestReset": "طلب رابط إعادة التعيين",
    "backToLogin": "العودة إلى تسجيل الدخول",
    "resetToken": "رمز إعادة التعيين",
    "newPassword": "كلمة المرور الجديدة",
    "confirmNewPassword": "تأكيد كلمة المرور الجديدة",
    "resetPassword": "إعادة تعيين كلمة المرور",
    "requestNewLink": "طلب رابط جديد",
    "loginMissing": "يرجى إدخال البريد الإلكتروني وكلمة المرور.",
    "loginFailed": "البريد الإلكتروني أو كلمة المرور غير صحيحة. بعد 5 محاولات خاطئة يتوقف تسجيل الدخول لمدة 15 دقيقة.",
    "accountDisabled": "تم إيقاف هذا الحساب. تواصل مع الدعم للمساعدة.",
    "emailInvalid": "يرجى إدخال بريد إلكتروني صحيح.",
    "emailTaken": "يوجد حساب مسجل بهذا البريد الإلكتروني.",
    "nameInvalid": "يجب أن يتكون الاسم الكامل من 2 إلى 100 حرف.",
    "userTypeInvalid": "يرجى اختيار طالب أو عضو هيئة تدريس أو موظف أو زائر.",
    "passwordInvalid": "كلمة المرور تحتاج من 8 إلى 128 حرفاً، وحرفاً كبيراً وصغيراً ورقماً.",
    "passwordMismatch": "كلمتا المرور غير متطابقتين.",
    "termsMissing": "يرجى الموافقة على الشروط والأحكام.",
    "forgotMissing": "يرجى إدخال البريد الإلكتروني.",
    "forgotSent": "إذا كان هناك حساب بهذا البريد الإلكتروني، فسيصلك رابط إعادة التعيين. تحقق من بريدك.",
    "resetMissing": "يرجى إدخال البريد الإلكتروني ورمز إعادة التعيين.",
    "resetLinkInvalid": "رابط إعادة التعيين غير صالح أو انتهت صلاحيته. اطلب رابطاً جديداً.",
    "newPasswordInvalid": "كلمة المرور الجديدة تحتاج من 8 إلى 128 حرفاً، وحرفاً كبيراً وصغيراً ورقماً.",
    "newPasswordMismatch": "كلمتا المرور الجديدتان غير متطابقتين.",
    "resetDone": "تم تغيير كلمة المرور. يمكنك تسجيل الدخول الآن.",
    "checkFields": "لم يتم قبول بعض البيانات. راجع النموذج وحاول مرة أخرى.",
    "networkError": "تعذر الاتصال بـ Findly. تحقق من اتصالك وحاول مرة أخرى.",
    "tooManyRequests": "محاولات كثيرة. حاول مرة أخرى بعد {seconds} ثانية.",
    "unexpectedError": "حدث خطأ ما. يرجى المحاولة مرة أخرى."
  }
};

function strongPassword(password) {
  return password.length >= 8 && password.length <= 128 &&
    /[a-z]/.test(password) && /[A-Z]/.test(password) && /[0-9]/.test(password);
}

// The first form field the API rejected, as a dictionary key. fieldKeys maps API field names to keys.
function rejectedFieldKey(error, fieldKeys) {
  const field = Object.keys(fieldKeys).find(name => error.hasFieldError(name));
  return field ? fieldKeys[field] : "checkFields";
}

Vue.createApp({
  data() {
    return {
      page: document.body.dataset.page,
      language: getLanguage(),
      fullName: "",
      email: "",
      userType: "",
      password: "",
      confirmPassword: "",
      acceptTerms: false,
      resetToken: "",
      tokenFromLink: false,
      newPassword: "",
      confirmNewPassword: "",
      showPassword: false,
      showConfirmPassword: false,
      busy: false,
      error: "",
      retryAfterSeconds: 0,
      message: "",
      // The page to open after signing in, for example the report form a guest tried to open.
      returnTo: safeReturnPage(new URLSearchParams(window.location.search).get("returnTo"))
    };
  },
  computed: {
    t() {
      return authWords[this.language];
    },
    // Keeps the page to return to when moving between sign in and create account.
    returnQuery() {
      return this.returnTo === "home.html" ? "" : "?returnTo=" + encodeURIComponent(this.returnTo);
    },
    errorText() {
      return this.error ? fillText(this.t[this.error], { seconds: this.retryAfterSeconds }) : "";
    }
  },
  mounted() {
    this.updatePageLanguage();
    if (this.page === "reset") this.readResetLink();
  },
  methods: {
    updatePageLanguage() {
      saveLanguage(this.language);
      const titles = {
        login: "loginTitle", register: "registerTitle",
        forgot: "forgotTitle", reset: "resetTitle"
      };
      document.title = this.t[titles[this.page]] + " | Findly";
    },
    toggleLanguage() {
      this.language = this.language === "en" ? "ar" : "en";
      this.updatePageLanguage();
    },
    clearFeedback() {
      this.error = "";
      this.message = "";
    },
    // The emailed link is reset-password.html?email=...&token=...
    readResetLink() {
      const params = new URLSearchParams(window.location.search);
      this.email = params.get("email") || "";
      this.resetToken = params.get("token") || "";
      this.tokenFromLink = this.resetToken !== "";
      // Keeps the token out of the browser history.
      if (window.location.search) history.replaceState(null, "", window.location.pathname);
    },
    // Runs one API call, showing the matching message when it fails.
    async submit(request, onSuccess, errorKey) {
      this.busy = true;
      try {
        onSuccess(await request());
      } catch (error) {
        this.error = commonErrorKey(error) || errorKey(error);
        // The API always sends Retry-After with 429; 60 s is the sign-in limit window, used only if it is missing.
        this.retryAfterSeconds = error.retryAfterSeconds || 60;
      } finally {
        this.busy = false;
      }
    },
    signInAndContinue(auth) {
      saveSession(auth);
      window.location.href = this.returnTo;
    },
    checkLogin() {
      this.clearFeedback();
      if (!this.email.trim() || !this.password) {
        this.error = "loginMissing";
        return;
      }
      return this.submit(
        () => findlyApi.login({ email: this.email, password: this.password }),
        auth => this.signInAndContinue(auth),
        error => error.status === 401 ? "loginFailed"
          : error.status === 403 ? "accountDisabled"
          : rejectedFieldKey(error, { Email: "emailInvalid" }));
    },
    checkRegister() {
      this.clearFeedback();
      if (this.fullName.trim().length < 2 || this.fullName.trim().length > 100) {
        this.error = "nameInvalid";
        return;
      }
      if (!userTypes.includes(this.userType)) {
        this.error = "userTypeInvalid";
        return;
      }
      if (!strongPassword(this.password)) {
        this.error = "passwordInvalid";
        return;
      }
      if (this.password !== this.confirmPassword) {
        this.error = "passwordMismatch";
        return;
      }
      if (!this.acceptTerms) {
        this.error = "termsMissing";
        return;
      }
      return this.submit(
        () => findlyApi.register({
          fullName: this.fullName,
          email: this.email,
          userType: this.userType,
          password: this.password,
          confirmPassword: this.confirmPassword,
          acceptTerms: this.acceptTerms
        }),
        auth => this.signInAndContinue(auth),
        error => error.status === 409 ? "emailTaken"
          : rejectedFieldKey(error, { FullName: "nameInvalid", Email: "emailInvalid", Password: "passwordInvalid" }));
    },
    checkForgotPassword() {
      this.clearFeedback();
      if (!this.email.trim()) {
        this.error = "forgotMissing";
        return;
      }
      return this.submit(
        () => findlyApi.forgotPassword({ email: this.email }),
        () => { this.message = "forgotSent"; },
        error => rejectedFieldKey(error, { Email: "emailInvalid" }));
    },
    checkResetPassword() {
      this.clearFeedback();
      if (!this.email.trim() || !this.resetToken.trim()) {
        this.error = "resetMissing";
        return;
      }
      if (!strongPassword(this.newPassword)) {
        this.error = "newPasswordInvalid";
        return;
      }
      if (this.newPassword !== this.confirmNewPassword) {
        this.error = "newPasswordMismatch";
        return;
      }
      return this.submit(
        () => findlyApi.resetPassword({
          email: this.email,
          token: this.resetToken,
          newPassword: this.newPassword,
          confirmNewPassword: this.confirmNewPassword
        }),
        () => {
          this.newPassword = "";
          this.confirmNewPassword = "";
          this.message = "resetDone";
        },
        error => rejectedFieldKey(error, {
          Token: "resetLinkInvalid", Email: "emailInvalid", NewPassword: "newPasswordInvalid"
        }));
    }
  }
}).mount("#app");
