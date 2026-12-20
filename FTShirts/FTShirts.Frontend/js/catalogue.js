const API_URL = 'http://127.0.0.1:5000';

document.addEventListener("DOMContentLoaded", () => {
    if (document.getElementById("catalogueTableBody")) {

        loadCatalogue(`${API_URL}/api/catalogue`);

        const searchForm = document.getElementById("searchForm");
        if (searchForm) {
            searchForm.addEventListener("submit", (e) => {
                e.preventDefault();

                const team = document.getElementById("teamInput").value.trim();
                const onlyOffer = document.getElementById("checkOfertas").checked;
                const tagsSelected = Array.from(document.querySelectorAll('input[name="tags"]:checked')).map(cb => cb.value);

                const params = new URLSearchParams();
                if (team) params.append("team", team);
                if (onlyOffer) params.append("onlyOffer", "true");
                tagsSelected.forEach(tag => params.append("tags", tag));

                const queryString = params.toString();
                const url = queryString ? `${API_URL}/api/catalogue/search?${queryString}` : `${API_URL}/api/catalogue`;

                loadCatalogue(url);
            });
        }

        const btnViewAll = document.getElementById("btnViewAll");
        if (btnViewAll) {
            btnViewAll.addEventListener("click", () => {
                if (searchForm) searchForm.reset();
                loadCatalogue(`${API_URL}/api/catalogue`);
            });
        }
    }
});

function createCell(text, className = "", styles = {}) {
    const td = document.createElement("td");
    if (className) td.className = className;
    Object.assign(td.style, styles);
    td.textContent = text ?? "";
    return td;
}

function loadCatalogue(url) {
    const tableBody = document.getElementById("catalogueTableBody");
    const isLogged = getCookie("UserLogged") !== null && getCookie("UserLogged") !== "";

    fetch(url)
        .then(response => {
            if (!response.ok) throw new Error("Error al cargar el catálogo.");
            return response.json();
        })
        .then(data => {
            tableBody.replaceChildren();

            if (data.length === 0) {
                const tr = document.createElement("tr");
                const td = createCell("No shirts found matching your criteria.", "text-center text-muted");
                td.colSpan = 9;
                tr.appendChild(td);
                tableBody.appendChild(tr);
                return;
            }

            const fragment = document.createDocumentFragment();

            data.forEach(item => {
                const tr = document.createElement("tr");

                tr.appendChild(createCell(item.tShirt.id));
                tr.appendChild(createCell(item.tShirt.team));
                tr.appendChild(createCell(item.tShirt.size));
                tr.appendChild(createCell(item.tShirt.isSecondHand ? "Yes" : "No"));

                const priceTd = document.createElement("td");
                const priceText = `${item.tShirt.price.toFixed(2)} €`;
                if (item.offerType !== "No" && item.offerType !== 0) {
                    const del = document.createElement("del");
                    del.textContent = priceText;
                    priceTd.appendChild(del);
                } else {
                    const span = document.createElement("span");
                    span.textContent = priceText;
                    priceTd.appendChild(span);
                }
                tr.appendChild(priceTd);

                tr.appendChild(createCell(item.offerType));
                tr.appendChild(createCell(item.offerDiscount !== null ? `${item.offerDiscount}%` : "-"));
                tr.appendChild(createCell(`${item.finalPrice.toFixed(2)} €`, "", {
                    fontWeight: "bold",
                    color: "green"
                }));

                const actionTd = createCell("", "text-center", { width: "120px" });
                if (isLogged) {
                    const form = document.createElement("form");
                    form.className = "m-0";
                    form.addEventListener("submit", (event) => addToCart(event, item.tShirt.id));

                    const button = document.createElement("button");
                    button.type = "submit";
                    button.className = "btn btn-success btn-sm w-100 fw-bold";
                    button.textContent = "🛒 Add";

                    form.appendChild(button);
                    actionTd.appendChild(form);
                }
                tr.appendChild(actionTd);

                fragment.appendChild(tr);
            });

            tableBody.appendChild(fragment);
        })
        .catch(error => {
            console.error("Error fetching catalogue:", error);
            const tr = document.createElement("tr");
            const td = createCell("Error loading catalogue data.", "text-center text-danger fw-bold");
            td.colSpan = 9;
            tr.appendChild(td);
            tableBody.replaceChildren(tr);
        });
}

function addToCart(event, shirtId) {
    event.preventDefault();

    fetch(`${API_URL}/api/cart/add/${shirtId}`, {
        method: 'POST',
        credentials: 'include'
    })
        .then(async response => {
            if (response.ok) {
                alert("Shirt added to cart successfully!");
            } else if (response.status === 401) {
                window.location.href = "/user/UserLogin.html";
            } else {
                alert((await response.json()).message);
            }
        })
        .catch(error => {
            console.error("Error:", error);
        });
}
