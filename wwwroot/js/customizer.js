// ============================================================================
// SmartGear Online — Multi-Category Customizer Studio (Customization/Create)
// ============================================================================

document.addEventListener('DOMContentLoaded', function () {
    const svg = document.getElementById('studioProductSvg');
    if (!svg) return;

    const productId = parseInt(document.getElementById('productIdHidden')?.value || '1', 10);
    const category = document.getElementById('productCategoryHidden')?.value || 'Jerseys';
    const basePrice = parseFloat(document.getElementById('productBasePrice')?.value || '899.99');
    const customFee = 120.00;

    const btnFront = document.getElementById('btnViewFront');
    const btnBack = document.getElementById('btnViewBack');
    const frontGroup = document.getElementById('stFrontGroup');
    const backGroup = document.getElementById('stBackGroup');

    const inputName = document.getElementById('stInputName');
    const inputNum = document.getElementById('stInputNum');
    const inputTeam = document.getElementById('stInputTeam');

    let state = {
        primaryColor: '#121216',
        accentColor: '#CCFF00',
        textColor: '#FFFFFF',
        playerName: inputName ? inputName.value : 'NKOSI',
        squadNumber: inputNum ? inputNum.value : '10',
        teamName: inputTeam ? inputTeam.value : 'SMARTGEAR FC',
        size: document.querySelector('.stSizeBtn.active')?.dataset.size || 'L'
    };

    function applyColors() {
        svg.querySelectorAll('[data-edit="body"]').forEach(function (el) {
            el.setAttribute('fill', state.primaryColor);
        });

        svg.querySelectorAll('[data-edit="accent"]').forEach(function (el) {
            el.setAttribute('fill', state.accentColor);
        });

        svg.querySelectorAll('[data-edit="accent-stroke"]').forEach(function (el) {
            el.setAttribute('stroke', state.accentColor);
        });

        svg.querySelectorAll('[data-text]').forEach(function (el) {
            el.setAttribute('fill', state.textColor);
        });
    }

    function applyText() {
        const cleanName = (inputName?.value || '').trim().toUpperCase() || 'CUSTOM';
        const cleanNum = (inputNum?.value || '').trim().toUpperCase() || '10';
        const cleanTeam = (inputTeam?.value || '').trim().toUpperCase() || 'SMARTGEAR FC';

        state.playerName = cleanName;
        state.squadNumber = cleanNum;
        state.teamName = cleanTeam;

        svg.querySelectorAll('[data-text="primary"]').forEach(function (el) {
            el.textContent = cleanName;
        });

        svg.querySelectorAll('[data-text="number"]').forEach(function (el) {
            el.textContent = cleanNum;
        });

        svg.querySelectorAll('[data-text="secondary"]').forEach(function (el) {
            el.textContent = cleanTeam;
        });
    }

    // Front / Back view toggle (Jerseys)
    if (btnFront && btnBack && frontGroup && backGroup) {
        btnFront.addEventListener('click', function () {
            btnFront.classList.add('active');
            btnBack.classList.remove('active');
            frontGroup.style.display = '';
            backGroup.style.display = 'none';
        });

        btnBack.addEventListener('click', function () {
            btnBack.classList.add('active');
            btnFront.classList.remove('active');
            frontGroup.style.display = 'none';
            backGroup.style.display = '';
        });
    }

    // Primary color swatches
    document.querySelectorAll('.stPrimarySwatch').forEach(function (btn) {
        btn.addEventListener('click', function () {
            document.querySelectorAll('.stPrimarySwatch').forEach(b => b.classList.remove('active'));
            this.classList.add('active');

            state.primaryColor = this.dataset.body || '#121216';
            state.textColor = this.dataset.text || '#FFFFFF';
            applyColors();
        });
    });

    // Accent color swatches
    document.querySelectorAll('.stAccentSwatch').forEach(function (btn) {
        btn.addEventListener('click', function () {
            document.querySelectorAll('.stAccentSwatch').forEach(b => b.classList.remove('active'));
            this.classList.add('active');

            state.accentColor = this.dataset.accent || '#CCFF00';
            applyColors();
        });
    });

    // Live text inputs
    [inputName, inputNum, inputTeam].forEach(function (inp) {
        if (inp) {
            inp.addEventListener('input', applyText);
        }
    });

    // Size selector
    document.querySelectorAll('.stSizeBtn').forEach(function (btn) {
        btn.addEventListener('click', function () {
            document.querySelectorAll('.stSizeBtn').forEach(b => b.classList.remove('active'));
            this.classList.add('active');
            state.size = this.dataset.size || 'L';
        });
    });

    // Initial render sync
    applyColors();
    applyText();

    // Add customized item to cart
    const addBtn = document.getElementById('stAddToCartBtn');
    if (addBtn) {
        addBtn.addEventListener('click', function () {
            const originalHtml = addBtn.innerHTML;
            addBtn.disabled = true;
            addBtn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> <span>Saving Custom Gear...</span>';

            const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
            const summary = `[${category}] ${state.teamName} | #${state.squadNumber} ${state.playerName} | Size: ${state.size} | Base: ${state.primaryColor} / Trim: ${state.accentColor}`;

            const formData = new URLSearchParams();
            formData.append('productId', productId.toString());
            formData.append('quantity', '1');
            formData.append('customColor', state.primaryColor);
            formData.append('customText', summary);

            fetch('/Cart/AddToCart', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded',
                    'RequestVerificationToken': token
                },
                body: formData.toString()
            })
                .then(res => {
                    if (res.redirected) {
                        window.location.href = res.url;
                        return null;
                    }
                    return res.text();
                })
                .then(() => {
                    if (typeof updateCartCount === 'function') {
                        updateCartCount();
                    }
                    addBtn.innerHTML = '<i class="fas fa-check"></i> <span>Added to Cart!</span>';
                    setTimeout(() => {
                        window.location.href = '/Cart';
                    }, 600);
                })
                .catch(err => {
                    console.error('Failed to add custom gear:', err);
                    addBtn.disabled = false;
                    addBtn.innerHTML = originalHtml;
                });
        });
    }
});