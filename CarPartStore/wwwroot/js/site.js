// تهيئة المستند
$(document).ready(function () {
    // تحديث عدد العناصر في السلة
    updateCartCount();

    // تهيئة المكونات
    initializeComponents();

    // إعداد أحداث السلة
    setupCartEvents();

    // إعداد أحداث البحث التلقائي
    setupAutoSearch();

    // إعداد الفلتر الجانبي
    setupFilterSidebar();

    // إعداد تأثيرات التصميم الجديد
    setupDesignEffects();
    // إعداد البحث على الجوال بشكل مختلف
    setupMobileSearch();
});

// تهيئة مكونات Bootstrap
function initializeComponents() {
    // Tooltips
    $('[data-bs-toggle="tooltip"]').tooltip({
        trigger: 'hover'
    });

    // Popovers
    $('[data-bs-toggle="popover"]').popover();

    // تفعيل البحث الجوال
    $('#mobileSearchToggle').click(function () {
        $('#mobileSearch').slideToggle(300);
    });
}

// إعداد أحداث السلة
function setupCartEvents() {
    // زيادة الكمية
    $(document).on('click', '.btn-increase', function (e) {
        e.stopPropagation();
        const input = $(this).siblings('.quantity-input');
        let value = parseInt(input.val()) || 0;
        input.val(value + 1);

        // تحديث التأثيرات البصرية
        $(this).addClass('animate__animated animate__pulse');
        setTimeout(() => {
            $(this).removeClass('animate__animated animate__pulse');
        }, 300);
    });

    // تقليل الكمية
    $(document).on('click', '.btn-decrease', function (e) {
        e.stopPropagation();
        const input = $(this).siblings('.quantity-input');
        let value = parseInt(input.val()) || 0;
        if (value > 1) {
            input.val(value - 1);

            // تحديث التأثيرات البصرية
            $(this).addClass('animate__animated animate__pulse');
            setTimeout(() => {
                $(this).removeClass('animate__animated animate__pulse');
            }, 300);
        }
    });
}

// البحث التلقائي
function setupAutoSearch() {
    const searchInput = $('#searchInput');
    const mobileSearchInput = $('#mobileSearchInput');
    const searchClear = $('#searchClear');
    const mobileSearchClear = $('#mobileSearchClear');

    // تهيئة البحث للشاشات الكبيرة
    if (searchInput.length) {
        setupSearchInput(searchInput, '#searchResults');
    }

    // تهيئة البحث للشاشات الصغيرة
    if (mobileSearchInput.length) {
        setupSearchInput(mobileSearchInput, '#mobileSearchResults');
    }

    // زر مسح البحث (للكومبيوتر)
    if (searchClear.length) {
        searchClear.click(function () {
            searchInput.val('').focus();
            hideSearchResults('#searchResults');
        });
    }

    // زر مسح البحث (للموبايل)
    if (mobileSearchClear.length) {
        mobileSearchClear.click(function () {
            mobileSearchInput.val('').focus();
            hideSearchResults('#mobileSearchResults');
        });
    }

    // زر البحث
    $('#searchButton, #mobileSearchButton').click(function () {
        performSearch();
    });

    // البحث عند الضغط على Enter
    $(document).on('keypress', '#searchInput, #mobileSearchInput', function (e) {
        if (e.which === 13) { // Enter key
            performSearch();
            e.preventDefault();
        }
    });
}

// إعداد حقل البحث
function setupSearchInput(inputElement, resultsContainer) {
    let searchTimeout;

    inputElement.on('input', function () {
        clearTimeout(searchTimeout);
        const searchTerm = $(this).val().trim();

        // إخفاء النتائج إذا كان الحقل فارغاً
        if (searchTerm.length === 0) {
            hideSearchResults(resultsContainer);
            return;
        }

        // عرض تحميل
        showLoading(resultsContainer);

        // تأخير البحث لتجنب الطلبات الكثيرة
        searchTimeout = setTimeout(() => {
            performAutoSearch(searchTerm, resultsContainer);
        }, 300);
    });

    // إخفاء النتائج عند النقر خارجها
    $(document).on('click', function (e) {
        if (!$(e.target).closest(inputElement.selector + ', ' + resultsContainer).length) {
            hideSearchResults(resultsContainer);
        }
    });
}

