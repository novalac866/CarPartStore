// admin.js - ملف JavaScript الخاص بلوحة تحكم الأدمن

$(document).ready(function () {
    initializeAdmin();
});

function initializeAdmin() {
    // تفعيل مكونات Bootstrap
    enableBootstrapComponents();

    // إدارة القائمة الجانبية
    setupSidebar();

    // تحديث مؤشرات النظام
    updateSystemIndicators();

    // إدارة التنبيهات
    setupAlerts();

    // إدارة الجداول
    setupTables();

    // إدارة النماذج
    setupForms();

    // تحديث المعلومات الحية
    startLiveUpdates();
}

// تفعيل مكونات Bootstrap
function enableBootstrapComponents() {
    // Tooltips
    $('[data-bs-toggle="tooltip"]').tooltip();

    // Popovers
    $('[data-bs-toggle="popover"]').popover();

    // Toasts
    $('.toast').toast({ autohide: true, delay: 5000 });

    // Modals
    $('.modal').modal({ backdrop: 'static', keyboard: false });
}

// إدارة القائمة الجانبية
function setupSidebar() {
    // زر تبديل القائمة الجانبية للجوال
    $('.admin-sidebar-toggle').click(function () {
        $('.admin-sidebar').toggleClass('active');
        $(this).toggleClass('active');
    });

    // إغلاق القائمة الجانبية عند النقر خارجها (للجوال)
    $(document).click(function (event) {
        if ($(window).width() <= 768) {
            if (!$(event.target).closest('.admin-sidebar, .admin-sidebar-toggle').length) {
                $('.admin-sidebar').removeClass('active');
                $('.admin-sidebar-toggle').removeClass('active');
            }
        }
    });

    // تحديث العنصر النشط في القائمة
    updateActiveMenuItem();
}

// تحديث العنصر النشط في القائمة
function updateActiveMenuItem() {
    var currentPath = window.location.pathname;
    $('.admin-nav-link').each(function () {
        var linkPath = $(this).attr('href');
        if (currentPath === linkPath ||
            (linkPath !== '/' && currentPath.startsWith(linkPath))) {
            $(this).addClass('active');
        } else {
            $(this).removeClass('active');
        }
    });
}

// تحديث مؤشرات النظام
function updateSystemIndicators() {
    // تحديث الوقت الحالي
    function updateCurrentTime() {
        var now = new Date();
        var timeString = now.toLocaleTimeString('ar-SA');
        var dateString = now.toLocaleDateString('ar-SA', {
            weekday: 'long',
            year: 'numeric',
            month: 'long',
            day: 'numeric'
        });

        $('.admin-current-time').text(timeString);
        $('.admin-current-date').text(dateString);
    }

    updateCurrentTime();
    setInterval(updateCurrentTime, 1000);

    // تحديث حالة النظام
    $.get('/api/health', function (data) {
        if (data.status === 'Healthy') {
            $('#system-status').html('<i class="fas fa-check-circle text-success"></i> نظام مستقر');
        } else {
            $('#system-status').html('<i class="fas fa-exclamation-circle text-danger"></i> هناك مشكلة');
        }
    });
}

// إدارة التنبيهات
function setupAlerts() {
    // إخفاء التنبيهات تلقائياً بعد 5 ثواني
    setTimeout(function () {
        $('.admin-alert').fadeOut('slow', function () {
            $(this).remove();
        });
    }, 5000);

    // زر إغلاق التنبيهات
    $('.admin-alert .btn-close').click(function () {
        $(this).closest('.admin-alert').fadeOut();
    });
}

// إدارة الجداول
function setupTables() {
    // فرز الجداول
    $('.admin-table th[data-sort]').click(function () {
        var table = $(this).closest('table');
        var column = $(this).data('sort');
        var direction = $(this).data('sort-direction') || 'asc';

        $(this).data('sort-direction', direction === 'asc' ? 'desc' : 'asc');

        sortTable(table, column, direction);
    });

    // البحث في الجداول
    $('.admin-table-search').on('input', function () {
        var searchTerm = $(this).val().toLowerCase();
        var table = $(this).data('table');

        $(table + ' tbody tr').each(function () {
            var rowText = $(this).text().toLowerCase();
            $(this).toggle(rowText.indexOf(searchTerm) > -1);
        });
    });
}

// فرز الجدول
function sortTable(table, column, direction) {
    var rows = table.find('tbody tr').toArray();

    rows.sort(function (a, b) {
        var aValue = $(a).find('td').eq(column).text();
        var bValue = $(b).find('td').eq(column).text();

        if (direction === 'asc') {
            return aValue.localeCompare(bValue);
        } else {
            return bValue.localeCompare(aValue);
        }
    });

    table.find('tbody').empty().append(rows);
}

