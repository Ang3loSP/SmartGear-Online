// ============================================================================
// Shopping Cart JavaScript - SmartGear Online
// ============================================================================

function getTotalsConfig() {
    const el = document.getElementById('totalsConfig');
    return {
        taxRate: parseFloat(el?.dataset.tax) || 0.08,
        freeThreshold: parseFloat(el?.dataset.threshold) || 50,
        standardRate: parseFloat(el?.dataset.standard) || 5.99
    };
}

let discountFreeShipping = false;

function updateCartTotals() {
    let subtotal = 0;

    document.querySelectorAll('.cart-item').forEach(item => {
        const price = parseFloat(item.dataset.price) || 0;
        const quantity = parseInt(item.querySelector('.qty-input').value, 10) || 1;
        const lineTotal = price * quantity;

        item.querySelector('.line-total').textContent = lineTotal.toFixed(2);
        subtotal += lineTotal;
    });

    const cfg = getTotalsConfig();
    const tax = subtotal * cfg.taxRate;

    let discount = 0;
    const discountRow = document.getElementById('discountRow');
    if (discountRow && getComputedStyle(discountRow).display !== 'none') {
        const discountText = document.getElementById('discountAmount').textContent;
        discount = parseFloat(discountText.replace(/[R$-]/g, '')) || 0;
    }

    let shipping = 0;
    const shippingElement = document.getElementById('shipping');
    if (!discountFreeShipping && subtotal < cfg.freeThreshold && subtotal > 0) {
        shipping = cfg.standardRate;
        shippingElement.textContent = 'R' + cfg.standardRate.toFixed(2);
        shippingElement.classList.remove('sg-text-emerald', 'sg-font-bold');
        shippingElement.classList.add('sg-text-primary');
    } else {
        shippingElement.textContent = 'FREE';
        shippingElement.classList.remove('sg-text-primary');
        shippingElement.classList.add('sg-text-emerald', 'sg-font-bold');
    }

    const total = Math.max(0, subtotal + tax + shipping - discount);

    document.getElementById('subtotal').textContent = 'R' + subtotal.toFixed(2);
    document.getElementById('tax').textContent = 'R' + tax.toFixed(2);
    document.getElementById('total').textContent = total.toFixed(2);
}

function updateQuantity(itemId, newQuantity) {
    fetch('/Cart/UpdateQuantity', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value || ''
        },
        body: 'cartItemId=' + itemId + '&quantity=' + newQuantity
    })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                updateCartTotals();
                if (typeof updateCartCount === 'function') {
                    updateCartCount();
                }
            } else {
                alert(data.message || 'Failed to update quantity');
            }
        })
        .catch(error => {
            console.error('Error updating quantity:', error);
        });
}

function removeItem(itemId) {
    if (!confirm('Are you sure you want to remove this item from your cart?')) {
        return;
    }

    const itemRow = document.querySelector('.cart-item[data-item-id="' + itemId + '"]');
    if (itemRow) {
        itemRow.classList.add('cart-item-removing');
    }

    fetch('/Cart/RemoveFromCart', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value || ''
        },
        body: 'cartItemId=' + itemId
    })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                setTimeout(() => {
                    const remainingItems = document.querySelectorAll('.cart-item').length;

                    if (remainingItems <= 1) {
                        location.reload();
                        return;
                    }

                    if (itemRow) {
                        itemRow.remove();
                    }
                    updateCartTotals();
                    if (typeof updateCartCount === 'function') {
                        updateCartCount();
                    }
                }, 300);
            } else {
                alert('Failed to remove item');
                if (itemRow) itemRow.classList.remove('cart-item-removing');
            }
        })
        .catch(error => {
            console.error('Error removing item:', error);
            if (itemRow) itemRow.classList.remove('cart-item-removing');
        });
}

function applyDiscount() {
    const codeInput = document.getElementById('discountCode');
    const feedbackEl = document.getElementById('promoFeedback');
    const code = codeInput ? codeInput.value.trim() : '';

    if (!code) {
        alert('Please enter a discount code');
        return;
    }

    const btn = document.getElementById('applyDiscountBtn');
    btn.disabled = true;
    btn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Checking...';

    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';

    fetch('/Cart/ApplyDiscount', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded',
            'RequestVerificationToken': token
        },
        body: 'discountCode=' + encodeURIComponent(code)
    })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                discountFreeShipping = (data.discountType === 'FreeShipping');

                if (data.discountType === 'FreeShipping') {
                    const shippingEl = document.getElementById('shipping');
                    shippingEl.textContent = 'FREE';
                    shippingEl.classList.remove('sg-text-primary');
                    shippingEl.classList.add('sg-text-emerald', 'sg-font-bold');
                } else {
                    document.getElementById('discountAmount').textContent =
                        '-R' + parseFloat(data.discountAmount).toFixed(2);
                    document.getElementById('discountRow').style.display = 'flex';
                }

                if (feedbackEl) {
                    feedbackEl.textContent = 'Promo code "' + code.toUpperCase() + '" applied.';
                    feedbackEl.classList.remove('sg-hidden');
                }

                updateCartTotals();
                btn.innerHTML = '<i class="fas fa-check"></i> Applied';
            } else {
                alert(data.message || 'Invalid discount code');
                btn.disabled = false;
                btn.textContent = 'Apply';
            }
        })
        .catch(error => {
            console.error('Error applying discount:', error);
            btn.disabled = false;
            btn.textContent = 'Apply';
        });
}

function initCartPage() {
    discountFreeShipping = document.getElementById('totalsConfig')?.dataset.freeship === 'true';

    updateCartTotals();

    document.querySelectorAll('.qty-increase').forEach(btn => {
        btn.addEventListener('click', function () {
            const input = this.closest('.quantity-control').querySelector('.qty-input');
            const currentValue = parseInt(input.value, 10);
            const maxValue = parseInt(input.getAttribute('max'), 10) || 100;
            if (currentValue < maxValue) {
                const newValue = currentValue + 1;
                input.value = newValue;
                updateQuantity(input.dataset.itemId, newValue);
            }
        });
    });

    document.querySelectorAll('.qty-decrease').forEach(btn => {
        btn.addEventListener('click', function () {
            const input = this.closest('.quantity-control').querySelector('.qty-input');
            const currentValue = parseInt(input.value, 10);
            if (currentValue > 1) {
                const newValue = currentValue - 1;
                input.value = newValue;
                updateQuantity(input.dataset.itemId, newValue);
            }
        });
    });

    document.querySelectorAll('.qty-input').forEach(input => {
        input.addEventListener('change', function () {
            let value = parseInt(this.value, 10);
            const minValue = parseInt(this.getAttribute('min'), 10) || 1;
            const maxValue = parseInt(this.getAttribute('max'), 10) || 100;

            if (isNaN(value) || value < minValue) {
                value = minValue;
                this.value = minValue;
            } else if (value > maxValue) {
                value = maxValue;
                this.value = maxValue;
            }

            updateQuantity(this.dataset.itemId, value);
        });
    });

    document.querySelectorAll('.remove-item-btn').forEach(btn => {
        btn.addEventListener('click', function () {
            removeItem(this.dataset.itemId);
        });
    });

    const applyBtn = document.getElementById('applyDiscountBtn');
    if (applyBtn) {
        applyBtn.addEventListener('click', applyDiscount);
    }
}

document.addEventListener('DOMContentLoaded', initCartPage);