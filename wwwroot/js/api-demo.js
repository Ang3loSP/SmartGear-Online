// ============================================================================
// SmartGear Online — Product API Demo (Product/ApiDemo)
// Moved inline JS from Product/ApiDemo.cshtml to external file per zero-inline policy.
// ============================================================================

function loadAllProducts() {
    fetch('/api/products')
        .then(r => r.json())
        .then(data => {
            if (data.success) displayProducts(data.data);
            else showApiError(data.message);
        })
        .catch(() => showApiError('Failed to load products.'));
}

function searchProducts() {
    const query = document.getElementById('apiSearchQuery').value.trim();
    if (!query) { loadAllProducts(); return; }
    fetch('/api/products/search?query=' + encodeURIComponent(query))
        .then(r => r.json())
        .then(data => {
            if (data.success) {
                displayProducts(data.data);
                if (data.data.length === 0) {
                    document.getElementById('apiProductsList').innerHTML = `
                        <div class="sg-col-span-full sg-text-center sg-py-8 sg-text-zinc-500">
                            No products found for "${query}"
                        </div>`;
                }
            } else { showApiError(data.message); }
        })
        .catch(() => showApiError('Search failed.'));
}

function createProduct() {
    const productData = {
        productName: document.getElementById('apiProductName').value,
        category: document.getElementById('apiProductCategory').value,
        price: parseFloat(document.getElementById('apiProductPrice').value),
        description: document.getElementById('apiProductDescription').value,
        imageUrl: document.getElementById('apiProductImageUrl').value,
        quantityInStock: 100,
        reorderLevel: 10,
        isActive: true
    };
    if (!productData.productName || !productData.category || !productData.price) {
        alert('Please fill in all required fields (Name, Category, Price)');
        return;
    }
    fetch('/api/products', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value || ''
        },
        body: JSON.stringify(productData)
    })
        .then(r => r.json())
        .then(data => {
            if (data.success) {
                alert('Product created successfully!');
                document.getElementById('apiProductName').value = '';
                document.getElementById('apiProductDescription').value = '';
                document.getElementById('apiProductImageUrl').value = '';
                document.getElementById('apiProductCategory').value = '';
                document.getElementById('apiProductPrice').value = '';
                loadAllProducts();
            } else { alert(data.message); }
        })
        .catch(() => alert('Failed to create product'));
}

function deleteProduct(id, name) {
    if (!confirm('Are you sure you want to delete "' + name + '"?')) return;
    fetch('/api/products/' + id, {
        method: 'DELETE',
        headers: {
            'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value || ''
        }
    })
        .then(r => r.json())
        .then(data => {
            if (data.success) {
                alert('Product deleted successfully!');
                loadAllProducts();
            } else { alert(data.message); }
        })
        .catch(() => alert('Failed to delete product'));
}

function displayProducts(products) {
    const container = document.getElementById('apiProductsList');
    if (!products || products.length === 0) {
        container.innerHTML = '<div class="sg-col-span-full sg-text-center sg-py-8 sg-text-zinc-500"><i class="fas fa-box-open sg-mb-2"></i> No products available</div>';
        return;
    }
    container.innerHTML = products.map(p => `
        <article class="sg-rounded-card sg-bg-surface sg-border sg-p-4 sg-flex sg-flex-col">
            <img src="${p.imageUrl || '/images/placeholder.jpg'}" class="sg-w-full sg-h-32 sg-object-cover sg-rounded-card sg-mb-3" alt="${p.productName}">
            <span class="sg-px-2 sg-py-1 sg-rounded-btn sg-bg-surface sg-border sg-text-xs sg-font-semibold sg-uppercase sg-tracking-wide sg-text-secondary sg-mb-2">${p.category}</span>
            <h5 class="sg-font-display sg-font-bold sg-text-base sg-text-primary sg-mb-2">${p.productName}</h5>
            <p class="sg-text-xs sg-text-zinc-400 sg-line-clamp-2 sg-mb-3 sg-flex-1">${(p.description || '').substring(0, 60)}...</p>
            <div class="sg-flex sg-items-center sg-justify-between sg-mt-auto">
                <span class="sg-font-display sg-font-bold sg-text-sm sg-text-volt sg-tabular">R${p.price.toFixed(2)}</span>
                <button type="button" onclick="deleteProduct(${p.productId}, '${p.productName}')" class="sg-px-2 sg-py-1 sg-rounded-btn sg-bg-red-700/20 sg-border sg-border-red-700/30 sg-text-red-400 sg-text-xs sg-font-bold" aria-label="Delete product ${p.productName}">
                    <i class="fas fa-trash"></i>
                </button>
            </div>
        </article>
    `).join('');
}

function showApiError(message) {
    const el = document.getElementById('apiProductsList');
    el.innerHTML = '<div class="sg-col-span-full sg-text-center sg-py-8 sg-text-red-400">' + message + '</div>';
    setTimeout(() => loadAllProducts(), 3000);
}

document.addEventListener('DOMContentLoaded', loadAllProducts);