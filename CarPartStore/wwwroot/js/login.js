// login.js
$(document).ready(function () {
    initializeLoginPage();
});

function initializeLoginPage() {
    // التركيز على حقل اسم المستخدم
    $('input[name="username"]').focus();

    // إدخال بيانات تجريبية في بيئة التطوير
    if (window.location.hostname === 'localhost' || window.location.hostname === '127.0.0.1') {
        $('input[name="username"]').val('admin');
        $('input[name="password"]').val('admin123');
    }

    // إدارة التنبيهات
    setupLoginAlerts();

    // إدارة النموذج
    setupLoginForm();

    // زر Enter للإرسال
    setupEnterKey();
}

// إدارة التنبيهات
function setupLoginAlerts() {
    // إغلاق التنبيهات عند النقر على X
    $('.btn-close').click(function () {
        $(this).closest('.alert').fadeOut();
    });

    // إخفاء التنبيهات تلقائياً بعد 5 ثواني
    setTimeout(function () {
        $('.alert').fadeOut('slow');
    }, 5000);
}

// إظهار/إخفاء كلمة المرور
function togglePassword() {
    var passwordInput = document.getElementById('passwordInput');
    var toggleIcon = document.getElementById('toggleIcon');

    if (passwordInput.type === 'password') {
        passwordInput.type = 'text';
        toggleIcon.classList.remove('fa-eye');
        toggleIcon.classList.add('fa-eye-slash');
    } else {
        passwordInput.type = 'password';
        toggleIcon.classList.remove('fa-eye-slash');
        toggleIcon.classList.add('fa-eye');
    }
}

// إدارة نموذج تسجيل الدخول
function setupLoginForm() {
    $('#loginForm').submit(function (e) {
        var form = $(this);
        var loginButton = $('#loginButton');
        var originalText = loginButton.html();

        // التحقق من الحقول
        var username = $('input[name="username"]').val().trim();
        var password = $('input[name="password"]').val().trim();

        if (!username || !password) {
            e.preventDefault();
            showLoginError('الرجاء تعبئة جميع الحقول');
            return;
        }

        // عرض حالة التحميل
        loginButton.html('<i class="fas fa-spinner fa-spin"></i> جاري تسجيل الدخول...');
        loginButton.prop('disabled', true);

        // تمكين الزر بعد 5 ثواني (في حالة عدم استجابة)
        setTimeout(function () {
            loginButton.html(originalText);
            loginButton.prop('disabled', false);
        }, 5000);
    });
}

// إظهار خطأ في تسجيل الدخول
function showLoginError(message) {
    // إزالة أي أخطاء سابقة
    $('.login-error').remove();

    // إضافة الخطأ الجديد
    var errorDiv = $(
        '<div class="alert alert-danger login-error">' +
        '<i class="fas fa-exclamation-circle me-2"></i>' +
        message +
        '<button type="button" class="btn-close"></button>' +
        '</div>'
    );

    $('#loginForm').prepend(errorDiv);

    // إخفاء الخطأ بعد 5 ثواني
    setTimeout(function () {
        errorDiv.fadeOut();
    }, 5000);
}

// زر Enter للإرسال
function setupEnterKey() {
    $(document).keydown(function (e) {
        if (e.key === 'Enter') {
            var focused = $(':focus');
            if (focused && (focused.attr('name') === 'username' || focused.attr('name') === 'password')) {
                $('#loginForm').submit();
            }
        }
    });
}

// التحقق من الاتصال بالإنترنت
function checkInternetConnection() {
    if (!navigator.onLine) {
        showLoginError('لا يوجد اتصال بالإنترنت. الرجاء التحقق من الاتصال.');
        return false;
    }
    return true;
}

// التحقق من صحة المدخلات
function validateInputs() {
    var username = $('input[name="username"]').val().trim();
    var password = $('input[name="password"]').val().trim();

    if (username.length < 3) {
        showLoginError('اسم المستخدم يجب أن يكون 3 أحرف على الأقل');
        return false;
    }

    if (password.length < 6) {
        showLoginError('كلمة المرور يجب أن تكون 6 أحرف على الأقل');
        return false;
    }

    return true;
}