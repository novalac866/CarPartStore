// البحث التلقائي في الصفحة الحالية - يعمل فقط في صفحة المنتجات
$(document).ready(function () {
    // التحقق من وجود عناصر البحث
    if ($('#pageLiveSearch').length > 0 && $('.product-card-small').length > 0) {
        initializePageSearch();
    }
});

// تهيئة البحث في الصفحة
function initializePageSearch() {
    const searchInput = $('#pageLiveSearch');
    const clearButton = $('#clearPageSearch');
    const productsGrid = $('#productsGrid');
    const noResultsMessage = $('#noResultsMessage');
    const searchStatusBar = $('#searchStatusBar');
    const resultsCount = $('#resultsCount');
    const currentSearchTerm = $('#currentSearchTerm');
    const resetSearch = $('#resetSearch');
    const suggestionTags = $('.suggestion-tag');

    // تخزين جميع المنتجات الأصلية
    let allProducts = [];

    // جمع بيانات المنتجات عند تحميل الصفحة
    function collectProductData() {
        allProducts = [];
        $('.product-card-small').each(function () {
            const $this = $(this);
            const product = {
                element: $this,
                nameAr: $this.find('.product-title-small').attr('title') || $this.find('.product-title-small').text(),
                nameEn: $this.find('.product-title-small').attr('title') || $this.find('.product-title-small').text(),
                partNumber: $this.find('.product-part-small strong').text().trim() || '',
                category: $this.find('.badge').text().trim()
            };
            allProducts.push(product);
        });
        console.log(`تم جمع ${allProducts.length} منتج للبحث في الصفحة الحالية`);
    }

    // جمع البيانات عند تحميل الصفحة
    setTimeout(() => {
        collectProductData();
    }, 500);

    // إظهار/إخفاء زر المسح
    searchInput.on('input', function () {
        const hasText = $(this).val().trim().length > 0;
        clearButton.toggle(hasText);

        // إجراء البحث عند الكتابة
        performPageSearch($(this).val().trim());
    });

    // زر مسح البحث
    clearButton.click(function () {
        searchInput.val('').focus();
        $(this).hide();
        resetPageSearch();
    });

    // زر إعادة تعيين البحث
    resetSearch.click(function () {
        searchInput.val('');
        clearButton.hide();
        resetPageSearch();
    });

    // اقتراحات البحث السريعة
    suggestionTags.click(function () {
        const term = $(this).data('term');
        searchInput.val(term);
        clearButton.show();
        performPageSearch(term);
        searchInput.focus();
    });

    // البحث في الصفحة الحالية
    function performPageSearch(searchTerm) {
        if (!searchTerm || searchTerm.trim().length === 0) {
            resetPageSearch();
            return;
        }

        currentSearchTerm.text(searchTerm);

        // عرض شريط الحالة
        searchStatusBar.removeClass('d-none');

        // إخفاء جميع المنتجات أولاً
        $('.product-card-small').hide();
        noResultsMessage.addClass('d-none');

        // البحث في البيانات المحلية
        let matchedProducts = [];
        const searchLower = searchTerm.toLowerCase();

        allProducts.forEach(product => {
            let isMatch = false;

            // البحث في الاسم العربي
            if (product.nameAr && product.nameAr.toLowerCase().includes(searchLower)) {
                isMatch = true;
            }

            // البحث في الاسم الإنجليزي
            if (product.nameEn && product.nameEn.toLowerCase().includes(searchLower)) {
                isMatch = true;
            }

            // البحث في رقم القطعة
            if (product.partNumber && product.partNumber.toLowerCase().includes(searchLower)) {
                isMatch = true;
            }

            // البحث في التصنيف
            if (product.category && product.category.toLowerCase().includes(searchLower)) {
                isMatch = true;
            }

            if (isMatch) {
                matchedProducts.push(product);
                product.element.show().addClass('search-match-highlight');

                // إزالة التمييز بعد ثانية
                setTimeout(() => {
                    product.element.removeClass('search-match-highlight');
                }, 1000);
            } else {
                product.element.hide();
            }
        });

        // تحديث العداد
        resultsCount.text(matchedProducts.length);

        // إذا لم توجد نتائج
        if (matchedProducts.length === 0) {
            noResultsMessage.removeClass('d-none');
            if (productsGrid.length > 0) {
                productsGrid.addClass('d-none');
            }
        } else {
            noResultsMessage.addClass('d-none');
            if (productsGrid.length > 0) {
                productsGrid.removeClass('d-none');
            }
        }

        // إخفاء ترقيم الصفحات أثناء البحث
        $('.pagination-small, .pagination').addClass('d-none');
    }

    // إعادة تعيين البحث
    function resetPageSearch() {
        // إظهار جميع المنتجات
        $('.product-card-small').show().removeClass('search-match-highlight');

        // إخفاء رسالة لا توجد نتائج
        noResultsMessage.addClass('d-none');

        // إظهار شبكة المنتجات
        if (productsGrid.length > 0) {
            productsGrid.removeClass('d-none');
        }

        // إخفاء شريط الحالة
        searchStatusBar.addClass('d-none');

        // إظهار ترقيم الصفحات
        $('.pagination-small, .pagination').removeClass('d-none');
    }

    // البحث عند الضغط على Enter
    searchInput.on('keypress', function (e) {
        if (e.which === 13) { // Enter key
            e.preventDefault();
            performPageSearch($(this).val().trim());
        }
    });
}

// دالة إضافية: التمرير إلى نتائج البحث
function scrollToSearchResults() {
    const searchStatusBar = $('#searchStatusBar');
    if (searchStatusBar.is(':visible')) {
        $('html, body').animate({
            scrollTop: searchStatusBar.offset().top - 100
        }, 500);
    }
}

// دالة لإضافة منتج إلى السلة
function addToCart(productId) {
    const quantityInput = $(`.quantity-input-small[data-product-id="${productId}"]`);
    let quantity = parseInt(quantityInput.val()) || 1;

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
                showToast(`تمت إضافة ${quantity} منتج إلى السلة`, 'success');
                updateCartCount();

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

// نسخ رقم القطعة
function copyPartNumber(partNumber) {
    navigator.clipboard.writeText(partNumber).then(function () {
        showToast('تم نسخ رقم القطعة: ' + partNumber, 'success');
    }).catch(function () {
        showToast('تعذر نسخ رقم القطعة', 'error');
    });
}