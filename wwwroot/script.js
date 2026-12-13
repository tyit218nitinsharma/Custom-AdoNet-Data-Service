const API = "/api/products";
let products = [];

const currency = new Intl.NumberFormat("en-IN", {
    style: "currency",
    currency: "INR"
});

function showMessage(message, error = false) {
    const el = document.getElementById("message");
    el.textContent = message;
    el.style.color = error ? "#dc2626" : "#059669";
}

async function request(url, options) {
    const response = await fetch(url, options);

    if (!response.ok) {
        throw new Error("Request failed: " + response.status);
    }

    return response;
}

async function loadProducts() {
    try {
        const response = await request(API);
        products = await response.json();

        displayProducts();
        updateStats();
    } catch (error) {
        showMessage(error.message, true);
    }
}

function displayProducts() {
    const table = document.getElementById("productTable");
    const search = document.getElementById("search")
        .value.toLowerCase();

    table.replaceChildren();

    const filtered = products.filter(p =>
        p.name.toLowerCase().includes(search)
    );

    filtered.forEach(product => {
        const row = document.createElement("tr");

        [
            product.id,
            product.name,
            currency.format(product.price),
            product.stock
        ].forEach(value => {
            const cell = row.insertCell();
            cell.textContent = value;
        });

        const actions = row.insertCell();

        const edit = document.createElement("button");
        edit.textContent = "Edit";
        edit.className = "edit";
        edit.onclick = () => editProduct(product.id);

        const remove = document.createElement("button");
        remove.textContent = "Delete";
        remove.className = "delete";
        remove.onclick = () => deleteProduct(product.id);

        actions.append(edit, remove);
        table.appendChild(row);
    });
}

function updateStats() {
    document.getElementById("totalProducts").textContent =
        products.length;

    document.getElementById("totalStock").textContent =
        products.reduce((sum, p) => sum + p.stock, 0);

    const value = products.reduce(
        (sum, p) => sum + p.price * p.stock, 0
    );

    document.getElementById("totalValue").textContent =
        currency.format(value);
}

document.getElementById("productForm")
    .addEventListener("submit", async event => {
        event.preventDefault();

        const id = document.getElementById("productId").value;

        const product = {
            id: Number(id) || 0,
            name: document.getElementById("name").value.trim(),
            price: Number(document.getElementById("price").value),
            stock: Number(document.getElementById("stock").value)
        };

        if (!product.name) {
            showMessage("Enter a product name.", true);
            return;
        }

        try {
            await request(id ? `${API}/${id}` : API, {
                method: id ? "PUT" : "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify(product)
            });

            resetForm();
            showMessage(id
                ? "Product updated successfully!"
                : "Product added successfully!");

            await loadProducts();
        } catch (error) {
            showMessage(error.message, true);
        }
    });

function editProduct(id) {
    const product = products.find(p => p.id === id);

    document.getElementById("productId").value = product.id;
    document.getElementById("name").value = product.name;
    document.getElementById("price").value = product.price;
    document.getElementById("stock").value = product.stock;

    document.getElementById("formTitle").textContent =
        "Edit Product";

    window.scrollTo({ top: 0, behavior: "smooth" });
}

async function deleteProduct(id) {
    if (!confirm("Are you sure you want to delete this product?")) {
        return;
    }

    try {
        await request(`${API}/${id}`, {
            method: "DELETE"
        });

        resetForm();
        showMessage("Product deleted successfully!");
        await loadProducts();
    } catch (error) {
        showMessage(error.message, true);
    }
}

function resetForm() {
    document.getElementById("productForm").reset();
    document.getElementById("productId").value = "";
    document.getElementById("formTitle").textContent =
        "Add Product";
}

document.getElementById("search")
    .addEventListener("input", displayProducts);

loadProducts();