// إدارة النماذج
function setupForms() {
    // التحقق من النماذج قبل الإرسال
    $('form').submit(function (e) {
        var form = $(this);

        if (!form[0].checkValidity()) {
            e.preventDefault();
            e.stopPropagation();

            // إظهار رسائل الخطأ
            form.find(':invalid').each(function () {
                showFieldError($(this), 'هذا الحقل مطلوب');
            });

            form.addClass('was-validated');
            return false;
        }

        // عرض مؤشر التحميل
        showLoading(form);
    });

    // التحقق من المدخلات أثناء الكتابة
    $('form input, form textarea, form select').on('input change', function () {
        validateField($(this));
    });

    // زر إعادة تعيين النموذج
    $('button[type="reset"]').click(function () {
        var form = $(this).closest('form');
        form.removeClass('was-validated');
        form.find('.invalid-feedback').remove();
    });
}

// التحقق من حقل
function validateField(field) {
    field.removeClass('is-invalid is-valid');
    field.next('.invalid-feedback').remove();

    if (field.is(':invalid') && field[0].checkValidity) {
        showFieldError(field, field[0].validationMessage);
        return false;
    }

    field.addClass('is-valid');
    return true;
}

// إظهار خطأ في حقل
function showFieldError(field, message) {
    field.addClass('is-invalid');
    field.after('<div class="invalid-feedback">' + message + '</div>');
}

// عرض مؤشر التحميل
function showLoading(form) {
    var submitButton = form.find('button[type="submit"]');
    var originalText = submitButton.html();

    submitButton.prop('disabled', true);
    submitButton.html('<i class="fas fa-spinner fa-spin"></i> جاري الحفظ...');

    // استعادة الزر بعد 10 ثواني (في حالة عدم استجابة)
    setTimeout(function () {
        submitButton.prop('disabled', false);
        submitButton.html(originalText);
    }, 10000);
}

// بدء التحديثات الحية
function startLiveUpdates() {
    // تحديث عدد المنتجات كل 30 ثانية
    setInterval(updateProductCount, 30000);

    // تحديث عدد الطلبات كل دقيقة
    setInterval(updateOrderCount, 60000);
}

// تحديث عدد المنتجات
function updateProductCount() {
    $.get('/Admin/GetProductCount', function (count) {
        $('#product-count').text(count);
        animateCountUpdate('#product-count', count);
    });
}

// تحديث عدد الطلبات
function updateOrderCount() {
    $.get('/Admin/GetOrderCount', function (count) {
        $('#order-count').text(count);
        animateCountUpdate('#order-count', count);
    });
}

// تحريك تحديث الأرقام
function animateCountUpdate(selector, newValue) {
    var element = $(selector);
    var oldValue = parseInt(element.text()) || 0;

    $({ count: oldValue }).animate({ count: newValue }, {
        duration: 500,
        easing: 'swing',
        step: function () {
            element.text(Math.floor(this.count));
        }
    });
}

// وظائف مساعدة
function showNotification(message, type = 'info') {
    var alertClass = type === 'success' ? 'admin-alert-success' :
        type === 'error' ? 'admin-alert-danger' :
            type === 'warning' ? 'admin-alert-warning' :
                'admin-alert-info';

    var icon = type === 'success' ? 'fa-check-circle' :
        type === 'error' ? 'fa-exclamation-circle' :
            type === 'warning' ? 'fa-exclamation-triangle' :
                'fa-info-circle';

    var notification = $(
        '<div class="admin-alert ' + alertClass + ' alert-dismissible fade show" role="alert">' +
        '<i class="fas ' + icon + ' me-2"></i>' +
        message +
        '<button type="button" class="btn-close" data-bs-dismiss="alert"></button>' +
        '</div>'
    );

    $('#notifications').prepend(notification);

    // إزالة التنبيه بعد 5 ثواني
    setTimeout(function () {
        notification.fadeOut();
    }, 5000);
}

// تأكيد قبل الحذف
function confirmDelete(message = 'هل أنت متأكد من الحذف؟') {
    return confirm(message);
}

// تصدير البيانات
function exportData(url, fileName) {
    window.location.href = url + '?download=' + fileName;
}

// استيراد البيانات
function importData(fileInput, url) {
    var file = fileInput.files[0];
    if (!file) {
        showNotification('الرجاء اختيار ملف', 'error');
        return;
    }

    var formData = new FormData();
    formData.append('file', file);

    $.ajax({
        url: url,
        type: 'POST',
        data: formData,
        processData: false,
        contentType: false,
        success: function (response) {
            showNotification('تم الاستيراد بنجاح', 'success');
            location.reload();
        },
        error: function () {
            showNotification('حدث خطأ أثناء الاستيراد', 'error');
        }
    });
}

