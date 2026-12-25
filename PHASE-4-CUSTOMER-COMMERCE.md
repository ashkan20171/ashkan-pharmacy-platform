# Ashkan Pharmacy — Phase 4: Customer Commerce

## Included
- Customer registration/login screen reusing ASP.NET Identity/JWT.
- Customer profile update and saved address book.
- Authenticated checkout using server-side product prices and stock validation.
- Coupon validation and admin coupon creation/listing.
- Order history and order detail view.
- Wishlist API and customer UI.
- Customer notification inbox for order and prescription events.
- Prescription upload from the storefront now posts to the protected API endpoint.
- Payment transaction records for cash-on-delivery orders.
- Admin cancellation restores reserved inventory; completion marks COD payment as collected.

## Run
1. For an existing SQL Server database, run `backend/database/phase4-upgrade.sql` in SSMS.
2. Start the API using the existing Visual Studio solution and User Secrets.
3. Set `NEXT_PUBLIC_API_URL` in `.env.local`.
4. Run `npm install` and `npm run dev`.
5. Visit `/account`, register a customer account, add an address, add products to the cart and open `/checkout`.
6. Admin users can create coupons under `/admin` → کدهای تخفیف.

## Payment gateway limitation
Cash on delivery is implemented. Online card payment is deliberately disabled until a provider is selected and merchant credentials/webhook configuration are supplied. No fake successful payment response is returned.

## Operational notes
- Access token is stored in sessionStorage in this iteration. Before production, migrate to an HttpOnly Secure SameSite cookie/BFF pattern and add CSRF defenses.
- Coupon usage, inventory decrement and order creation run in a serializable SQL transaction.
- Product prices and stock are re-read by the server; browser-submitted prices are ignored.
- Prescription-required products are blocked from checkout until a licensed pharmacist workflow explicitly authorizes fulfillment.
- Execute the SQL upgrade script before running the new API against an existing Phase 3 database.
- .NET build and npm build were not executed in this environment; verify locally with `dotnet build` and `npm run build`.
