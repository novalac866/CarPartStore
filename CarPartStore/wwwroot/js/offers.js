// متغيرات عامة
const currentLang = document.documentElement.lang === 'ar' ? 'ar' : 'en';

// تهيئة الصفحة
document.addEventListener('DOMContentLoaded', function () {
    initializeQuantityControls();
    initializeAddToCartButtons();
    initializeImageErrorHandling();
    setupNotifications();
    updateCountdownTimers();

    // تحديث المؤقتات كل دقيقة
    setInterval(updateCountdownTimers, 60000);

    // التحقق الأولي من صلاحية العروض
    checkAllOffersValidity();
});
// في ملف offers.js، أضف هذه الوظيفة بعد DOMContentLoaded
function optimizeImageDisplay() {
    const images = document.querySelectorAll('.offer-image');

    images.forEach(img => {
        // إضافة class للصور المحددة
        if (img.src.includes('.png')) {
            img.style.backgroundColor = 'white';
            img.style.padding = '15px';
            img.style.borderRadius = '10px';
        }

        // التحقق من تحميل الصورة
        if (img.complete) {
            adjustImageSize(img);
        } else {
            img.addEventListener('load', () => adjustImageSize(img));
        }
    });
}

function adjustImageSize(img) {
    const container = img.parentElement;
    const containerWidth = container.clientWidth;
    const containerHeight = container.clientHeight;
    const imgWidth = img.naturalWidth;
    const imgHeight = img.naturalHeight;

    // إضافة class بناءً على حجم الصورة
    if (imgWidth < 300 || imgHeight < 300) {
        img.classList.add('small-image');
    }

    // إضافة تأثير تحميل
    img.classList.add('loaded');

    // ضبط الخلفية للصور الصغيرة
    if (imgWidth < containerWidth * 0.5 || imgHeight < containerHeight * 0.5) {
        img.style.backgroundColor = 'rgba(30, 41, 59, 0.8)';
        img.style.padding = '20px';
    }
}

// استدعاء الوظيفة في تهيئة الصفحة
document.addEventListener('DOMContentLoaded', function () {
    // ... الكود الحالي ...
    optimizeImageDisplay();
    // ... باقي الكود ...
});
// التحقق من صلاحية جميع العروض
function checkAllOffersValidity() {
    document.querySelectorAll('.offer-card').forEach(card => {
        const expiryDate = card.dataset.expiry;
        if (expiryDate) {
            const expiry = new Date(expiryDate);
            const now = new Date();

            if (expiry < now) {
                updateExpiredCard(card);
            }
        }
    });
}

// تهيئة عناصر التحكم في الكمية
function initializeQuantityControls() {
    document.querySelectorAll('.qty-btn').forEach(button => {
        button.addEventListener('click', handleQuantityButtonClick);
    });

    document.querySelectorAll('.qty-input').forEach(input => {
        input.addEventListener('change', handleQuantityInputChange);
        input.addEventListener('input', handleQuantityInput);
    });
}

// التعامل مع نقرات أزرار الكمية
function handleQuantityButtonClick() {
    const wrapper = this.closest('.quantity-controls');
    const input = wrapper.querySelector('.qty-input');
    const max = parseInt(input.max) || 99;
    const min = parseInt(input.min) || 1;
    let currentValue = parseInt(input.value) || min;

    if (this.classList.contains('plus')) {
        currentValue = Math.min(currentValue + 1, max);
    } else if (this.classList.contains('minus')) {
        currentValue = Math.max(currentValue - 1, min);
    }

    input.value = currentValue;

    // التأثير المرئي
    this.style.transform = 'scale(0.9)';
    setTimeout(() => {
        this.style.transform = '';
    }, 150);
}

// التعامل مع تغيير قيمة الكمية
function handleQuantityInputChange() {
    const max = parseInt(this.max) || 99;
    const min = parseInt(this.min) || 1;
    let value = parseInt(this.value) || min;

    if (value < min) value = min;
    if (value > max) value = max;

    this.value = value;
}

// التحقق من إدخال الكمية
function handleQuantityInput(e) {
    const value = e.target.value;
    if (!/^\d*$/.test(value)) {
        e.target.value = e.target.value.replace(/[^\d]/g, '');
    }
}

// تهيئة أزرار إضافة إلى السلة
function initializeAddToCartButtons() {
    document.querySelectorAll('.add-to-cart-btn:not(:disabled)').forEach(button => {
        button.addEventListener('click', handleAddToCart);
    });
}