// البحث التلقائي
function performAutoSearch(searchTerm, resultsContainer) {
    if (searchTerm.length < 2) {
        hideSearchResults(resultsContainer);
        return;
    }

    $.ajax({
        url: '/Product/SearchProducts',
        method: 'GET',
        data: { term: searchTerm },
        beforeSend: function () {
            showLoading(resultsContainer);
        },
        success: function (products) {
            displaySearchResults(products, resultsContainer);
        },
        error: function () {
            $(resultsContainer).html(`
                <div class="search-loading">
                    <i class="fas fa-exclamation-triangle text-warning"></i>
                    <p class="mt-2">حدث خطأ في البحث</p>
                </div>
            `);
        }
    });
}

// عرض نتائج البحث
// تحديث دالة عرض نتائج البحث
function displaySearchResults(products, container) {
    const $container = $(container);
    const isRTL = document.dir === 'rtl';

    if (!products || products.length === 0) {
        $container.html(`
            <div class="search-no-results">
                <i class="fas fa-search"></i>
                <h6 class="mt-2 mb-1">${isRTL ? 'لا توجد نتائج' : 'No results found'}</h6>
                <p class="text-muted small">${isRTL ? 'جرب بحثاً مختلفاً' : 'Try different keywords'}</p>
            </div>
        `);
        $container.addClass('show');
        return;
    }

    let resultsHtml = '';

    products.forEach(product => {
        const productName = isRTL ? product.nameAr : product.nameEn;
        const categoryName = isRTL ? product.categoryNameAr : product.categoryNameEn;
        
        resultsHtml += `
            <div class="search-result-item" onclick="goToProduct(${product.id})">
                <img src="${product.imageUrl || 'https://images.unsplash.com/photo-1503376780353-7e6692767b70?ixlib=rb-4.0.3&auto=format&fit=crop&w=100&q=80'}" 
                     class="search-result-image"
                     alt="${productName}"
                     onerror="this.src='https://images.unsplash.com/photo-1503376780353-7e6692767b70?ixlib=rb-4.0.3&auto=format&fit=crop&w=100&q=80'">
                <div class="search-result-info">
                    <div class="search-result-name text-truncate" title="${productName}">
                        ${productName}
                    </div>
                    <div class="search-result-part">
                        <i class="fas fa-hashtag fa-xs"></i>
                        ${product.partNumber || ''}
                    </div>
                    ${categoryName ? `
                        <div class="search-result-category">
                            <i class="fas fa-tag fa-xs"></i>
                            ${categoryName}
                        </div>
                    ` : ''}
                </div>
                <i class="fas fa-chevron-${isRTL ? 'left' : 'right'} text-muted ms-2"></i>
            </div>
        `;
    });

    $container.html(resultsHtml);
    $container.addClass('show');

    // تحديد موقع النتائج
    const inputElement = $container.prev().find('input');
    if (inputElement.length) {
        const inputPosition = inputElement.offset();
        const inputWidth = inputElement.outerWidth();

        $container.css({
            top: inputPosition.top + inputElement.outerHeight() + 5,
            left: inputPosition.left,
            width: inputWidth
        });
    }
}
// إظهار حالة التحميل
function showLoading(container) {
    const isRTL = document.dir === 'rtl';
    $(container).html(`
        <div class="search-loading">
            <i class="fas fa-spinner fa-spin"></i>
            <p class="mt-2">${isRTL ? 'جاري البحث...' : 'Searching...'}</p>
        </div>
    `).addClass('show');
}

