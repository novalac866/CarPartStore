// cart-responsive.js - ملف JavaScript المخصص للسلة مع الميزات الجديدة

$(document).ready(function () {
    initializeCart();
});

function initializeCart() {
    // تهيئة عناصر الكمية
    setupQuantityControls();
}

// ==================== التحكم في مدخلات الكمية ====================

function setupQuantityControls() {
    $('.quantity-input').each(function () {
        setupQuantityControl($(this));
    });
}

function setupQuantityControl(input) {
    var originalValue = parseInt(input.val()) || 1;
    var productId = input.closest('tr').data('product-id');
    var updateTimer = null;

    // السماح بالتحرير المباشر (إزالة readonly)
    input.prop('readonly', false);

    // التحقق عند تغيير القيمة
    input.on('change', function () {
        var currentValue = parseInt($(this).val()) || 0;

        // التحقق من القيم السالبة
        if (currentValue < 0) {
            showCartAlert('القيمة السالبة غير مسموح بها', 'error');
            $(this).val(originalValue);
            return;
        }

        // إذا كانت القيمة 0، عرض رسالة تأكيد الحذف
        if (currentValue === 0) {
            if (confirm('هل تريد حذف المنتج من السلة؟')) {
                removeItemFromCart(productId);
            } else {
                $(this).val(originalValue);
            }
            return;
        }

        // إذا كانت القيمة أقل من 1، تعيينها إلى 1
        if (currentValue < 1) {
            $(this).val(1);
            currentValue = 1;
        }

        // حفظ القيمة الأصلية
        originalValue = currentValue;

        // تحديث الكمية في السلة بعد تأخير قصير
        if (updateTimer) clearTimeout(updateTimer);

        updateTimer = setTimeout(function () {
            updateCartQuantity(productId, currentValue, input);
        }, 500); // تأخير 0.5 ثانية
    });

    // التحكم بأزرار الزيادة (plus)
    $(input).siblings('.quantity-plus').on('click', function () {
        var currentValue = parseInt(input.val()) || 0;
        var max = parseInt(input.attr('max')) || 999;

        if (currentValue < max) {
            input.val(currentValue + 1).trigger('change');
        } else {
            showCartAlert('لقد وصلت للحد الأقصى للكمية', 'warning');
        }
    });

    // التحكم بأزرار النقصان (minus)
    $(input).siblings('.quantity-minus').on('click', function () {
        var currentValue = parseInt(input.val()) || 1;

        if (currentValue > 1) {
            input.val(currentValue - 1).trigger('change');
        } else if (currentValue === 1) {
            if (confirm('هل تريد حذف المنتج من السلة؟')) {
                removeItemFromCart(productId);
            }
        }
    });

    // منع إدخال القيم السالبة أثناء الكتابة
    input.on('input', function () {
        var value = $(this).val();

        // إذا احتوت على علامة سالب، إزالتها
        if (value.includes('-')) {
            $(this).val(value.replace('-', ''));
            showCartAlert('القيمة السالبة غير مسموح بها', 'error');
        }

        // السماح فقط بالأرقام
        $(this).val(value.replace(/[^\d]/g, ''));
    });

    // عند فقدان التركيز، التحقق من القيمة
    input.on('blur', function () {
        var currentValue = parseInt($(this).val()) || 0;

        if (currentValue < 1) {
            $(this).val(1);
            if (originalValue !== 1) {
                if (updateTimer) clearTimeout(updateTimer);
                updateCartQuantity(productId, 1, input);
            }
        }
    });
}

// ==================== وظائف AJAX للسلة ====================

function updateCartQuantity(productId, quantity, inputElement) {
    if (quantity < 1 || !productId) return;

    // إضافة تأثير بسيط للإشارة إلى التحديث
    if (inputElement) {
        inputElement.addClass('updating');
        setTimeout(function () {
            inputElement.removeClass('updating');
        }, 300);
    }

    $.ajax({
        url: '/Cart/UpdateQuantity',
        method: 'POST',
        data: {
            productId: productId,
            quantity: quantity
        },
        success: function (response) {
            if (response.success) {
                // تحديث العدد الإجمالي في الصفحة بهدوء
                updateTotalItems();

                // تحديث أي قيم أخرى إذا كانت موجودة
                if (response.totalPrice) {
                    $('.total-price').text(response.totalPrice.toFixed(2) + ' ر.س');
                }
            } else {
                showCartAlert(response.message || 'حدث خطأ أثناء تحديث الكمية', 'error');
                // إعادة القيمة الأصلية إذا فشل التحديث
                if (inputElement) {
                    inputElement.val(response.oldQuantity || 1);
                }
            }
        },
        error: function () {
            showCartAlert('حدث خطأ في الاتصال بالخادم', 'error');
            // إعادة القيمة الأصلية إذا فشل التحديث
            if (inputElement) {
                var originalValue = parseInt(inputElement.data('original-value')) || 1;
                inputElement.val(originalValue);
            }
        }
    });
}

