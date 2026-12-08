# AI Reflection

I used Claude Code to refactor shipping in the Orders API. Before the change, `OrderService` picked the shipping method, calculated the base price, and added the heavy-package fee. Claude put standard and express pricing into separate strategy classes. It also kept the weight fee in one place. I can now add another shipping method by creating a strategy and registering it in `Program.cs`.

After the refactor, I tested express shipping with a package weighing 24. I expected 16 because the base price was 15 and the extra weight added 1. The test passed. If the result had been 15, I would check ShippingCalculator to see if the weight fee was missing. I also checked that standard shipping was free when the subtotal was exactly 60.

Copilot saved me time writing three tests for quantities of -1, 0, and 201. All seven tests passed when I ran the full suite. A subtle mistake I looked for was a test that checks only the HTTP status. The API could reject the request because another field is invalid, so the test should also check the specific quantity error.

At 2 AM IST, I would reach for Claude Code first. I would give it the error and ask it to trace the request from the controller to the line that failed before suggesting a fix.