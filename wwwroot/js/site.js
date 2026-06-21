// SEYARA CUSTOM E-COMMERCE JAVASCRIPT

$(document).ready(function () {
    // 1. Product Card Size Toggle Handler
    $(document).on('click', '.size-options-container .size-badge', function () {
        const $badge = $(this);
        if ($badge.hasClass('active')) return;

        const $card = $badge.closest('.product-card');
        
        // Update size selection active class
        $card.find('.size-badge').removeClass('active');
        $badge.addClass('active');

        // Extract price parameters
        const originalPrice = $badge.attr('data-orig');
        const salePrice = $badge.attr('data-sale');
        const discountText = $badge.attr('data-discount');
        const sizeValue = $badge.attr('data-size');
        const stock = parseInt($badge.attr('data-stock')) || 0;

        // Modify prices text
        $card.find('.orig-price-display').text(originalPrice);
        $card.find('.sale-price-display').text(salePrice);

        // Modify float discount indicator
        $card.find('.discount-badge').text(discountText);

        // Update cart form inputs
        $card.find('.selected-volume-input').val(sizeValue);

        // Handle out of stock state
        const $cartBtn = $card.find('.add-to-cart-form button[type="submit"]');
        if (stock <= 0) {
            $cartBtn.prop('disabled', true).text('Out of Stock');
        } else {
            $cartBtn.prop('disabled', false).text('Add to Bag');
        }
    });

    // 2. Smooth Scrolling to anchor tags
    $('a[href^="#"]').on('click', function (e) {
        var target = $(this.getAttribute('href'));
        if (target.length) {
            e.preventDefault();
            $('html, body').stop().animate({
                scrollTop: target.offset().top - 80
            }, 800);
        }
    });

    // 3. Dynamic AJAX Product Filtering & Sorting
    if ($('.filter-form').length) {
        
        function fetchFilteredProducts() {
            // Determine active form based on viewport layout
            const isMobile = window.innerWidth < 992;
            const formSelector = isMobile ? '#mobileFilterForm' : '#desktopFilterForm';
            
            // Serialize filter criteria parameters
            let formData = $(formSelector).serializeArray();
            
            // Append sort parameters
            formData.push({ name: 'sortBy', value: $('#sortBy').val() });
            
            // Execute AJAX request
            $.ajax({
                url: '/Product/Index',
                type: 'GET',
                data: formData,
                headers: { 'X-Requested-With': 'XMLHttpRequest' },
                success: function (result) {
                    // Swap product grid content
                    $('#product-grid-container').html(result);
                    
                    // Recalculate dynamic item count
                    const count = $('#product-grid-container').find('.product-card').length;
                    $('#product-count').text(count);
                },
                error: function () {
                    console.error("Seyara AJAX catalog filter retrieval failed.");
                }
            });
        }

        // Bind Checkbox and Radio input events
        $(document).on('change', '.filter-checkbox', fetchFilteredProducts);

        // Bind Sorting dropdown changes
        $('#sortBy').on('change', fetchFilteredProducts);

        // Bind Debounced Search input changes
        let searchTimeout;
        $(document).on('input', '.search-input', function () {
            const val = $(this).val();
            // Sync desktop and mobile search fields
            $('.search-input').not(this).val(val);
            
            clearTimeout(searchTimeout);
            searchTimeout = setTimeout(fetchFilteredProducts, 450);
        });

        // Bind Price Range slider changes
        $(document).on('input', '.price-range-slider', function () {
            const val = $(this).val();
            // Sync sliders, values, labels
            $('.price-range-slider').val(val);
            $('.price-val-label').text(val);
            $('.max-price-input').val(val);
        });

        $(document).on('change', '.price-range-slider', fetchFilteredProducts);
    }

    // 4. Product Detail Page (PDP) Interactive Features
    // A. Thumbnail image switcher
    $(document).on('click', '.thumbnail-img', function () {
        const $thumb = $(this);
        if ($thumb.hasClass('active')) return;

        $('.thumbnail-img').removeClass('active');
        $thumb.addClass('active');

        const newSrc = $thumb.attr('src');
        $('#main-product-image').fadeOut(150, function () {
            $(this).attr('src', newSrc).fadeIn(150);
        });
    });

    // B. Quantity Increment / Decrement
    $(document).on('click', '.qty-btn', function () {
        const $btn = $(this);
        const action = $btn.attr('data-action');
        const $input = $('.qty-input');
        let currentVal = parseInt($input.val()) || 1;

        if (action === 'plus') {
            if (currentVal < 10) {
                currentVal++;
            }
        } else if (action === 'minus') {
            if (currentVal > 1) {
                currentVal--;
            }
        }
        $input.val(currentVal);
        $('#pdp-quantity-hidden').val(currentVal);
    });

    $(document).on('change', '.qty-input', function () {
        const $input = $(this);
        let val = parseInt($input.val());
        if (isNaN(val) || val < 1) val = 1;
        if (val > 10) val = 10;
        $input.val(val);
        $('#pdp-quantity-hidden').val(val);
    });

    // C. PDP Size Selection Toggle
    $(document).on('click', '.pdp-size-options .size-badge', function () {
        const $badge = $(this);
        if ($badge.hasClass('active')) return;

        $('.pdp-size-options .size-badge').removeClass('active');
        $badge.addClass('active');

        const originalPrice = $badge.attr('data-orig');
        const salePrice = $badge.attr('data-sale');
        const discount = $badge.attr('data-discount');
        const stockVal = parseInt($badge.attr('data-stock')) || 0;
        const sku = $badge.attr('data-sku');
        const sizeValue = $badge.attr('data-size');

        // Update PDP fields
        $('#details-original-price').text(originalPrice);
        $('#details-sale-price').text(salePrice);
        $('#details-discount-badge').text(discount);
        $('#details-sku').text(sku);

        // Update availability label and button states based on stock level and threshold
        const threshold = parseInt($badge.closest('.pdp-size-options').attr('data-threshold')) || 20;
        const $stockStatus = $('#details-stock-status');
        const $cartBtn = $('.pdp-cart-btn');
        const $buyBtn = $('.pdp-buy-btn');

        if (stockVal <= 0) {
            $stockStatus.html('<span class="text-danger fw-bold"><i class="bi bi-x-circle-fill me-1"></i> Out of Stock</span>');
            $cartBtn.prop('disabled', true).text('Out of Stock');
            $buyBtn.addClass('d-none');
        } else if (stockVal < threshold) {
            $stockStatus.html(`<span class="text-warning fw-bold"><i class="bi bi-exclamation-triangle-fill me-1"></i> Low Stock: Only ${stockVal} left!</span>`);
            $cartBtn.prop('disabled', false).text('Add to Shopping Bag');
            $buyBtn.removeClass('d-none');
        } else {
            $stockStatus.html(`<span class="text-success fw-bold"><i class="bi bi-check-circle-fill me-1"></i> In Stock: ${stockVal} available</span>`);
            $cartBtn.prop('disabled', false).text('Add to Shopping Bag');
            $buyBtn.removeClass('d-none');
        }

        // Sync form input
        $('#pdp-selected-volume-input').val(sizeValue);
    });
});
