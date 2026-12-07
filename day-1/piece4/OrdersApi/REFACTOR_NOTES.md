# Day 1, Piece 4 — Refactor Notes

I reviewed the original 320-line `OrderController.cs` before making any changes. The consequences below are based on reading the code, and the fixes are planned for Step 3.

## 1. One handler has too many responsibilities

**Where** — Lines 11–234.

**Consequence** — Validation, pricing, database updates, and HTTP responses are all handled in one place. This makes it difficult to test an order rule on its own.

**Intended fix** — Keep HTTP handling in the controller, move order rules into a service, and put EF Core operations in a repository. Connect the layers through dependency injection.

## 2. Synchronous database calls inside an async handler

**Where** — `FirstOrDefault()` on line 60, `SaveChanges()` on line 65, and `ToList()` on line 80.

**Consequence** — The request thread waits for the database, even though the handler is marked `async`.

**Intended fix** — Use EF Core async query and save methods and await them through each layer.

## 3. No request cancellation

**Where** — Handler parameters on lines 11–12 and database calls throughout the handler.

**Consequence** — Database operations can continue after the client disconnects.

**Intended fix** — Pass the request's `CancellationToken` through the controller, service, and repository into EF Core.

## 4. Inconsistent response shapes

**Where** — Lines 11, 55–56, 83–84, and 225–232.

**Consequence** — The handler returns `Task<object>`. Some failures use `error` and others use `errors`, so clients need different parsing logic.

**Intended fix** — Return typed success and error results, with a consistent response shape for validation errors.

## 5. Empty catch blocks hide failures

**Where** — Four empty catches starting on lines 185, 197, 210, and 221.

**Consequence** — An exception during a save can be swallowed, and the handler can still report `201 Created`.

**Intended fix** — Remove catches that cannot recover. Where additional context is needed, catch the specific exception, log it, and rethrow.

## 6. The order loop skips the last item

**Where** — Line 98 uses `i < request.Items.Count - 1`.

**Consequence** — The last item is skipped. A valid one-item order can return `400` because the loop creates no order lines.

**Intended fix** — Use `foreach` to process every item and add a regression test for a valid one-item order.

## 7. A missing customer email can throw an exception

**Where** — Line 30 permits a null email, and line 58 calls `Trim()` on it.

**Consequence** — A request with a missing email can throw before the API returns a validation response.

**Intended fix** — Require a nonblank email before normalizing it. Return a typed `400` response when it is missing.

## 8. Customer data is saved before the order is fully validated

**Where** — Lines 60–74 save the customer before product and invoice checks finish.

**Consequence** — A rejected order can still create, update, or reactivate a customer.

**Intended fix** — Complete the order checks before saving customer or order changes.

## 9. Related writes happen in separate saves

**Where** — Lines 178–219 save order, stock, notification, audit, and customer changes in stages.

**Consequence** — A later failure can leave a saved order with incomplete related records.

**Intended fix** — Identify which writes must succeed together and commit them in one save or explicit transaction.

## 10. Stock handling is incorrect for repeated products

**Where** — Lines 109–112 check stock per line. Lines 178–183 reuse the first matching order line when deducting stock.

**Consequence** — Repeated product IDs can pass individual stock checks even when the combined quantity is too high. The deduction can also use the wrong quantity.

**Intended fix** — Sum quantities by product, validate the combined quantity, and deduct it once per product.

## 11. Client-supplied prices can override the catalog

**Where** — Lines 115–117.

**Consequence** — A client can send a positive price below the catalog price and receive a lower order total.

**Intended fix** — Calculate totals using catalog prices and apply only discounts permitted by server-side rules.

## 12. Pricing rules are hard-coded in the handler

**Where** — Lines 147–151 and 163–167.

**Consequence** — Changing shipping rates, tax, or the invoice limit requires editing the HTTP handler. The thresholds are difficult to test independently.

**Intended fix** — Move pricing rules into the order service and give the thresholds descriptive names.

