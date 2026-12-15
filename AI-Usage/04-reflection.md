# My Reflection on Using AI

## 1. What AI helped me with

Claude helped me build the interface and connect it to the API faster. Working on one screen at a time made it easier to give feedback. I could open the screen, try it myself, and send a screenshot of what I wanted to change. I also asked Codex to read the code and rerun tests when I needed a second check.

## 2. What I asked to change

When I opened a request from the approval queue and clicked Back, the page lost the filter I had selected. I asked Claude to fix it, then tried it again with both the Approver and Finance roles (P-23).

While reviewing how category changes were saved, Codex found that a failed save could leave the draft without its original items. I asked Claude to save the category and items together. Codex then simulated a failure and confirmed that the draft kept its original data (P-24).

## 3. How I checked the results

Once the Dashboard was live, I signed in, changed the date range, and watched the figures update. I opened the Network tab and confirmed that the Dashboard on Cloudflare Pages called the Railway API and received `200 OK` (P-34). Next time, I will keep working one screen at a time and test each change in the browser before I call it finished.

[My full AI usage log](logs/trang.md#6-reflection)