// إخفاء نتائج البحث
function hideSearchResults(container) {
    $(container).removeClass('show');
}

// الانتقال إلى صفحة المنتج
function goToProduct(productId) {
    window.location.href = '/Product/Details/' + productId;
}

// البحث الكامل
function performSearch() {
    const searchTerm = $('#searchInput').val() || $('#mobileSearchInput').val();

    if (searchTerm && searchTerm.trim().length > 0) {
        window.location.href = '/Product?search=' + encodeURIComponent(searchTerm.trim());
    }
}

// إعداد الفلتر الجانبي
function setupFilterSidebar() {
    // فتح وإغلاق التصنيفات
    $('#sidebarToggle').click(function () {
        openCategoriesSidebar();
    });

    // زر التصنيفات للموبايل
    $(document).on('click', '#mobileCategoriesBtn', function () {
        openCategoriesSidebar();
    });

    // إغلاق التصنيفات
    $(document).on('click', '.close-sidebar, .sidebar-overlay', function () {
        closeCategoriesSidebar();
    });

    // إغلاق بـ ESC
    $(document).on('keydown', function (e) {
        if (e.key === 'Escape') {
            closeCategoriesSidebar();
        }
    });

    // تطبيق الفلتر
    $(document).on('click', '.apply-filter-btn', function () {
        applyCategoryFilter();
    });

    // تبديل التصنيفات الفرعية
    $(document).on('click', '.category-toggle', function (e) {
        e.stopPropagation();
        toggleSubCategory($(this));
    });
}

// فتح شريط التصنيفات
function openCategoriesSidebar() {
    $('.sidebar-content').addClass('show');
    $('body').append('<div class="sidebar-overlay"></div>');
    $('.sidebar-overlay').fadeIn(300);

    // تحميل التصنيفات إذا لم تكن محملة
    if ($('.categories-list').children().length === 0) {
        loadCategories();
    }
}

// إغلاق شريط التصنيفات
function closeCategoriesSidebar() {
    $('.sidebar-content').removeClass('show');
    $('.sidebar-overlay').fadeOut(300, function () {
        $(this).remove();
    });
}

// تحميل التصنيفات من السيرفر
function loadCategories() {
    const $categoriesList = $('.categories-list');
    const isRTL = document.dir === 'rtl';

    // عرض حالة التحميل
    $categoriesList.html(`
        <div class="text-center py-5">
            <div class="spinner-border text-primary mb-3" style="width: 3rem; height: 3rem;" role="status">
                <span class="visually-hidden">${isRTL ? 'جاري التحميل...' : 'Loading...'}</span>
            </div>
            <p class="text-muted">${isRTL ? 'جاري تحميل التصنيفات...' : 'Loading categories...'}</p>
        </div>
    `);

    // جلب البيانات من السيرفر
    $.ajax({
        url: '/Category/GetCategories',
        method: 'GET',
        dataType: 'json',
        success: function (categories) {
            renderCategories(categories);
        },
        error: function () {
            $categoriesList.html(`
                <div class="empty-categories">
                    <i class="fas fa-exclamation-triangle fa-3x text-warning mb-3"></i>
                    <p class="text-muted">${isRTL ? 'حدث خطأ في تحميل التصنيفات' : 'Error loading categories'}</p>
                    <button class="btn btn-red btn-sm" onclick="loadCategories()">
                        <i class="fas fa-redo me-2"></i>
                        ${isRTL ? 'إعادة المحاولة' : 'Retry'}
                    </button>
                </div>
            `);
        }
    });
}

