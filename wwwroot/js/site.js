// ================================================
// QUESTION 7 & 8: CLIENT-SIDE FUNCTIONALITY
// ================================================

$(document).ready(function () {
    // Auto-hide alerts after 5 seconds
    setTimeout(function () {
        $('.alert').fadeOut('slow');
    }, 5000);

    // Update cart count via AJAX
    updateCartCount();

    // Fade-in animation for main content
    $('.main-content').addClass('fade-in');

    // Live search suggestions, if a search box is present on the page
    initSearchSuggestions();

    // Vanilla JS dropdown toggle (replaces Bootstrap dropdown JS)
    document.querySelectorAll('.dropdown-toggle').forEach(function (toggle) {
        toggle.addEventListener('click', function (e) {
            e.stopPropagation();
            var menu = toggle.parentElement.querySelector('.sg-dropdown-menu');
            if (menu) {
                var isOpen = menu.classList.contains('show');
                // Close all open dropdowns first
                document.querySelectorAll('.sg-dropdown-menu.show').forEach(function (m) {
                    m.classList.remove('show');
                });
                if (!isOpen) {
                    menu.classList.add('show');
                }
            }
        });
    });

    // Close dropdowns when clicking outside
    document.addEventListener('click', function (e) {
        if (!e.target.closest('.dropdown')) {
            document.querySelectorAll('.sg-dropdown-menu.show').forEach(function (m) {
                m.classList.remove('show');
            });
        }
    });
});

// ================================================
// Cart Functions
// ================================================

// Single authoritative cart count updater.
// The badge ID is "navbar-cartBadge" — matches _Layout.cshtml cart button.
function updateCartCount() {
    $.ajax({
        url: '/Cart/GetCartCount',
        type: 'GET',
        success: function (data) {
            var badge = $('#navbar-cart-badge');
            if (data > 0) {
                badge.text(data).show();
            } else {
                badge.hide();
            }
        },
        error: function () {
            console.log('Error updating cart count');
        }
    });
}

function addToCart(productId, quantity, customizationId) {
    $.ajax({
        url: '/Cart/AddToCart',
        type: 'POST',
        data: {
            productId: productId,
            quantity: quantity,
            customizationId: customizationId
        },
        success: function (result) {
            if (result.success) {
                showToast('Success', 'Item added to cart!', 'success');
                updateCartCount();
            } else {
                showToast('Error', result.message, 'error');
            }
        },
        error: function () {
            showToast('Error', 'Failed to add item to cart', 'error');
        }
    });
}

function updateCartItemQuantity(itemId, newQuantity) {
    $.ajax({
        url: '/Cart/UpdateQuantity',
        type: 'POST',
        data: {
            cartItemId: itemId,
            quantity: newQuantity
        },
        success: function (result) {
            if (result.success) {
                location.reload();
            }
        }
    });
}

function removeCartItem(itemId) {
    if (confirm('Are you sure you want to remove this item?')) {
        $.ajax({
            url: '/Cart/RemoveFromCart',
            type: 'POST',
            data: { cartItemId: itemId },
            success: function (result) {
                if (result.success) {
                    location.reload();
                }
            }
        });
    }
}

// ================================================
// Live Search Suggestions
// FIX: previously called a non-existent endpoint and 404'd on
// every keystroke. ProductController.SearchSuggestions() now
// exists, and the call is debounced so it doesn't fire on every
// single keypress.
// ================================================

function initSearchSuggestions() {
    var $input = $('#searchInput');
    if ($input.length === 0) return;

    var debounceTimer = null;

    // Suggestions dropdown, created once and reused
    var $dropdown = $('<div id="searchSuggestions" class="list-group position-absolute w-100 shadow-sm" style="z-index: 1050; display:none;"></div>');
    $input.parent().css('position', 'relative').append($dropdown);

    $input.on('keyup', function () {
        var query = $(this).val().trim();

        clearTimeout(debounceTimer);

        if (query.length < 2) {
            $dropdown.hide().empty();
            return;
        }

        debounceTimer = setTimeout(function () {
            $.ajax({
                url: '/Product/SearchSuggestions',
                type: 'GET',
                data: { query: query },
                success: function (suggestions) {
                    $dropdown.empty();

                    if (!suggestions || suggestions.length === 0) {
                        $dropdown.hide();
                        return;
                    }

                    suggestions.forEach(function (name) {
                        var $item = $('<a href="/Product/Search?query=' + encodeURIComponent(name) + '" class="list-group-item list-group-item-action"></a>').text(name);
                        $dropdown.append($item);
                    });

                    $dropdown.show();
                },
                error: function () {
                    $dropdown.hide();
                }
            });
        }, 250);
    });

    // Hide the dropdown when clicking elsewhere
    $(document).on('click', function (e) {
        if (!$(e.target).closest('#searchInput, #searchSuggestions').length) {
            $dropdown.hide();
        }
    });
}