// تحديث الصفحة تلقائياً
function autoRefresh(interval = 30000) {
    setInterval(function () {
        if (document.hasFocus()) {
            location.reload();
        }
    }, interval);
}

// إدارة حالة النظام
function getSystemStatus() {
    return {
        online: navigator.onLine,
        timestamp: new Date().toISOString(),
        userAgent: navigator.userAgent,
        screenSize: {
            width: window.innerWidth,
            height: window.innerHeight
        }
    };
}

// تسجيل أحداث النظام
function logEvent(event, data) {
    var log = {
        event: event,
        data: data,
        timestamp: new Date().toISOString(),
        user: $('.admin-user-name').text() || 'Unknown'
    };

    console.log('System Event:', log);

    // يمكن إرسال السجل إلى الخادم
    // $.post('/Admin/LogEvent', log);
}

// إضافة هذه الدوال إلى ملف admin.js أو في نهاية ملف HTML

// إدارة القائمة الجانبية للجوال
function setupMobileSidebar() {
    const sidebar = $('.admin-sidebar');
    const sidebarToggle = $('.admin-sidebar-toggle');
    const mainContent = $('.admin-main-content');

    // إنشاء طبقة التغطية
    if ($('.admin-sidebar-overlay').length === 0) {
        $('body').append('<div class="admin-sidebar-overlay"></div>');
    }

    const overlay = $('.admin-sidebar-overlay');

    // فتح القائمة
    function openSidebar() {
        sidebar.addClass('active');
        mainContent.addClass('sidebar-active');
        overlay.addClass('active');
        $('body').css('overflow', 'hidden');
    }

    // إغلاق القائمة
    function closeSidebar() {
        sidebar.removeClass('active');
        mainContent.removeClass('sidebar-active');
        overlay.removeClass('active');
        $('body').css('overflow', '');
    }

    // زر تبديل القائمة
    sidebarToggle.off('click').on('click', function (e) {
        e.stopPropagation();
        if (sidebar.hasClass('active')) {
            closeSidebar();
        } else {
            openSidebar();
        }
    });

    // إغلاق القائمة عند النقر خارجها
    overlay.off('click').on('click', closeSidebar);

    // إغلاق القائمة عند النقر على رابط
    sidebar.find('a').on('click', function () {
        if ($(window).width() <= 768) {
            setTimeout(closeSidebar, 300);
        }
    });

    // إغلاق القائمة عند تغيير حجم النافذة
    let resizeTimer;
    $(window).on('resize', function () {
        clearTimeout(resizeTimer);
        resizeTimer = setTimeout(function () {
            if ($(window).width() > 768 && sidebar.hasClass('active')) {
                closeSidebar();
            }
        }, 250);
    });
}

// تحسين استجابة الجداول
function setupResponsiveTables() {
    $('.admin-table').each(function () {
        if (!$(this).parent().hasClass('admin-table-responsive')) {
            $(this).wrap('<div class="admin-table-responsive"></div>');
        }
    });
}

// تحسين استجابة النماذج
function setupResponsiveForms() {
    // إضافة سمات ARIA للنماذج
    $('form').each(function () {
        $(this).find('input, textarea, select').each(function () {
            const label = $(this).prev('label');
            if (label.length) {
                const id = $(this).attr('id') || 'input-' + Math.random().toString(36).substr(2, 9);
                $(this).attr('id', id);
                label.attr('for', id);
            }
        });
    });
}

// تحديث مؤشرات النظام للجوال
function updateMobileIndicators() {
    if ($(window).width() <= 576) {
        // إخفاء الوقت التفصيلي على الجوال الصغير
        $('.admin-current-time').each(function () {
            const time = $(this).text();
            $(this).text(time.substring(0, 5)); // إظهار الساعة والدقائق فقط
        });
    }
}

// تهيئة جميع وظائف الاستجابة
function initResponsiveFeatures() {
    setupMobileSidebar();
    setupResponsiveTables();
    setupResponsiveForms();
    updateMobileIndicators();

    // تحديث عند تغيير حجم النافذة
    $(window).on('resize', function () {
        updateMobileIndicators();
    });
}

// استدعاء التهيئة عند تحميل الصفحة
$(document).ready(function () {
    initResponsiveFeatures();

    // استدعاء التهيئة عند كل تحميل AJAX
    $(document).ajaxComplete(function () {
        initResponsiveFeatures();
    });
});