// عرض التصنيفات
function renderCategories(categories) {
    const $categoriesList = $('.categories-list');
    const isRTL = document.dir === 'rtl';

    if (!categories || categories.length === 0) {
        $categoriesList.html(`
            <div class="empty-categories">
                <i class="fas fa-folder-open fa-3x text-muted mb-3"></i>
                <p class="text-muted">${isRTL ? 'لا توجد تصنيفات' : 'No categories found'}</p>
            </div>
        `);
        return;
    }

    let categoriesHtml = '';

    categories.forEach(category => {
        categoriesHtml += `
            <div class="category-item" data-category-id="${category.id}">
                <a href="/Product?categoryId=${category.id}" class="category-link ${window.location.search.includes(`categoryId=${category.id}`) ? 'active' : ''}">
                    <i class="fas ${category.icon || 'fa-folder'}"></i>
                    <span>${isRTL ? category.nameAr : category.nameEn}</span>
                    <span class="category-count">${category.productCount || 0}</span>
                    ${category.hasSubCategories ?
                `<button class="category-toggle">
                            <i class="fas fa-chevron-down"></i>
                        </button>` : ''
            }
                </a>
                ${category.hasSubCategories ? `
                    <div class="sub-category" style="display: none;">
                        ${(category.subCategories || []).map(sub => `
                            <a href="/Product?categoryId=${sub.id}" class="category-link ${window.location.search.includes(`categoryId=${sub.id}`) ? 'active' : ''}">
                                <i class="fas fa-chevron-right"></i>
                                <span>${isRTL ? sub.nameAr : sub.nameEn}</span>
                                <span class="category-count">${sub.productCount || 0}</span>
                            </a>
                        `).join('')}
                    </div>
                ` : ''}
            </div>
        `;
    });

    $categoriesList.html(categoriesHtml);

    // إضافة زر التصفية
    $categoriesList.append(`
        <button class="apply-filter-btn" onclick="applyCategoryFilter()">
            <i class="fas fa-filter"></i>
            ${isRTL ? 'تصفية المنتجات' : 'Filter Products'}
        </button>
    `);
}

// تبديل التصنيفات الفرعية
function toggleSubCategory($toggleBtn) {
    const $categoryItem = $toggleBtn.closest('.category-item');
    const $subCategory = $categoryItem.find('.sub-category');

    $toggleBtn.toggleClass('rotated');
    $subCategory.slideToggle(300);
}

// تطبيق الفلتر حسب التصنيف
function applyCategoryFilter() {
    const selectedCategory = $('.category-link.active').closest('.category-item').data('category-id');
    const filters = {
        categoryId: selectedCategory || '',
        sortBy: $('#sortSelect').val() || 'newest',
        priceRange: $('#priceRange').val() || 'all'
    };

    // إغلاق التصنيفات
    closeCategoriesSidebar();

    // إعادة تحميل الصفحة مع الفلتر
    const queryString = $.param(filters);
    window.location.href = '/Product?' + queryString;
}

// تأثيرات التصميم الجديد
function setupDesignEffects() {
    // تأثيرات العناصر البصرية
    setupVisualEffects();

    // تأثيرات البطاقات
    setupCardEffects();

    // تأثيرات الأزرار
    setupButtonEffects();
}

// تأثيرات العناصر البصرية
function setupVisualEffects() {
    // تفاعل مع العناصر البصرية عند التمرير
    $(window).scroll(function () {
        const scrollTop = $(this).scrollTop();
        $('.visual-element').css({
            'transform': `rotate(${scrollTop * 0.2}deg)`
        });

        $('.car-icon-circle').css({
            'transform': `translateY(-50%) translateY(${scrollTop * 0.1}px)`
        });
    });
}

// تأثيرات البطاقات
function setupCardEffects() {
    // تأثير عند ظهور البطاقات
    const observerOptions = {
        threshold: 0.1,
        rootMargin: '0px 0px -50px 0px'
    };

    const observer = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                entry.target.classList.add('animate__animated', 'animate__fadeInUp');
                observer.unobserve(entry.target);
            }
        });
    }, observerOptions);

    // مراقبة جميع بطاقات المنتجات
    $('.product-card').each(function () {
        observer.observe(this);
    });
}

