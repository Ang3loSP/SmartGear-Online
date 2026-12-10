// ============================================================================
// SmartGear Online — Admin Inventory (Admin/Inventory)
// Moved inline JS from Admin/Inventory.cshtml to external file per zero-inline policy.
// ============================================================================

function deleteProduct(id) {
    if (confirm('Are you sure you want to delete this product?')) {
        var token = document.querySelector('meta[name="anti-forgery-token"]')?.content || '';
        fetch('/Admin/DeleteProduct/' + id, {
            method: 'POST',
            headers: { 'RequestVerificationToken': token }
        })
            .then(() => location.reload());
    }
}