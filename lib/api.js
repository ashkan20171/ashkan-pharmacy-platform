const API_URL = "/api/backend";

export async function apiGet(path, options = {}) {
  const response = await fetch(`${API_URL}${path}`, { ...options, headers: { Accept: "application/json", ...(options.headers || {}) }, cache: "no-store" });
  if (!response.ok) throw new Error(`API request failed (${response.status})`);
  return response.json();
}

export function mapApiProduct(p) {
  const category = p.categoryName || p.category || "سایر محصولات";
  return { id: p.id, name: p.name, slug: p.slug, description: p.description, brand: p.brand, imageUrl: p.imageUrl, price: p.price, oldPrice: p.compareAtPrice, stockQuantity: p.stockQuantity, requiresPrescription: p.requiresPrescription, category, detail: p.stockQuantity > 0 ? `موجودی: ${p.stockQuantity}` : "ناموجود", icon: category.includes("تجهیزات") ? "🩺" : category.includes("ویتامین") ? "🍊" : "✚", color: category.includes("تجهیزات") ? "purple" : "green" };
}
