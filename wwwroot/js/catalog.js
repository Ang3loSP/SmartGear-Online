// ============================================================================
// SmartGear Online — Catalog Filters & Sorting (Product/Index)
// ============================================================================

var catalogActiveCategory = 'All';
var catalogOriginalOrder = [];

function renderCatalog() {
    var searchInput = document.getElementById('catalogSearch');
    var rangeInput = document.getElementById('catalogPriceRange');
    var stockInput = document.getElementById('catalogStockOnly');
    var sortSelect = document.getElementById('sortSelect');
    var grid = document.getElementById('catalogProductsGrid');
    var countLabel = document.getElementById('catalogCountLabel');

    if (!grid) return;

    var searchVal = searchInput ? searchInput.value.toLowerCase().trim() : '';
    var maxPrice = rangeInput ? parseFloat(rangeInput.value) : Infinity;
    var stockOnly = stockInput ? stockInput.checked : false;
    var sortBy = sortSelect ? sortSelect.value : 'featured';

    var filtered = catalogOriginalOrder.filter(function (item) {
        var cat = item.dataset.category || '';
        var price = parseFloat(item.dataset.price) || 0;
        var stock = parseInt(item.dataset.stock, 10) || 0;
        var text = (item.dataset.name + ' ' + item.textContent).toLowerCase();

        var matchesCat = catalogActiveCategory === 'All' || cat.toLowerCase() === catalogActiveCategory.toLowerCase();
        var matchesSearch = !searchVal || text.includes(searchVal);
        var matchesPrice = price <= maxPrice;
        var matchesStock = !stockOnly || stock > 0;

        return matchesCat && matchesSearch && matchesPrice && matchesStock;
    });

    if (sortBy === 'price-asc') {
        filtered.sort(function (a, b) {
            return (parseFloat(a.dataset.price) || 0) - (parseFloat(b.dataset.price) || 0);
        });
    } else if (sortBy === 'price-desc') {
        filtered.sort(function (a, b) {
            return (parseFloat(b.dataset.price) || 0) - (parseFloat(a.dataset.price) || 0);
        });
    }

    if (countLabel) {
        countLabel.textContent = 'Showing ' + filtered.length + ' product' + (filtered.length === 1 ? '' : 's');
    }

    grid.innerHTML = '';
    if (filtered.length === 0) {
        var empty = document.createElement('div');
        empty.className = 'sg-card sg-empty-state';
        empty.innerHTML = '<p class="sg-display sg-empty-title">No matching gear found</p>' +
            '<p class="sg-empty-desc">Try adjusting your category filter, search query, or ZAR price ceiling.</p>';
        grid.appendChild(empty);
    } else {
        filtered.forEach(function (item) {
            grid.appendChild(item);
        });
    }
}

function setCategoryFilter(cat) {
    catalogActiveCategory = cat || 'All';
    document.querySelectorAll('.cat-pill').forEach(function (btn) {
        btn.classList.toggle('active', (btn.dataset.cat || 'All').toLowerCase() === catalogActiveCategory.toLowerCase());
    });
    renderCatalog();
}

function updatePriceLabel(val) {
    var label = document.getElementById('priceRangeVal');
    if (label) {
        label.textContent = 'R' + Number(val).toLocaleString('en-ZA');
    }
}

function resetCatalogFilters() {
    var searchInput = document.getElementById('catalogSearch');
    var rangeInput = document.getElementById('catalogPriceRange');
    var stockInput = document.getElementById('catalogStockOnly');
    var sortSelect = document.getElementById('sortSelect');

    if (searchInput) searchInput.value = '';
    if (rangeInput) rangeInput.value = 2500;
    updatePriceLabel(2500);
    if (stockInput) stockInput.checked = false;
    if (sortSelect) sortSelect.value = 'featured';
    setCategoryFilter('All');
}

document.addEventListener('DOMContentLoaded', function () {
    var grid = document.getElementById('catalogProductsGrid');
    if (!grid) return;

    catalogOriginalOrder = Array.from(grid.querySelectorAll('.sg-product-card'));

    var activeBtn = document.querySelector('.cat-pill.active');
    if (activeBtn && activeBtn.dataset.cat) {
        catalogActiveCategory = activeBtn.dataset.cat;
    }

    document.querySelectorAll('.cat-pill').forEach(function (btn) {
        btn.addEventListener('click', function () {
            setCategoryFilter(btn.dataset.cat || 'All');
        });
    });

    var searchInput = document.getElementById('catalogSearch');
    if (searchInput) searchInput.addEventListener('input', renderCatalog);

    var rangeInput = document.getElementById('catalogPriceRange');
    if (rangeInput) {
        rangeInput.addEventListener('input', function () {
            updatePriceLabel(rangeInput.value);
            renderCatalog();
        });
    }

    var stockInput = document.getElementById('catalogStockOnly');
    if (stockInput) stockInput.addEventListener('change', renderCatalog);

    var sortSelect = document.getElementById('sortSelect');
    if (sortSelect) sortSelect.addEventListener('change', renderCatalog);

    var resetBtn = document.getElementById('resetCatalogFiltersBtn');
    if (resetBtn) resetBtn.addEventListener('click', resetCatalogFilters);
});