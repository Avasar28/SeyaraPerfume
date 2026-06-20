// Seyara Admin Portal Script
console.log("Seyara Admin Portal Assets Active.");

$(document).ready(function () {
    // Mobile sidebar toggle handler
    const $sidebar = $('#sidebarMenu');
    const $overlay = $('#sidebarOverlay');

    function openSidebar() {
        $sidebar.addClass('show');
        $overlay.addClass('show');
        $('body').css('overflow', 'hidden'); // Prevent background scrolling
    }

    function closeSidebar() {
        $sidebar.removeClass('show');
        $overlay.removeClass('show');
        $('body').css('overflow', '');
    }

    // Toggle button click (hamburger, close buttons, etc.)
    $(document).on('click', '.sidebar-toggle-btn, #adminSidebarToggle, #adminSidebarClose', function (e) {
        e.preventDefault();
        if ($sidebar.hasClass('show')) {
            closeSidebar();
        } else {
            openSidebar();
        }
    });

    // Close on overlay click
    $(document).on('click', '#sidebarOverlay, #adminSidebarOverlay', function () {
        closeSidebar();
    });

    // Close on navigation link or button click inside sidebar on mobile
    $sidebar.find('.nav-link, .btn').on('click', function () {
        if (window.innerWidth < 768) {
            closeSidebar();
        }
    });
});