function removeItemFromCart(productId) {
    if (!productId) return;

    $.ajax({
        url: '/Cart/RemoveFromCart',
        method: 'POST',
        data: { productId: productId },
        success: function (response) {
            if (response.success) {
                // إزالة الصف من الجدول
                var row = $('tr[data-product-id="' + productId + '"]');
                row.fadeOut(300, function () {
                    $(this).remove();

                    // تحديث العدد الإجمالي
                    updateTotalItems();

                    // تحديث السعر الإجمالي إذا كان موجوداً
                    if (response.totalPrice !== undefined) {
                        $('.total-price').text(response.totalPrice.toFixed(2) + ' ر.س');
                    }

                    // إذا أصبحت السلة فارغة، إعادة تحميل الصفحة بلطف
                    if ($('tbody tr').length === 0) {
                        setTimeout(function () {
                            location.reload();
                        }, 1000);
                    }
                });

                showCartAlert('تم حذف المنتج من السلة', 'success');
            } else {
                showCartAlert(response.message || 'حدث خطأ أثناء الحذف', 'error');
            }
        },
        error: function () {
            showCartAlert('حدث خطأ في الاتصال بالخادم', 'error');
        }
    });
}

// ==================== وظائف المساعدة ====================

function updateTotalItems() {
    // حساب العدد الإجمالي للقطع
    var totalItems = 0;
    $('.quantity-input').each(function () {
        totalItems += parseInt($(this).val()) || 0;
    });

    // تحديث العرض بشكل متدرج
    var currentTotal = parseInt($('.total-items .h4').text()) || 0;
    if (currentTotal !== totalItems) {
        $('.total-items .h4').fadeOut(200, function () {
            $(this).text(totalItems).fadeIn(200);
        });
    }
}

function showCartAlert(message, type) {
    // إزالة أي تنبيهات سابقة
    $('.cart-alert').remove();

    var alertClass = '';
    switch (type) {
        case 'error':
            alertClass = 'alert-danger';
            break;
        case 'warning':
            alertClass = 'alert-warning';
            break;
        case 'success':
            alertClass = 'alert-success';
            break;
        default:
            alertClass = 'alert-info';
    }

    var alertHtml = `
        <div class="alert ${alertClass} alert-dismissible fade show cart-alert" role="alert" style="
            position: fixed;
            top: 100px;
            right: 20px;
            z-index: 9999;
            min-width: 300px;
            animation: slideDown 0.3s ease-out;
            border-radius: 10px;
        ">
            <i class="fas ${type === 'error' ? 'fa-exclamation-circle' :
            type === 'warning' ? 'fa-exclamation-triangle' :
                type === 'success' ? 'fa-check-circle' :
                    'fa-info-circle'} me-2"></i>
            ${message}
            <button type="button" class="btn-close" onclick="$(this).closest('.cart-alert').remove()"></button>
        </div>
    `;

    $('body').append(alertHtml);

    // إزالة التنبيه بعد 3 ثواني
    setTimeout(function () {
        $('.cart-alert').fadeOut('slow', function () {
            $(this).remove();
        });
    }, 3000);
}

// ==================== التعامل مع تصدير السلة ====================

function exportCart() {
    var phoneNumber = $('#phoneNumber').val();

    if (!phoneNumber) {
        showCartAlert('الرجاء إدخال رقم الهاتف', 'error');
        $('#phoneNumber').focus();
        return;
    }

    // التحقق من صحة رقم الهاتف
    if (!isValidPhoneNumber(phoneNumber)) {
        showCartAlert('رقم الهاتف غير صحيح، يجب أن يبدأ بـ 05 ويتكون من 10 أرقام', 'error');
        return;
    }

    // إنشاء نموذج وإرساله بدلاً من AJAX
    var form = document.createElement('form');
    form.method = 'POST';
    form.action = '/Cart/ExportCart';

    var input = document.createElement('input');
    input.type = 'hidden';
    input.name = 'phoneNumber';
    input.value = phoneNumber;

    form.appendChild(input);
    document.body.appendChild(form);

    showCartAlert('جاري تصدير السلة...', 'info');

    setTimeout(function () {
        form.submit();
    }, 1000);
}

function isValidPhoneNumber(phone) {
    // تحقق بسيط من رقم الهاتف السعودي
    var saudiPhoneRegex = /^(05)[0-9]{8}$/;
    return saudiPhoneRegex.test(phone);
}

// إضافة أنيميشن CSS
$(document).ready(function () {
    $('head').append(`
        <style>
            .quantity-input.updating {
                border-color: #FF6B35;
                box-shadow: 0 0 0 3px rgba(255, 107, 53, 0.2);
            }
            
            @keyframes slideDown {
                from {
                    transform: translateY(-20px);
                    opacity: 0;
                }
                to {
                    transform: translateY(0);
                    opacity: 1;
                }
            }
            
            [dir="rtl"] .cart-alert {
                right: auto;
                left: 20px;
            }
            
            @media (max-width: 768px) {
                .cart-alert {
                    top: 80px;
                    right: 10px;
                    left: 10px;
                    min-width: unset;
                }
            }
        </style>
    `);
});