import { test, expect } from '@playwright/test';

test.describe('Ashkan Pharmacy customer experience', () => {
  test('storefront renders its hero and product catalogue', async ({ page }) => {
    const response = await page.goto('/');
    expect(response?.status()).toBe(200);
    await expect(page.getByRole('heading', { name: /سلامتی شما/ })).toBeVisible();
    await expect(page.locator('.product-card').first()).toBeVisible();
    await expect(page.getByRole('link', { name: /حساب من/ })).toBeVisible();
  });

  test('customer can add a catalogue item to cart without submitting an order', async ({ page }) => {
    await page.goto('/');
    const addButton = page.locator('.product-card button[aria-label*="به سبد خرید"]').first();
    await expect(addButton).toBeVisible();
    await addButton.click();
    await expect(page.getByRole('status')).toContainText('به سبد اضافه شد');
    await page.getByRole('button', { name: /مشاهده سبد خرید/ }).click();
    await expect(page.getByText('جمع کل')).toBeVisible();
    await expect(page.getByRole('link', { name: /ادامه و تکمیل سفارش/ })).toBeVisible();
  });

  test('account page exposes login and registration controls', async ({ page }) => {
    await page.goto('/account');
    await expect(page.getByRole('heading', { name: 'ورود به حساب کاربری' })).toBeVisible();
    await expect(page.locator('input[type="email"]')).toBeVisible();
    await expect(page.locator('input[type="password"]')).toHaveAttribute('minlength', '12');
    await expect(page.getByRole('button', { name: /ثبت‌نام کنید/ })).toBeVisible();
  });

  test('checkout does not allow an anonymous customer to proceed', async ({ page }) => {
    await page.goto('/checkout');
    await expect(page.getByRole('heading', { name: 'تکمیل سفارش' })).toBeVisible();
    await expect(page.getByText(/برای ادامه باید/)).toBeVisible();
    await expect(page.getByRole('link', { name: 'وارد حساب کاربری' })).toBeVisible();
  });

  test('wishlist explains that authentication is required', async ({ page }) => {
    await page.goto('/wishlist');
    await expect(page.getByRole('heading', { name: 'علاقه‌مندی‌های من' })).toBeVisible();
    await expect(page.getByText(/برای مشاهده فهرست علاقه‌مندی‌ها/)).toBeVisible();
  });

  test('admin page presents authentication rather than protected data to anonymous users', async ({ page }) => {
    await page.goto('/admin');
    await expect(page.locator('input[type="email"]')).toBeVisible();
    await expect(page.locator('input[type="password"]')).toBeVisible();
  });
});