// ================================================
// Toast Notification System
// ================================================

function showToast(title, message, type) {
    if ($('#toastContainer').length === 0) {
        $('body').append('<div id="toastContainer" style="position: fixed; bottom: 20px; right: 20px; z-index: 9999;"></div>');
    }

    var toastColor = type === 'success' ? 'bg-success' : (type === 'error' ? 'bg-danger' : 'bg-info');

    var toastHtml = '<div class="toast align-items-center text-white ' + toastColor + ' border-0 mb-2" role="alert" aria-live="assertive" aria-atomic="true" data-bs-autohide="true" data-bs-delay="3000">'
        + '<div class="d-flex">'
        + '<div class="toast-body"><strong>' + title + '</strong> - ' + message + '</div>'
        + '<button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>'
        + '</div></div>';

    $('#toastContainer').append(toastHtml);
    var toastElement = $('#toastContainer .toast:last');
    var toast = new bootstrap.Toast(toastElement);
    toast.show();

    toastElement.on('hidden.bs.toast', function () {
        $(this).remove();
    });
}

// ================================================
// Customization Preview
// ================================================

function updateProductPreview(color, logoUrl, customText) {
    if (color) {
        $('#previewImage').css('filter', 'drop-shadow(0 0 5px ' + color + ')');
    }
    if (logoUrl) {
        $('#previewLogo').attr('src', logoUrl).show();
    }
    if (customText) {
        $('#previewText').text(customText).show();
    }
}

// ================================================
// Form Validation Helpers
// ================================================

function validateEmail(email) {
    var re = /^[^\s@]+@([^\s@.,]+\.)+[^\s@.,]{2,}$/;
    return re.test(email);
}

function validatePhone(phone) {
    var re = /^[\+]?[(]?[0-9]{3}[)]?[-\s\.]?[0-9]{3}[-\s\.]?[0-9]{4,6}$/;
    return re.test(phone);
}

// ================================================
// Back to Top Button
// ================================================

$(window).scroll(function () {
    if ($(this).scrollTop() > 300) {
        $('#backToTop').fadeIn();
    } else {
        $('#backToTop').fadeOut();
    }
});

$('body').append('<button id="backToTop" class="btn btn-primary rounded-circle" style="position: fixed; bottom: 20px; right: 20px; display: none; width: 45px; height: 45px;"><i class="fas fa-arrow-up"></i></button>');

$('#backToTop').click(function () {
    $('html, body').animate({ scrollTop: 0 }, 500);
});

// ================================================
// Navbar — glass intensifies once you scroll
// ================================================

(function () {
    var nav = document.querySelector('.site-nav');
    if (!nav) return;

    var glue = function () {
        nav.classList.toggle('glass-solid', window.scrollY > 8);
    };
    glue();
    window.addEventListener('scroll', glue, { passive: true });
})();

// Hero Interactive Kit Swatches
(function () {
    var swatches = document.querySelectorAll('.sg-swatch');
    if (!swatches.length) return;

    swatches.forEach(function (btn) {
        btn.addEventListener('click', function () {
            swatches.forEach(function (s) { s.classList.remove('active'); });
            btn.classList.add('active');

            var body = btn.dataset.body;
            var accent = btn.dataset.accent;
            var text = btn.dataset.text;
            var num = btn.dataset.num;

            var elBody = document.getElementById('hero-jersey-body');
            if (elBody) elBody.setAttribute('fill', body);

            ['hero-jersey-accent-collar', 'hero-jersey-accent-left', 'hero-jersey-accent-right', 'hero-jersey-stripe-l', 'hero-jersey-stripe-r']
                .forEach(function (id) {
                    var el = document.getElementById(id);
                    if (el) el.setAttribute('fill', accent);
                });

            var elNum = document.getElementById('hero-jersey-number');
            if (elNum) {
                elNum.setAttribute('fill', text);
                elNum.textContent = num;
            }
        });
    });
})();