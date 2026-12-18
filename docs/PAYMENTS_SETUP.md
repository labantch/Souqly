# Paymob setup

The online-payment flow is fully wired. All that is left is dropping in your Paymob credentials.

## 1. Where the keys go

`Souqly.Presentation/appsettings.json` has an empty `Paymob` section. Fill it in
(or use environment variables / user secrets with the same names):

```json
"Paymob": {
  "ApiKey": "<your Paymob API key>",
  "SecretKey": "<optional - only used by newer Paymob flows>",
  "HmacSecret": "<HMAC secret from the Paymob dashboard>",
  "IntegrationId": "<numeric card integration id>",
  "IframeId": "<numeric iframe id>",
  "BaseUrl": "https://acceptance.paymob.com",
  "CallbackPath": "/customer/payments/paymob-callback",
  "RedirectUrl": "/customer/payments/result",
  "Currency": "EGP"
}
```

- **Acceptance/testing:** `https://acceptance.paymob.com`
- **Live:** `https://accept.paymob.com`

`IntegrationId` and `IframeId` must be numbers (they are sent to Paymob as integers).

Instead of editing the file, you can store the values in user secrets
(the project already has a `UserSecretsId`):

```powershell
cd Souqly.Presentation
dotnet user-secrets set "Paymob:ApiKey" "<api key>"
dotnet user-secrets set "Paymob:HmacSecret" "<hmac secret>"
dotnet user-secrets set "Paymob:IntegrationId" "<numeric integration id>"
dotnet user-secrets set "Paymob:IframeId" "<numeric iframe id>"
```

## 2. Paymob dashboard

1. **Developers → API keys** – copy the API key.
2. **Developers → Payment Integrations** – create/open a card integration and copy its numeric id.
3. **Developers → iFrames** – copy the numeric iframe id.
4. **Developers → HMAC** – copy the HMAC secret (used to verify callbacks).
5. **Developers → Webhooks / Callback URL** – set the *Transaction processed callback* to:

   ```
   https://<your-public-domain>/customer/payments/paymob-callback
   ```

   The app verifies the HMAC, marks the payment as paid, releases the seller
   orders, and clears the customer's basket.

The browser redirect after checkout is handled automatically: the app sends
Paymob `/customer/payments/result/{orderId}` as the callback URL of the iframe.

## 3. Local testing

Paymob must be able to reach the webhook, so `localhost` will not work for the
server-to-server callback. Expose the app with a tunnel (for example ngrok or
Cloudflare Tunnel) and use the public URL in the Paymob dashboard.

While `Paymob` is **not** configured:

- Development shows a card-less **sandbox confirm** button on the payment page.
- Once keys are present, the real Paymob iframe flow is used in every environment.

Use Paymob's published test cards for acceptance testing (they are listed in
their docs; card `5123 4567 8901 2346`, any future expiry, CVV `123` and OTP
`123456` are the usual test values).

## 4. What happens in the app

1. Checkout creates a parent order; online orders start as `AwaitingPayment`
   with a 30-minute payment window.
2. The customer opens `/customer/payments/{orderId}/initiate` and is redirected to
   the Paymob iframe.
3. The Paymob order id is stored on the local payment so callbacks can be matched.
4. The webhook arrives at `/customer/payments/paymob-callback`:
   - HMAC is verified,
   - amount and currency (EGP) are checked,
   - the payment becomes `Paid` (or `Processing` while pending / `Failed`),
   - seller orders move from `AwaitingPayment` to `Pending`,
   - the cart is cleared.
5. Unpaid orders are expired automatically after 30 minutes by
   `PaymentExpiryWorker`, and their reserved stock is returned.