// تأثيرات الأزرار
function setupButtonEffects() {
    // تأثيرات أزرار السلة
    $('.btn-add-to-cart').hover(
        function () {
            $(this).find('i').addClass('animate__animated animate__bounce');
        },
        function () {
            $(this).find('i').removeClass('animate__animated animate__bounce');
        }
    );

    // تأثيرات أزرار الكمية
    $('.quantity-btn').hover(
        function () {
            $(this).addClass('animate__animated animate__pulse');
        },
        function () {
            $(this).removeClass('animate__animated animate__pulse');
        }
    );
}

// تحديث عدد العناصر في السلة
function updateCartCount() {
    $.get('/Cart/GetCartCount', function (data) {
        $('.cart-badge').text(data.count || 0);
        $('.cart-total-items').text(data.totalItems || 0);
    }).fail(function () {
        $('.cart-badge').text('0');
    });
}

// إضافة منتج إلى السلة
// إضافة منتج إلى السلة مع الكمية
// تحديث دالة addToCart لتقرأ الكمية الصحيحة
function addToCart(productId) {
    // الحصول على الكمية من حقل الإدخال المرتبط بالمنتج
    const quantityInput = $(`.quantity-input-small[data-product-id="${productId}"]`);
    let quantity = parseInt(quantityInput.val()) || 1;

    // التحقق من أن الكمية صحيحة
    if (quantity < 1) quantity = 1;

    $.ajax({
        url: '/Cart/AddToCart',
        method: 'POST',
        data: {
            productId: productId,
            quantity: quantity
        },
        success: function (response) {
            if (response.success) {
                // عرض رسالة نجاح
                const productName = quantityInput.closest('.product-card-small')
                    .find('.product-title-small').attr('title') || 'المنتج';

                showToast(`تمت إضافة ${quantity} منتج إلى السلة`, 'success');

                // تحديث عداد السلة
                updateCartCount();

                // تأثيرات بصرية
                const button = quantityInput.closest('.quick-actions')
                    .find('.btn-add-to-cart-small');

                button.html('<i class="fas fa-check"></i>');
                button.css('background', 'var(--success-color)');

                quantityInput.val(1);

                setTimeout(() => {
                    button.html('<i class="fas fa-cart-plus"></i>');
                    button.css('background', 'linear-gradient(135deg, var(--primary-color), #FF8B5C)');
                }, 1500);

            } else {
                showToast(response.message || 'حدث خطأ أثناء الإضافة', 'error');
            }
        },
        error: function () {
            showToast('حدث خطأ في الاتصال بالخادم', 'error');
        }
    });
}

// زيادة الكمية
$(document).on('click', '.btn-increase', function () {
    const input = $(this).siblings('.quantity-input-small');
    let currentValue = parseInt(input.val()) || 0;
    input.val(currentValue + 1);

    // تحديث زر الإضافة إذا كان مرئياً
    const addButton = input.closest('.quick-actions').find('.btn-add-to-cart-small');
    if (addButton.html().includes('fa-check')) {
        addButton.html('<i class="fas fa-cart-plus"></i>');
        addButton.css('background', 'linear-gradient(135deg, var(--primary-color), #FF8B5C)');
    }
});

// تقليل الكمية
$(document).on('click', '.btn-decrease', function () {
    const input = $(this).siblings('.quantity-input-small');
    let currentValue = parseInt(input.val()) || 1;

    if (currentValue > 1) {
        input.val(currentValue - 1);
    }

    // تحديث زر الإضافة إذا كان مرئياً
    const addButton = input.closest('.quick-actions').find('.btn-add-to-cart-small');
    if (addButton.html().includes('fa-check')) {
        addButton.html('<i class="fas fa-cart-plus"></i>');
        addButton.css('background', 'linear-gradient(135deg, var(--primary-color), #FF8B5C)');
    }
});