// التعامل مع إضافة المنتج إلى السلة
async function handleAddToCart() {
    const productId = this.dataset.productId;
    const offerId = this.dataset.offerId;
    const quantity = this.closest('.offer-footer')
        .querySelector('.qty-input')?.value || '1';

    if (!productId) {
        showNotification(
            currentLang === 'ar' ? 'خطأ: المنتج غير موجود' : 'Error: Product not found',
            'error'
        );
        return;
    }

    // تأثير الضغط
    const originalBackground = this.style.background;
    const originalContent = this.innerHTML;

    this.style.transform = 'scale(0.95)';
    this.disabled = true;

    try {
        const response = await fetch('/Cart/AddToCart', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/x-www-form-urlencoded',
            },
            body: new URLSearchParams({
                productId: productId,
                quantity: quantity
            })
        });

        if (response.ok) {
            // تأثير النجاح
            this.innerHTML = currentLang === 'ar'
                ? '<i class="fas fa-check"></i> تم الإضافة!'
                : '<i class="fas fa-check"></i> Added!';
            this.style.background = 'linear-gradient(135deg, #10b981 0%, #059669 100%)';

            // إشعار النجاح
            showNotification(
                currentLang === 'ar'
                    ? 'تمت إضافة المنتج إلى سلة التسوق بنجاح!'
                    : 'Product added to cart successfully!',
                'success'
            );

            // تحديث عداد السلة لو موجود
            updateCartCounter();

        } else {
            throw new Error('فشل الإضافة');
        }
    } catch (error) {
        console.error('Error adding to cart:', error);
        showNotification(
            currentLang === 'ar'
                ? 'حدث خطأ أثناء إضافة المنتج إلى السلة'
                : 'Error adding product to cart',
            'error'
        );
    } finally {
        // استعادة الحالة الأصلية بعد تأخير
        setTimeout(() => {
            this.innerHTML = originalContent;
            this.style.background = originalBackground;
            this.style.transform = '';
            this.disabled = false;
        }, 1500);
    }
}

// تحديث عداد السلة
function updateCartCounter() {
    // يمكن تحديث هذا الجزء بناءً على بنية موقعك
    const cartCounter = document.querySelector('.cart-counter, .cart-count, [data-cart-count]');
    if (cartCounter) {
        const currentCount = parseInt(cartCounter.textContent) || 0;
        cartCounter.textContent = currentCount + 1;
        cartCounter.classList.add('pulse');
        setTimeout(() => cartCounter.classList.remove('pulse'), 500);
    }
}

// تهيئة معالجة أخطاء الصور
function initializeImageErrorHandling() {
    document.querySelectorAll('.offer-image').forEach(img => {
        img.addEventListener('error', function () {
            const container = this.parentElement;
            container.innerHTML = `
                <div class="default-offer-image">
                    <i class="fas fa-gift"></i>
                </div>
            `;
        });
    });
}

// إعداد نظام الإشعارات
function setupNotifications() {
    // إنشاء حاوية الإشعارات
    const notificationContainer = document.createElement('div');
    notificationContainer.id = 'notification-container';
    notificationContainer.style.cssText = `
        position: fixed;
        top: 20px;
        right: 20px;
        z-index: 9999;
        max-width: 350px;
    `;
    document.body.appendChild(notificationContainer);
}

// عرض الإشعارات
function showNotification(message, type = 'success') {
    const container = document.getElementById('notification-container');
    if (!container) return;

    const notification = document.createElement('div');
    notification.className = `notification notification-${type}`;

    const icons = {
        success: 'fa-check-circle',
        error: 'fa-exclamation-circle',
        warning: 'fa-exclamation-triangle',
        info: 'fa-info-circle'
    };

    const colors = {
        success: '#10b981',
        error: '#dc2626',
        warning: '#f59e0b',
        info: '#3b82f6'
    };

    notification.style.cssText = `
        background: ${colors[type]};
        color: white;
        padding: 15px 20px;
        border-radius: 10px;
        margin-bottom: 10px;
        box-shadow: 0 5px 20px rgba(0,0,0,0.15);
        display: flex;
        align-items: center;
        gap: 12px;
        animation: slideIn 0.3s ease, fadeOut 0.3s ease 2.7s forwards;
        transform-origin: top right;
    `;

    notification.innerHTML = `
        <i class="fas ${icons[type]}" style="font-size: 1.2rem;"></i>
        <span style="flex: 1;">${message}</span>
        <button class="notification-close" style="background: none; border: none; color: white; cursor: pointer; font-size: 1rem;">
            <i class="fas fa-times"></i>
        </button>
    `;

    container.appendChild(notification);

    // إضافة زر الإغلاق
    const closeBtn = notification.querySelector('.notification-close');
    closeBtn.addEventListener('click', () => {
        notification.style.animation = 'fadeOut 0.3s ease forwards';
        setTimeout(() => notification.remove(), 300);
    });

    // إزالة تلقائية بعد 3 ثوان
    setTimeout(() => {
        if (notification.parentElement) {
            notification.style.animation = 'fadeOut 0.3s ease forwards';
            setTimeout(() => notification.remove(), 300);
        }
    }, 3000);
}

