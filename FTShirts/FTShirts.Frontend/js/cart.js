const API_URL = 'http://127.0.0.1:5000';

document.addEventListener("DOMContentLoaded", () => {
    if (document.getElementById("cartTableBody")) {
        loadShoppingCart();
        document.getElementById("btnCheckout").addEventListener("click", checkout);
    }
});

function loadShoppingCart() {
    fetch(`${API_URL}/api/cart`, {
        credentials: 'include'
    })
        .then(response => {
            if (!response.ok) throw new Error("Error loading shopping cart.");
            return response.json();
        })
        .then(cart => {
            const cartTableBody = document.getElementById("cartTableBody");
            const emptyCartMessage = document.getElementById("emptyCartMessage");
            const cartContent = document.getElementById("cartContent");
            const cartTotal = document.getElementById("cartTotal");

            const items = cart.items;

            if (items.length === 0) {
                if (emptyCartMessage) emptyCartMessage.style.display = "block";
                if (cartContent) cartContent.style.display = "none";
                if (cartTotal) cartTotal.textContent = "0.00";
                return;
            }

            if (emptyCartMessage) emptyCartMessage.style.display = "none";
            if (cartContent) cartContent.style.display = "block";

            cartTableBody.innerHTML = "";

            items.forEach(item => {
                const tr = document.createElement("tr");
                const price = Number(item.price ?? 0);

                let details = `Size: ${item.size ?? "-"}`;
                if (item.pName) {
                    details += ` | Player: ${escapeHtml(item.pName)}`;
                    if (item.pNumber) details += ` (${item.pNumber})`;
                }

                tr.innerHTML = `
                    <td><strong>${escapeHtml(item.team)}</strong></td>
                    <td>${details}</td>
                    <td class="text-end">${price.toFixed(2)} €</td>
                    <td class="text-end"><button class="btn btn-outline-danger btn-sm" onclick="removeFromCart(${item.shirtId})">Remove</button></td>
                `;

                cartTableBody.appendChild(tr);
            });

            if (cartTotal) {
                cartTotal.textContent = Number(cart.total).toFixed(2);
            }
        })
        .catch(error => {
            console.error("Error fetching cart:", error);
        });
}

function removeFromCart(shirtId) {
    fetch(`${API_URL}/api/cart/${shirtId}`, { method: 'DELETE', credentials: 'include' })
        .then(() => loadShoppingCart());
}

function checkout() {
    fetch(`${API_URL}/api/cart/checkout`, { method: 'POST', credentials: 'include' })
        .then(async response => {
            const data = await response.json();
            if (response.ok) {
                alert(`Thank you for your purchase! ${data.itemCount} shirt(s), total ${data.total.toFixed(2)} €.`);
                loadShoppingCart();
            } else {
                alert(data.message);
            }
        });
}
