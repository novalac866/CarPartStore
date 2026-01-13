// Menu Functionality - Dynamic Loading
document.addEventListener('DOMContentLoaded', function () {
    // Menu Elements
    const mobileMenuToggle = document.getElementById('mobileMenuToggle');
    const desktopMenuToggle = document.getElementById('desktopMenuToggle');
    const menuClose = document.getElementById('menuClose');
    const sideMenu = document.getElementById('sideMenu');
    const menuOverlay = document.getElementById('menuOverlay');
    const sideMenuContent = document.getElementById('sideMenuContent');

    // Check if menu elements exist
    if (!sideMenu) return;

    // Menu state
    let isMenuOpen = false;
    let isMenuLoaded = false;

    // Open menu function
    function openMenu() {
        sideMenu.classList.add('open');
        menuOverlay.classList.add('show');
        document.body.style.overflow = 'hidden';
        isMenuOpen = true;

        // Load menu content if not loaded yet
        if (!isMenuLoaded) {
            loadMenuContent();
        }

        // Add active class to toggle buttons
        if (mobileMenuToggle) mobileMenuToggle.classList.add('active');
        if (desktopMenuToggle) desktopMenuToggle.classList.add('active');
    }

    // Close menu function
    function closeMenu() {
        sideMenu.classList.remove('open');
        menuOverlay.classList.remove('show');
        document.body.style.overflow = '';
        isMenuOpen = false;

        // Remove active class from toggle buttons
        if (mobileMenuToggle) mobileMenuToggle.classList.remove('active');
        if (desktopMenuToggle) desktopMenuToggle.classList.remove('active');
    }

    // Toggle menu function
    function toggleMenu() {
        if (isMenuOpen) {
            closeMenu();
        } else {
            openMenu();
        }
    }

    // Load menu content dynamically
    function loadMenuContent() {
        // Show loading state
        sideMenuContent.innerHTML = `
            <div class="text-center py-5">
                <div class="spinner-border text-orange" role="status">
                    <span class="visually-hidden">@(isRTL ? "جاري التحميل..." : "Loading...")</span>
                </div>
                <p class="mt-3 text-muted">@(isRTL ? "جاري تحميل القائمة..." : "Loading menu...")</p>
            </div>
        `;

        // Simulate loading delay (you can replace this with actual API call)
        setTimeout(() => {
            // This is where you would normally fetch menu data from server
            // For now, we'll use empty state or you can add your menu items here

            const isRTL = document.documentElement.getAttribute('dir') === 'rtl';

            // Empty state for now - You will populate this later
            sideMenuContent.innerHTML = `
                <div class="side-menu-empty">
                    <div class="side-menu-empty-icon">
                        <i class="fas fa-bars"></i>
                    </div>
                    <h6 class="side-menu-empty-title">
                        ${isRTL ? 'القائمة فارغة' : 'Menu is Empty'}
                    </h6>
                    <p class="side-menu-empty-text">
                        ${isRTL ? 'سيتم إضافة محتوى القائمة قريباً' : 'Menu content will be added soon'}
                    </p>
                    <button class="side-menu-empty-btn" onclick="window.location.href='/'">
                        ${isRTL ? 'العودة للرئيسية' : 'Back to Home'}
                    </button>
                </div>
            `;

            isMenuLoaded = true;

            // Add event listeners to menu items after loading
            addMenuItemsListeners();

        }, 800); // Simulate 800ms loading time
    }

    // Add event listeners to menu items (when loaded)
    function addMenuItemsListeners() {
        const menuItems = sideMenuContent.querySelectorAll('a');
        menuItems.forEach(item => {
            item.addEventListener('click', function () {
                // Close menu after clicking on item (optional)
                setTimeout(closeMenu, 300);
            });
        });
    }

    // Event Listeners
    // Mobile menu toggle
    if (mobileMenuToggle) {
        mobileMenuToggle.addEventListener('click', function (e) {
            e.stopPropagation();
            toggleMenu();
        });
    }

    // Desktop menu toggle
    if (desktopMenuToggle) {
        desktopMenuToggle.addEventListener('click', function (e) {
            e.stopPropagation();
            toggleMenu();
        });
    }

    // Close menu button
    if (menuClose) {
        menuClose.addEventListener('click', function (e) {
            e.stopPropagation();
            closeMenu();
        });
    }

    // Close menu on overlay click
    if (menuOverlay) {
        menuOverlay.addEventListener('click', function (e) {
            if (e.target === menuOverlay) {
                closeMenu();
            }
        });
    }

    // Close menu with Escape key
    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape' && isMenuOpen) {
            closeMenu();
        }
    });

    // Prevent menu from closing when clicking inside
    sideMenu.addEventListener('click', function (e) {
        e.stopPropagation();
    });

    // Handle window resize
    window.addEventListener('resize', function () {
        // Close menu on mobile when resizing to desktop (optional)
        if (window.innerWidth >= 992 && isMenuOpen) {
            closeMenu();
        }
    });

    // Language switcher functionality
    const langSwitchers = document.querySelectorAll('.lang-switcher');
    langSwitchers.forEach(switcher => {
        switcher.addEventListener('click', function (e) {
            e.preventDefault();
            const lang = this.getAttribute('data-lang');
            switchLanguage(lang);
        });
    });

    function switchLanguage(lang) {
        // Implement your language switching logic here
        console.log('Switching to language:', lang);
        closeMenu();
    }

    // Cart functionality
    function updateCartBadge(count) {
        const cartBadge = document.querySelector('.cart-badge');
        if (cartBadge) {
            cartBadge.textContent = count;
            cartBadge.style.display = count > 0 ? 'flex' : 'none';
        }
    }

    // Initialize cart badge
    updateCartBadge(0);

    // Function to populate menu dynamically (you can call this later)
    window.populateSideMenu = function (menuData) {
        if (!sideMenuContent) return;

        let menuHTML = '<ul class="side-menu-list">';

        menuData.forEach(item => {
            menuHTML += `
                <li>
                    <a href="${item.url}" class="side-menu-item">
                        <i class="${item.icon}"></i>
                        <span>${item.title}</span>
                    </a>
                </li>
            `;
        });

        menuHTML += '</ul>';
        sideMenuContent.innerHTML = menuHTML;
        isMenuLoaded = true;
        addMenuItemsListeners();
    };
});