// تحديث المؤقتات العد التنازلي
function updateCountdownTimers() {
    document.querySelectorAll('.countdown-timer').forEach(timer => {
        const expiryAttr = timer.dataset.expiry;
        if (!expiryAttr) return;

        const expiry = new Date(expiryAttr);
        const now = new Date();
        const timeLeft = expiry - now;

        if (timeLeft > 0) {
            const days = Math.floor(timeLeft / (1000 * 60 * 60 * 24));
            const hours = Math.floor((timeLeft % (1000 * 60 * 60 * 24)) / (1000 * 60 * 60));
            const minutes = Math.floor((timeLeft % (1000 * 60 * 60)) / (1000 * 60));

            let text = '';
            if (currentLang === 'ar') {
                if (days > 0) {
                    text = `${days} يوم ${hours} ساعة متبقة`;
                } else if (hours > 0) {
                    text = `${hours} ساعة ${minutes} دقيقة متبقية`;
                } else {
                    text = `${minutes} دقيقة متبقية`;
                }
            } else {
                if (days > 0) {
                    text = `${days} day(s) ${hours} hour(s) left`;
                } else if (hours > 0) {
                    text = `${hours} hour(s) ${minutes} minute(s) left`;
                } else {
                    text = `${minutes} minute(s) left`;
                }
            }

            timer.querySelector('.time-left').textContent = text;

            // تغيير اللون عند الاقتراب من الانتهاء
            if (days === 0 && hours < 1) {
                timer.style.background = 'linear-gradient(135deg, #f59e0b 0%, #f97316 100%)';
            } else {
                timer.style.background = 'linear-gradient(135deg, #10b981 0%, #059669 100%)';
            }
        } else {
            // تحديث البطاقة إذا انتهى العرض
            const card = timer.closest('.offer-card');
            updateExpiredCard(card);
        }
    });
}

// تحديث البطاقة المنتهية
function updateExpiredCard(card) {
    // تحديث الفئة
    card.classList.add('expired-card');

    // إزالة المؤقت
    const timerElement = card.querySelector('.countdown-timer');
    if (timerElement) timerElement.remove();

    // تحديث الحالة
    const statusElement = card.querySelector('.status-text');
    if (statusElement) {
        statusElement.innerHTML = currentLang === 'ar'
            ? '<span class="expired-badge"><i class="fas fa-clock"></i> منتهي</span>'
            : '<span class="expired-badge"><i class="fas fa-clock"></i> Expired</span>';
    }

    // تحديث زر الإضافة إلى السلة
    const addToCartBtn = card.querySelector('.add-to-cart-btn');
    if (addToCartBtn) {
        addToCartBtn.disabled = true;
        addToCartBtn.classList.remove('add-to-cart-btn');
        addToCartBtn.classList.add('expired-offer-btn');
        addToCartBtn.innerHTML = currentLang === 'ar'
            ? '<i class="fas fa-times-circle"></i><span class="btn-text">العرض منتهي</span>'
            : '<i class="fas fa-times-circle"></i><span class="btn-text">Offer Expired</span>';
    }

    // إزالة عناصر التحكم في الكمية
    const quantityControls = card.querySelector('.quantity-controls');
    if (quantityControls) {
        quantityControls.remove();
    }
}

// أنيميشن لعداد السلة
const style = document.createElement('style');
style.textContent = `
    @keyframes pulse {
        0% { transform: scale(1); }
        50% { transform: scale(1.2); }
        100% { transform: scale(1); }
    }
    
    .pulse {
        animation: pulse 0.5s ease;
    }
    
    /* أنيميشن الإشعارات */
    @keyframes slideIn {
        from { transform: translateX(100%) scale(0.8); opacity: 0; }
        to { transform: translateX(0) scale(1); opacity: 1; }
    }
    
    @keyframes fadeOut {
        from { opacity: 1; transform: scale(1); }
        to { opacity: 0; transform: scale(0.8); }
    }
`;
document.head.appendChild(style);

// إضافة تأثيرات hover إضافية
document.querySelectorAll('.offer-card:not(.expired-card)').forEach(card => {
    card.addEventListener('mouseenter', () => {
        card.style.zIndex = '10';
    });

    card.addEventListener('mouseleave', () => {
        card.style.zIndex = '';
    });
});