// التحقق من صحة الكمية عند التغيير اليدوي
$(document).on('change', '.quantity-input-small', function () {
    let value = parseInt($(this).val()) || 1;

    if (value < 1) {
        value = 1;
        $(this).val(1);
    }

    // تحديث زر الإضافة إذا كان مرئياً
    const addButton = $(this).closest('.quick-actions').find('.btn-add-to-cart-small');
    if (addButton.html().includes('fa-check')) {
        addButton.html('<i class="fas fa-cart-plus"></i>');
        addButton.css('background', 'linear-gradient(135deg, var(--primary-color), #FF8B5C)');
    }
});

// عرض رسالة Toast
function showToast(message, type = 'info') {
    // إزالة أي رسائل سابقة
    $('.custom-toast').remove();

    const toastId = 'toast-' + Date.now();
    const toastClass = type === 'success' ? 'bg-success' :
        type === 'error' ? 'bg-danger' :
            type === 'warning' ? 'bg-warning' : 'bg-info';

    const toastHtml = `
        <div id="${toastId}" class="custom-toast position-fixed ${toastClass} text-white p-3 rounded shadow-lg animate__animated animate__fadeInUp"
             style="bottom: 20px; ${document.dir === 'rtl' ? 'left: 20px' : 'right: 20px'}; z-index: 9999; max-width: 300px;">
            <div class="d-flex align-items-center">
                <i class="fas ${type === 'success' ? 'fa-check-circle' :
            type === 'error' ? 'fa-times-circle' :
                type === 'warning' ? 'fa-exclamation-triangle' : 'fa-info-circle'} me-2"></i>
                <span>${message}</span>
            </div>
        </div>
    `;

    $('body').append(toastHtml);

    setTimeout(() => {
        $('#' + toastId).addClass('animate__fadeOutDown');
        setTimeout(() => {
            $('#' + toastId).remove();
        }, 300);
    }, 3000);
}

// رسوم متحركة لأيقونة السلة
function animateCartIcon() {
    const cartIcon = $('.cart-icon');
    const cartBadge = $('.cart-badge');

    // اهتزاز الأيقونة
    cartIcon.addClass('animate__animated animate__tada');

    // تأثير النبض للبادج
    cartBadge.addClass('animate__animated animate__pulse');

    setTimeout(() => {
        cartIcon.removeClass('animate__animated animate__tada');
        cartBadge.removeClass('animate__animated animate__pulse');
    }, 1000);
}

// تبديل اللغة
$('.lang-switcher').click(function () {
    const lang = $(this).data('lang');
    const returnUrl = window.location.pathname + window.location.search;

    $.post('/Home/SetLanguage', {
        culture: lang,
        returnUrl: returnUrl
    }, function () {
        location.reload();
    }).fail(function () {
        showToast('حدث خطأ أثناء تغيير اللغة', 'error');
    });
});

// نسخ رقم القطعة
function copyPartNumber(partNumber) {
    navigator.clipboard.writeText(partNumber).then(function () {
        showToast('تم نسخ رقم القطعة: ' + partNumber, 'success');
    }).catch(function () {
        showToast('تعذر نسخ رقم القطعة', 'error');
    });
}

// البحث التلقائي
function performAutoSearch(searchTerm, resultsContainer) {
    if (searchTerm.length < 2) {
        hideSearchResults(resultsContainer);
        return;
    }

    $.ajax({
        url: '/Product/SearchProducts',
        method: 'GET',
        data: {
            term: searchTerm,
            autoComplete: true  // إضافة هذه المعلمة
        },
        beforeSend: function () {
            showLoading(resultsContainer);
        },
        success: function (products) {
            displaySearchResults(products, resultsContainer);
        },
        error: function () {
            $(resultsContainer).html(`
                <div class="search-loading">
                    <i class="fas fa-exclamation-triangle text-warning"></i>
                    <p class="mt-2">حدث خطأ في البحث</p>
                </div>
            `);
        }
    });
}


